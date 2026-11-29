using Dashboard.Work;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace Dashboard.Health;

/// <summary>Checks one endpoint: calls its probe path, classifies the answer and reads the app version.</summary>
public sealed class NodeProber(HttpClient http, TimeProvider time)
{
    /// <summary>The kind of a probe failure: the wait ended first, or the browser could not read an answer.</summary>
    private enum ProbeFailureKind
    {
        /// <summary>The probe's own wait ended before any answer came.</summary>
        Timeout,
        /// <summary>The browser could not read an answer (network or CORS).</summary>
        NotReadable,
    }

    /// <summary>
    /// The one classifier every unusable answer goes through: maps the shared failure clause
    /// (<see cref="ProbeTransport.Outcome.Failure" />) to its kind — the probe's own wait ended first
    /// (<see cref="ProbeFailureKind.Timeout" />) or the browser could not read one
    /// (<see cref="ProbeFailureKind.NotReadable" />). Each context keeps its own words for the two kinds.
    /// </summary>
    private static ProbeFailureKind ClassifyFailure(string failure, TimeSpan timeout) =>
        failure == ProbeDefaults.NoAnswerWithin(timeout)
            ? ProbeFailureKind.Timeout
            : ProbeFailureKind.NotReadable;

    /// <summary>The shared probe default (<see cref="ProbeDefaults.DefaultTimeout" />).</summary>
    public static readonly TimeSpan DefaultTimeout = ProbeDefaults.DefaultTimeout;

    /// <summary>How long a node may take to answer before it counts as unreachable.</summary>
    public TimeSpan Timeout { get; init; } = DefaultTimeout;

    /// <summary>
    /// Never throws for a failing node: no answer is the result Unreachable. Only the caller's cancellation throws.
    /// The version is started now and awaited last, so the node keeps one timeout at most.
    /// </summary>
    public async Task<ProbeResult> ProbeAsync(ProbeTarget target, CancellationToken cancellationToken)
    {
        var checkedAt = time.GetUtcNow();

        var deferredVersion = new DeferredTask<string?>(linkedToken => StartVersionRead(target.BaseAddress, target.VersionPath, linkedToken));

        var started = time.GetTimestamp();
        var outcome = await SendAsync(
            ProbeUrl.Combine(target.BaseAddress, target.ProbePath),
            new ProbeTransport.ProbeSendOptions(HttpCompletionOption.ResponseHeadersRead,
                OnLinkedToken: linkedToken => deferredVersion.Start(linkedToken)),
            caller: cancellationToken);

        var result = ClassifyOutcome(outcome, started, checkedAt);
        var reported = await deferredVersion.Value;
        cancellationToken.ThrowIfCancellationRequested();
        return result with { Version = reported };
    }

    /// <summary>
    /// The one classifier that turns a probe's <see cref="ProbeTransport.Outcome" /> into its <see cref="ProbeResult" />:
    /// where the send failed, the failure clause (<see cref="ProbeTransport.Outcome.Failure" />) is read through
    /// <see cref="ClassifyFailure" /> and becomes Unreachable with either the no-answer sentence
    /// (<see cref="ProbeDefaults.NoAnswerSentence" />) or the not-readable sentence (<see cref="ProbeDefaults.NodeNotReadable" />);
    /// where the send answered, its status is read through <see cref="HealthClassifier.FromStatusCode" /> and the
    /// latency is the whole-millisecond wait since <paramref name="started" />. The <paramref name="checkedAt" />
    /// is the moment <see cref="ProbeAsync" /> captured. The version is not set here; <see cref="ProbeAsync" /> attaches it.
    /// </summary>
    private ProbeResult ClassifyOutcome(ProbeTransport.Outcome outcome, long started, DateTimeOffset checkedAt)
    {
        if (outcome.Failure is { } failure)
        {
            return Unreachable(checkedAt, FailureSentence(failure, Timeout, ProbeDefaults.NodeNotReadable));
        }

        var status = outcome.Status!.Value;
        return new ProbeResult(HealthClassifier.FromStatusCode(status), status, Elapsed(started), checkedAt);
    }

