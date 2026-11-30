using Dashboard.Work;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace Dashboard.Health;

/// <summary>Checks one endpoint: calls its probe path, classifies the answer and reads the app version.</summary>
public sealed class NodeProber(HttpClient http, TimeProvider time)
{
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

        var deferredVersion = new DeferredTask<string?>(linkedToken => StartVersionRead(target, linkedToken));

        var started = time.GetTimestamp();
        var outcome = await SendAsync(
            new ProbeTransport.ProbeRequest(target.ReadAddress,
                Completion: HttpCompletionOption.ResponseHeadersRead,
                OnLinkedToken: linkedToken => deferredVersion.Start(linkedToken)),
            caller: cancellationToken);

        var result = ClassifyOutcome(outcome, started, checkedAt);
        var reported = await deferredVersion.Value;
        cancellationToken.ThrowIfCancellationRequested();
        return result with { Version = reported };
    }

    /// <summary>
    /// The one classifier that turns a probe's <see cref="ProbeTransport.Outcome" /> into its <see cref="ProbeResult" />:
    /// where the send failed, the failure kind (<see cref="ProbeTransport.Outcome.FailureKind" />) is read through
    /// <see cref="NodeFailureSentence" /> and becomes Unreachable with either the no-answer sentence
    /// (<see cref="ProbeDefaults.NoAnswerSentence" />) or the not-readable sentence (<see cref="ProbeDefaults.NodeNotReadable" />);
    /// where the send answered, its status is read through <see cref="HealthClassifier.FromStatusCode" /> and the
    /// latency is the whole-millisecond wait since <paramref name="started" />. The <paramref name="checkedAt" />
    /// is the moment <see cref="ProbeAsync" /> captured. The version is not set here; <see cref="ProbeAsync" /> attaches it.
    /// </summary>
    private ProbeResult ClassifyOutcome(ProbeTransport.Outcome outcome, long started, DateTimeOffset checkedAt)
    {
        if (outcome.FailureKind is { } failureKind)
        {
            return Unreachable(checkedAt, NodeFailureSentence(failureKind));
        }

        var status = outcome.Status!.Value;
        return new ProbeResult(HealthClassifier.FromStatusCode(status), status, Elapsed(started), checkedAt);
    }

    /// <summary>A node's words for a failed probe: the no-answer sentence on a timeout, <see cref="ProbeDefaults.NodeNotReadable" /> where the browser could not read one.</summary>
    private string NodeFailureSentence(ProbeFailureKind kind) => FailureSentence(kind, ProbeDefaults.NodeNotReadable);

    /// <summary>An opaque container-app ask's words for a failed probe: the no-answer sentence on a timeout, <see cref="ProbeDefaults.NothingAnswers" /> where the browser still could not read one.</summary>
    private string ContainerAppFailureSentence(ProbeFailureKind kind) => FailureSentence(kind, ProbeDefaults.NothingAnswers);

    /// <summary>The no-answer sentence (<see cref="ProbeDefaults.NoAnswerSentence" />) for this prober's <see cref="Timeout" />: the words every context says where the wait ended.</summary>
    private string NoAnswerSentence => ProbeDefaults.NoAnswerSentence(Timeout);

    /// <summary>
    /// The one failure-kind-to-sentence mapping every probe context shares: <see cref="NoAnswerSentence" /> where
    /// <paramref name="kind" /> is <see cref="ProbeFailureKind.Timeout" />, and the context's own
    /// <paramref name="notReadableSentence" /> where it classifies as <see cref="ProbeFailureKind.NotReadable" />.
    /// </summary>
    private string FailureSentence(ProbeFailureKind kind, string notReadableSentence) =>
        kind is ProbeFailureKind.Timeout ? NoAnswerSentence : notReadableSentence;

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
            new ProbeTransport.ProbeRequest(ask.Address, Completion: HttpCompletionOption.ResponseContentRead),
            caller: caller);

        return readable.FailureKind switch
        {
            null => ReadAnswered(ask, started, readable),
            ProbeFailureKind.NotReadable => await ReAskOpaque(ask, caller),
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
        ask.NoAnswer(NoAnswerSentence);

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
            new ProbeTransport.ProbeRequest(ask.Address,
                Completion: HttpCompletionOption.ResponseHeadersRead,
                Configure: request => request.SetBrowserRequestMode(BrowserRequestMode.NoCors)),
            caller: caller);

        return opaque.FailureKind is { } failureKind
            ? ask.NoAnswer(ContainerAppFailureSentence(failureKind))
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

    /// <summary>The shared send with the node's own wait: the instance <c>http</c>, <see cref="Timeout" /> and <c>time</c> bound once, so the callers' requests carry no timeout of their own.</summary>
    private Task<ProbeTransport.Outcome> SendAsync(
        ProbeTransport.ProbeRequest request,
        CancellationToken caller) =>
        ProbeTransport.GetAsync(http, request with { Timeout = Timeout }, time, caller);

    /// <summary>
    /// Starts the one-time courtesy version read, routed through the <see cref="NodeReads.VersionRead" /> spec on the probe's
    /// linked token via <see cref="ReadOnLinkedToken{T}" />: when it cannot be read, the node has no version, not a
    /// failure. Any failure, including the caller's own cancellation, is no version, not a throw; the caller's
    /// cancellation still surfaces from <see cref="ProbeAsync" />'s
    /// <see cref="CancellationToken.ThrowIfCancellationRequested" /> after the version await. Nothing is sent when
    /// the target has no version path (<see cref="ProbeTarget.VersionAddress" /> is null).
    /// </summary>
    private Task<string?> StartVersionRead(ProbeTarget target, CancellationToken linkedToken) =>
        ReadOnLinkedToken(target.VersionAddress, NodeReads.VersionRead, linkedToken);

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

    /// <summary>
    /// The specs of the courtesy reads, one per kind of answer. The one-per-endpoint rule: every endpoint the dashboard
    /// reads has its own named public method (<see cref="ReadTelemetryAsync" />, <see cref="ReadDeliveryAsync" /> and
    /// the rest), which <see cref="DashboardMonitor" /> calls by name, and that method forwards to
    /// <see cref="ReadAsync{T}" /> with the one spec here that parses its answer. A spec is shared only where two
    /// endpoints truly share a parse (<see cref="BuildRead" /> serves both <see cref="ReadBuildAsync" /> and
    /// <see cref="ReadOwnBuildAsync" />); a new endpoint adds one spec and one named method here rather than a registry
    /// or a generic read keyed by endpoint, which would trade the named surface for little saved code.
    /// </summary>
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
        public static readonly OptionalRead<string> VersionRead =
            OptionalRead.StatusGated((body, _) => VersionText.FromVersionResponse(body));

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
    public Task<TelemetrySnapshot?> ReadTelemetryAsync(ProbeTarget target, CancellationToken cancellationToken) =>
        ReadAsync(target.ReadAddress, NodeReads.TelemetryRead, cancellationToken);

    /// <summary>
    /// The entries of a node's detailed health check (<see cref="HealthDetail"/>). A courtesy like the telemetry: no
    /// answer, or anything but the expected JSON, is no entries. Read by the status-agnostic rule
    /// (<see cref="OptionalRead.AnyStatus{T}"/>), unlike the status-gated report reads: a failing health check answers
    /// 503 with the same JSON, and that answer is the one worth reading.
    /// </summary>
    public Task<HealthDetail?> ReadHealthDetailAsync(ProbeTarget target, CancellationToken cancellationToken) =>
        ReadAsync(target.ReadAddress, NodeReads.HealthDetailRead, cancellationToken);

    /// <summary>
    /// The build a node runs (<see cref="BuildInfo"/>), from its build endpoint. A courtesy like the telemetry: no
    /// answer, another status or anything but the expected JSON is no build facts.
    /// </summary>
    public Task<BuildInfo?> ReadBuildAsync(ProbeTarget target, CancellationToken cancellationToken) =>
        ReadAsync(target.ReadAddress, NodeReads.BuildRead, cancellationToken);

    /// <summary>
    /// The build of the dashboard itself (<see cref="BuildInfo"/>): a file of the site the page is served from,
    /// resolved from <paramref name="pageAddress"/> through <see cref="NodePath.SiteAddressOf"/> (the path is
    /// taken from the site's root, as <c>topology.json</c> is, whatever it starts with; a path that names another
    /// site is no address, and nothing is read). The page's address is written here, not read from the client, so
    /// the client answers the resolved address like any other. A courtesy like a node's build: no file, or anything
    /// but the expected JSON, is no build facts.
    /// </summary>
    public Task<BuildInfo?> ReadOwnBuildAsync(Uri pageAddress, NodePath buildPath, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pageAddress);
        var resolved = buildPath.SiteAddressOf(pageAddress);
        return resolved is null
            ? Task.FromResult<BuildInfo?>(null)
            : ReadAsync(resolved, NodeReads.BuildRead, cancellationToken);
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
    /// The one read of an optional JSON answer, with the node's timeout: null whenever it cannot be read. An
    /// answer the browser read is parsed only when the <paramref name="spec"/>'s status rule
    /// (<see cref="OptionalRead{T}.Reads"/>) accepts its status: 2xx for the status-gated courtesy reads, any status
    /// for the health detail.
    /// </summary>
    private Task<T?> ReadAsync<T>(Uri? address, OptionalRead<T> spec, CancellationToken cancellationToken) =>
        ReadCore(
            address is null ? null : SendAsync(new ProbeTransport.ProbeRequest(address, Completion: HttpCompletionOption.ResponseContentRead), caller: cancellationToken),
            spec);

    /// <summary>
    /// The read of an optional JSON answer on the probe's pre-linked token: sends the no-wait
    /// <see cref="ProbeTransport.GetAsync" /> (the <see cref="ProbeTransport.ProbeRequest.NoWait" /> policy: creating no
    /// <see cref="CancellationTokenSource" />, because <paramref name="linkedToken" /> already carries the probe's
    /// wait — the one-timeout-at-most invariant) and parses the answer with the same classify-then-parse tail as
    /// <see cref="ReadAsync{T}" />: null whenever it cannot be read.
    /// </summary>
    private Task<T?> ReadOnLinkedToken<T>(Uri? address, OptionalRead<T> spec, CancellationToken linkedToken) =>
        ReadCore(
            address is null ? null : ProbeTransport.GetAsync(http, new ProbeTransport.ProbeRequest(address, Completion: HttpCompletionOption.ResponseContentRead, NoWait: true), null, linkedToken),
            spec);

    /// <summary>
    /// The shared core of the optional reads: the null guard (a null <paramref name="sent" /> task means no address
    /// was supplied, so nothing is sent and the read is no answer), the await of the supplied send, and the
    /// classify-then-parse tail (<see cref="ParseRead{T}" />) — null whenever it cannot be read.
    /// </summary>
    private async Task<T?> ReadCore<T>(Task<ProbeTransport.Outcome>? sent, OptionalRead<T> spec)
    {
        if (sent is null)
            return default;

        var outcome = await sent;

        return ParseRead(outcome, spec);
    }

    /// <summary>The shared classify-then-parse tail of the reads: null on a failed answer, otherwise the <paramref name="spec"/> parses the body when its status rule accepts the status.</summary>
    private T? ParseRead<T>(ProbeTransport.Outcome outcome, OptionalRead<T> spec) =>
        outcome.Failure is null && outcome.Status is { } status && spec.Reads(status)
            ? spec.Parse(outcome.Body, time.GetUtcNow())
            : default;

}