    /// <summary>
    /// The one failure-clause-to-sentence mapping both probe paths share: the no-answer sentence
    /// (<see cref="ProbeDefaults.NoAnswerSentence" />) where <paramref name="failure" /> classifies as
    /// <see cref="ProbeFailureKind.Timeout" />, and the context's own <paramref name="notReadableSentence" />
    /// (<see cref="ProbeDefaults.NodeNotReadable" /> for a node, <see cref="ProbeDefaults.NothingAnswers" /> for the
    /// opaque container-app ask) where it classifies as <see cref="ProbeFailureKind.NotReadable" />.
    /// </summary>
    private static string FailureSentence(string failure, TimeSpan timeout, string notReadableSentence) =>
        ClassifyFailure(failure, timeout) is ProbeFailureKind.Timeout
            ? ProbeDefaults.NoAnswerSentence(timeout)
            : notReadableSentence;

    /// <summary>Whole milliseconds since <paramref name="started" />, rounded the way <see cref="Math.Round(double)" /> rounds.</summary>
    private int Elapsed(long started) => (int)Math.Round(time.GetElapsedTime(started).TotalMilliseconds);

    private static ProbeResult Unreachable(DateTimeOffset checkedAt, string detail) =>
        new(HealthState.Unreachable, StatusCode: null, LatencyMs: null, checkedAt, Detail: detail);

    /// <summary>Asks a container app at its health path, choosing the opaque-only (<see cref="ProbeOpaqueOnly"/>) or readable-then-opaque (<see cref="ProbeReadableThenOpaque"/>) strategy by <paramref name="mode"/>.</summary>
    public async Task<ContainerAppAnswer> ProbeContainerAppAsync(ContainerAppTarget target, ContainerAppAskMode mode, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);
        var path = target.PathFor();
        var ask = new ContainerAppAsk(path, target.ReadsHealth(), ProbeUrl.Combine(target.Url, path), time.GetUtcNow());
        var started = time.GetTimestamp();

        // The opaque mode asks without reading at once; the readable mode asks reading first, and its not-readable
        // result is asked again without reading from the moment captured there.
        return mode switch
        {
            ContainerAppAskMode.Opaque => await ProbeOpaqueOnly(ask, started, cancellationToken),
            ContainerAppAskMode.Readable => await ProbeReadableThenOpaque(ask, started, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown container-app ask mode."),
        };
    }

    /// <summary>
    /// The readable-then-opaque ask of a container app: one request that reads the answer
    /// (<see cref="HttpCompletionOption.ResponseContentRead" />), plus one more without reading
    /// (<see cref="HttpCompletionOption.ResponseHeadersRead" /> with <see cref="BrowserRequestMode.NoCors" />) when
    /// the first says the browser could not read one. The <paramref name="started" /> is the moment
    /// <see cref="ProbeContainerAppAsync" /> captured and passed in, reset to the fresh moment taken where the re-ask
    /// starts; a wait that ended before any answer came is the no-answer sentence
    /// (<see cref="ProbeDefaults.NoAnswerSentence" />), not the not-readable one.
    /// </summary>
    private async Task<ContainerAppAnswer> ProbeReadableThenOpaque(ContainerAppAsk ask, long started, CancellationToken caller)
    {
        var readable = await SendAsync(
            ask.Address,
            new ProbeTransport.ProbeSendOptions(HttpCompletionOption.ResponseContentRead),
            caller: caller);

        return readable.Failure switch
        {
            null => ReadAnswered(ask, started, readable),
            var failure when ClassifyFailure(failure, Timeout) is ProbeFailureKind.NotReadable => await ReAskOpaque(ask, caller),
            _ => TimedOut(ask),
        };
    }

    /// <summary>The readable ask that came back with a status: the read answer, with its payload health.</summary>
    private ContainerAppAnswer ReadAnswered(ContainerAppAsk ask, long started, ProbeTransport.Outcome readable)
    {
        var status = readable.Status!.Value;
        return ask.Answered(status, Elapsed(started), ContainerAppProbe.IsHealthyPayload(status, readable.Body));
    }

    /// <summary>The not-readable outcome: asked again without reading, measuring the latency from the fresh moment.</summary>
    private async Task<ContainerAppAnswer> ReAskOpaque(ContainerAppAsk ask, CancellationToken caller)
    {
        var started = time.GetTimestamp();
        return await ProbeOpaqueOnly(ask, started, caller);
    }

    /// <summary>The wait that ended before any answer came: the no-answer sentence.</summary>
    private ContainerAppAnswer TimedOut(ContainerAppAsk ask) =>
        ask.NoAnswer(ProbeDefaults.NoAnswerSentence(Timeout));

    /// <summary>
    /// The opaque-only ask of a container app: the single request without reading — the <see cref="ProbeTransport.GetAsync" />
    /// send with <see cref="HttpCompletionOption.ResponseHeadersRead" /> and <see cref="BrowserRequestMode.NoCors" />,
    /// no linked token. The <paramref name="started" /> is the moment <see cref="ProbeContainerAppAsync" /> passed in,
    /// or the fresh moment <see cref="ProbeReadableThenOpaque" /> reset it to on its re-ask. The failure sentence is the
    /// <see cref="ProbeDefaults.NothingAnswers" /> word where the browser still could not read one, and the no-answer sentence
    /// (<see cref="ProbeDefaults.NoAnswerSentence" />) where the wait ended.
    /// </summary>
    private async Task<ContainerAppAnswer> ProbeOpaqueOnly(ContainerAppAsk ask, long started, CancellationToken caller)
    {
        var opaque = await SendAsync(
            ask.Address,
            new ProbeTransport.ProbeSendOptions(HttpCompletionOption.ResponseHeadersRead,
                Configure: request => request.SetBrowserRequestMode(BrowserRequestMode.NoCors)),
            caller: caller);

        return opaque.Failure is { } failure
            ? ask.NoAnswer(FailureSentence(failure, Timeout, ProbeDefaults.NothingAnswers))
            : ask.Opaque(Elapsed(started));
    }

    /// <summary>
    /// What one container-app probe asks (its path, whether it reads health, the address) and when it was checked:
    /// the facts every answer of <see cref="ProbeContainerAppAsync" /> repeats, whichever ask answered.
    /// </summary>
    private readonly record struct ContainerAppAsk(string Path, bool ReadsHealth, Uri Address, DateTimeOffset CheckedAt)
    {
        /// <summary>A read answer: its status, latency and whether the body says healthy.</summary>
        public ContainerAppAnswer Answered(int status, int latencyMs, bool healthyPayload) =>
            new(Path, ReadsHealth, status, Opaque: false, latencyMs, CheckedAt, HealthyPayload: healthyPayload);

        /// <summary>An answer the browser may not read: no status, opaque, with its latency.</summary>
        public ContainerAppAnswer Opaque(int latencyMs) =>
            new(Path, ReadsHealth, StatusCode: null, Opaque: true, latencyMs, CheckedAt);

        /// <summary>No answer: no status, not opaque, no latency, and a sentence of why.</summary>
        public ContainerAppAnswer NoAnswer(string detail) =>
            new(Path, ReadsHealth, StatusCode: null, Opaque: false, LatencyMs: null, CheckedAt, Detail: detail);
    }

    /// <summary>The shared send with the node's own wait: the instance <c>http</c>, <see cref="Timeout" /> and <c>time</c> bound once.</summary>
    private Task<ProbeTransport.Outcome> SendAsync(
        Uri address,
        ProbeTransport.ProbeSendOptions options,
        CancellationToken caller) =>
        ProbeTransport.GetAsync(http, address, Timeout, time, options, caller);

    /// <summary>
    /// Starts the one-time courtesy version read, routed through the <see cref="NodeReads.VersionRead" /> spec on the probe's
    /// linked token via <see cref="ReadOnLinkedToken{T}" />: when it cannot be read, the node has no version, not a
    /// failure. Any failure, including the caller's own cancellation, is no version, not a throw; the caller's
    /// cancellation still surfaces from <see cref="ProbeAsync" />'s
    /// <see cref="CancellationToken.ThrowIfCancellationRequested" /> after the version await. Nothing is sent when
    /// <paramref name="versionPath" /> is null.
    /// </summary>
    private async Task<string?> StartVersionRead(Uri baseAddress, string? versionPath, CancellationToken linkedToken)
    {
        if (versionPath is null)
            return null;

        return (await ReadOnLinkedToken(ProbeUrl.Combine(baseAddress, versionPath), NodeReads.VersionRead, linkedToken))?.Value;
    }

    /// <summary>A one-shot deferred task: the factory runs at most once, and the produced task is readable after <see cref="Start" />.</summary>
    private sealed class DeferredTask<T>
    {
        private readonly Func<CancellationToken, Task<T>> _start;
        private Task<T>? _value;
        private bool _started;

        public DeferredTask(Func<CancellationToken, Task<T>> start) => _start = start;

        public void Start(CancellationToken token)
        {
            if (_started)
                throw new InvalidOperationException("The deferred task was already started.");
            _started = true;
            _value = _start(token);
        }

        public Task<T> Value => _value ?? throw new InvalidOperationException("The deferred task has not been started.");
    }

    /// <summary>The node's version as a small value, so <see cref="OptionalRead{T}" /> (whose <c>T</c> is a class) can carry the string.</summary>
    internal sealed record Version(string Value);

    private static class NodeReads
    {
        /// <summary>Telemetry: status-gated (only a 2xx answer is read).</summary>
        public static readonly OptionalRead<TelemetrySnapshot> TelemetryRead =
            OptionalRead.StatusGated((body, readAt) => TelemetrySnapshot.Parse(body!, readAt));

        /// <summary>Health detail: status-agnostic (a failing check answers 503 with the same JSON).</summary>
        public static readonly OptionalRead<HealthDetail> HealthDetailRead =
            OptionalRead.AnyStatus((body, readAt) => HealthDetail.Parse(body, readAt));

        /// <summary>A node's build, or the dashboard's own: status-gated.</summary>
        public static readonly OptionalRead<BuildInfo> BuildRead =
            OptionalRead.StatusGated((body, _) => BuildInfo.Parse(body));

        /// <summary>A node's version: status-gated.</summary>
        public static readonly OptionalRead<Version> VersionRead =
            OptionalRead.StatusGated((body, _) => VersionText.FromVersionResponse(body) is { } v ? new Version(v) : null);

        /// <summary>Delivery facts: status-gated.</summary>
        public static readonly OptionalRead<DeliveryReport> DeliveryRead =
            OptionalRead.StatusGated((body, _) => DeliveryReport.Parse(body));

        /// <summary>Work items: status-gated.</summary>
        public static readonly OptionalRead<WorkItemsReport> WorkItemsRead =
            OptionalRead.StatusGated((body, _) => WorkItemsReport.Parse(body));

        /// <summary>Azure cost: status-gated.</summary>
        public static readonly OptionalRead<CostReport> CostRead =
            OptionalRead.StatusGated((body, _) => CostReport.Parse(body));

        /// <summary>Deployments in flight: status-gated.</summary>
        public static readonly OptionalRead<DeploymentsReport> DeploymentsRead =
            OptionalRead.StatusGated((body, _) => DeploymentsReport.Parse(body));

        /// <summary>Resource Health: status-gated.</summary>
        public static readonly OptionalRead<ResourceHealthReport> ResourceHealthRead =
            OptionalRead.StatusGated((body, _) => ResourceHealthReport.Parse(body));
    }

    /// <summary>
    /// A node's own count of its calls (<see cref="TelemetrySnapshot"/>). Like the version, a courtesy: a node without
    /// the endpoint, or one that does not answer in time, has no numbers, and that is no failure. Status-gated like the
    /// other report reads: only a 2xx answer is read.
    /// </summary>
    public Task<TelemetrySnapshot?> ReadTelemetryAsync(Uri baseAddress, string telemetryPath, CancellationToken cancellationToken) =>
        ReadAsync(ProbeUrl.Combine(baseAddress, telemetryPath), NodeReads.TelemetryRead, cancellationToken);

    /// <summary>
    /// The entries of a node's detailed health check (<see cref="HealthDetail"/>). A courtesy like the telemetry: no
    /// answer, or anything but the expected JSON, is no entries. Read by the status-agnostic rule
    /// (<see cref="OptionalRead.AnyStatus{T}"/>), unlike the status-gated report reads: a failing health check answers
    /// 503 with the same JSON, and that answer is the one worth reading.
    /// </summary>
    public Task<HealthDetail?> ReadHealthDetailAsync(Uri baseAddress, string detailPath, CancellationToken cancellationToken) =>
        ReadAsync(ProbeUrl.Combine(baseAddress, detailPath), NodeReads.HealthDetailRead, cancellationToken);

    /// <summary>
    /// The build a node runs (<see cref="BuildInfo"/>), from its build endpoint. A courtesy like the telemetry: no
    /// answer, another status or anything but the expected JSON is no build facts.
    /// </summary>
    public Task<BuildInfo?> ReadBuildAsync(Uri baseAddress, string buildPath, CancellationToken cancellationToken) =>
        ReadAsync(ProbeUrl.Combine(baseAddress, buildPath), NodeReads.BuildRead, cancellationToken);

    /// <summary>
    /// The build of the dashboard itself (<see cref="BuildInfo"/>): a file of the site the page is served from,
    /// resolved from <paramref name="pageAddress"/> through <see cref="ProbeUrl.ResolveRelative"/> (the path is
    /// taken from the site's root, as <c>topology.json</c> is, whatever it starts with; a path that names another
    /// site is no address, and nothing is read). The page's address is written here, not read from the client, so
    /// the client answers the resolved address like any other. A courtesy like a node's build: no file, or anything
    /// but the expected JSON, is no build facts.
    /// </summary>
    public Task<BuildInfo?> ReadOwnBuildAsync(Uri pageAddress, string buildPath, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pageAddress);
        ArgumentNullException.ThrowIfNull(buildPath);
        return ReadAsync(ProbeUrl.ResolveRelative(pageAddress, buildPath), NodeReads.BuildRead, cancellationToken);
    }

    /// <summary>The system's delivery facts (<see cref="DeliveryReport"/>), from the address the topology gives.</summary>
    public Task<DeliveryReport?> ReadDeliveryAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, NodeReads.DeliveryRead, cancellationToken);

    /// <summary>The work items the system's bots are handling (<see cref="WorkItemsReport"/>), from <c>workitems.json</c>.</summary>
    public Task<WorkItemsReport?> ReadWorkItemsAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, NodeReads.WorkItemsRead, cancellationToken);

    /// <summary>What the system cost in Azure (<see cref="CostReport"/>), from the address the topology gives.</summary>
    public Task<CostReport?> ReadCostAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, NodeReads.CostRead, cancellationToken);

    /// <summary>The system's deployments in flight (<see cref="DeploymentsReport"/>), from the address the topology gives.</summary>
    public Task<DeploymentsReport?> ReadDeploymentsAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, NodeReads.DeploymentsRead, cancellationToken);

    /// <summary>What Resource Health said of the system's resources (<see cref="ResourceHealthReport"/>), from <c>containers.json</c>.</summary>
    public Task<ResourceHealthReport?> ReadResourceHealthAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, NodeReads.ResourceHealthRead, cancellationToken);

    /// <summary>
    /// The one read of an optional JSON answer, with the node's timeout: null whenever it cannot be read. No
    /// <paramref name="address"/> (a relative path that named another site) is nothing to read and sends nothing. An
    /// answer the browser read is parsed only when the <paramref name="spec"/>'s status rule
    /// (<see cref="OptionalRead{T}.Reads"/>) accepts its status: 2xx for the status-gated courtesy reads, any status
    /// for the health detail.
    /// </summary>
    private async Task<T?> ReadAsync<T>(Uri? address, OptionalRead<T> spec, CancellationToken cancellationToken)
        where T : class
    {
        if (address is null)
            return null;

        var outcome = await SendAsync(address, new ProbeTransport.ProbeSendOptions(HttpCompletionOption.ResponseContentRead), caller: cancellationToken);

        return ParseRead(outcome, spec);
    }

    /// <summary>
    /// The read of an optional JSON answer on the probe's pre-linked token: sends the no-wait
    /// <see cref="ProbeTransport.GetAsync" /> (the overload without the node's own wait, creating no
    /// <see cref="CancellationTokenSource" />, because <paramref name="linkedToken" /> already carries the probe's
    /// wait — the one-timeout-at-most invariant) and parses the answer with the same classify-then-parse tail as
    /// <see cref="ReadAsync{T}" />: null whenever it cannot be read.
    /// </summary>
    private async Task<T?> ReadOnLinkedToken<T>(Uri? address, OptionalRead<T> spec, CancellationToken linkedToken)
        where T : class
    {
        if (address is null)
            return null;

        var outcome = await ProbeTransport.GetAsync(http, address, HttpCompletionOption.ResponseContentRead, linkedToken);

        return ParseRead(outcome, spec);
    }

    /// <summary>The shared classify-then-parse tail of the reads: null on a failed answer, otherwise the <paramref name="spec"/> parses the body when its status rule accepts the status.</summary>
    private T? ParseRead<T>(ProbeTransport.Outcome outcome, OptionalRead<T> spec) where T : class =>
        outcome.Failure is null && outcome.Status is { } status && spec.Reads(status)
            ? spec.Parse(outcome.Body, time.GetUtcNow())
            : null;

}
