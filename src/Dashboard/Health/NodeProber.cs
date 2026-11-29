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
    public async Task<ProbeResult> ProbeAsync(
        Uri baseAddress,
        string probePath,
        string? versionPath,
        CancellationToken cancellationToken)
    {
        var checkedAt = time.GetUtcNow();

        var version = new DeferredVersionRead(this, versionPath is null ? null : ProbeUrl.Combine(baseAddress, versionPath));

        var started = time.GetTimestamp();
        var outcome = await ProbeTransport.GetAsync(
            http,
            ProbeUrl.Combine(baseAddress, probePath),
            Timeout,
            time,
            HttpCompletionOption.ResponseHeadersRead,
            configure: null,
            onLinkedToken: linkedToken => version.Start(linkedToken),
            caller: cancellationToken);

        ProbeResult result;
        if (outcome.Failure is { } failure)
        {
            result = ClassifyFailure(failure, Timeout) is ProbeFailureKind.Timeout
                ? Unreachable(checkedAt, ProbeDefaults.NoAnswerSentence(Timeout))
                : Unreachable(checkedAt, ProbeDefaults.NodeNotReadable);
        }
        else
        {
            var status = outcome.Status!.Value;
            result = new ProbeResult(HealthClassifier.FromStatusCode(status), status, Elapsed(started), checkedAt);
        }

        var reported = await version.Task;
        cancellationToken.ThrowIfCancellationRequested();
        return result with { Version = reported };
    }

    /// <summary>The deferred version read of <see cref="ProbeAsync" />: started now, awaited last.</summary>
    private sealed class DeferredVersionRead(NodeProber prober, Uri? address)
    {
        private System.Threading.Tasks.Task<string?> task = System.Threading.Tasks.Task.FromResult<string?>(null);

        /// <summary>The deferred version task, to be awaited only after the probe outcome has been classified.</summary>
        public Task<string?> Task => task;

        /// <summary>Starts the one-time version read, linked to the probe's own wait through <paramref name="linkedToken" />.</summary>
        public void Start(CancellationToken linkedToken)
        {
            if (address is null)
                return;
            task = prober.ReadVersionAsync(address, linkedToken);
        }
    }

    /// <summary>
    /// The failure sentence of the opaque-only ask: the <see cref="ProbeDefaults.NothingAnswers" /> word where the browser
    /// still could not read one (<paramref name="failure" /> classifies as <see cref="ProbeFailureKind.NotReadable" />), and
    /// the no-answer sentence (<see cref="ProbeDefaults.NoAnswerSentence" />) where the wait ended.
    /// </summary>
    private static string NoAnswerDetail(string failure, TimeSpan timeout) =>
        ClassifyFailure(failure, timeout) is ProbeFailureKind.NotReadable
            ? ProbeDefaults.NothingAnswers
            : ProbeDefaults.NoAnswerSentence(timeout);

    /// <summary>Whole milliseconds since <paramref name="started" />, rounded the way <see cref="Math.Round(double)" /> rounds.</summary>
    private int Elapsed(long started) => (int)Math.Round(time.GetElapsedTime(started).TotalMilliseconds);

    private static ProbeResult Unreachable(DateTimeOffset checkedAt, string detail) =>
        new(HealthState.Unreachable, StatusCode: null, LatencyMs: null, checkedAt, Detail: detail);

    /// <summary>
    /// Asks a container app (<see cref="ContainerAppProbe"/>) at its health path (<c>/_healthcheck</c> by default), never
    /// the root page, and selects one of two strategies by the named <paramref name="mode"/>: the
    /// <see cref="ContainerAppAskMode.Opaque"/> mode runs the opaque-only ask (<see cref="ProbeOpaqueOnly"/>) at once, one
    /// request per probe; the <see cref="ContainerAppAskMode.Readable"/> mode runs the readable-then-opaque ask
    /// (<see cref="ProbeReadableThenOpaque"/>), whose not-readable result is asked again without reading. A mode
    /// outside the two throws <see cref="ArgumentOutOfRangeException"/>. Never throws for a failing app: no answer is an answer without a status. Only the caller's
    /// cancellation throws.
    /// </summary>
    public async Task<ContainerAppAnswer> ProbeContainerAppAsync(ContainerAppTarget target, ProbeKind probe, ContainerAppAskMode mode, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);
        var path = target.PathFor(probe);
        var ask = new ContainerAppAsk(path, target.ReadsHealth(probe), ProbeUrl.Combine(target.Url, path), time.GetUtcNow());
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
        var readable = await ProbeTransport.GetAsync(
            http,
            ask.Address,
            Timeout,
            time,
            HttpCompletionOption.ResponseContentRead,
            configure: null,
            onLinkedToken: null,
            caller: caller);

        if (readable.Failure is not { } failure)
        {
            var status = readable.Status!.Value;
            return ask.Answered(status, Elapsed(started), ContainerAppProbe.IsHealthyPayload(status, readable.Body));
        }

        if (ClassifyFailure(failure, Timeout) is ProbeFailureKind.NotReadable)
        {
            // Not readable: asked again without reading, measuring the latency from the fresh moment.
            started = time.GetTimestamp();
            return await ProbeOpaqueOnly(ask, started, caller);
        }

        // The wait ended before any answer came.
        return ask.NoAnswer(ProbeDefaults.NoAnswerSentence(Timeout));
    }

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
        var opaque = await ProbeTransport.GetAsync(
            http,
            ask.Address,
            Timeout,
            time,
            HttpCompletionOption.ResponseHeadersRead,
            configure: request => request.SetBrowserRequestMode(BrowserRequestMode.NoCors),
            onLinkedToken: null,
            caller: caller);

        return opaque.Failure is { } failure
            ? ask.NoAnswer(NoAnswerDetail(failure, Timeout))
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

    /// <summary>
    /// The version is a courtesy: when it cannot be read, the node has no version, not a failure.
    /// Unwaited by design: the <paramref name="cancellationToken" /> is the probe's linked token (caller + probe
    /// wait), so the version read shares the probe's one timeout; creating a second <see cref="TimeProvider" /> wait
    /// here would add a second timeout to the same node. The shared no-store send
    /// (<see cref="ProbeTransport.SendAsync"/>) is used for the request construction; the raw exceptions are
    /// swallowed to null here rather than routed through <see cref="ProbeTransport.Outcome" /> because the version
    /// is a courtesy: any failure, including the caller's own cancellation, is no version, not a throw.
    /// </summary>
    private async Task<string?> ReadVersionAsync(Uri address, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await ProbeTransport.SendAsync(http, address, HttpCompletionOption.ResponseContentRead, cancellationToken);
            return response.IsSuccessStatusCode
                ? VersionText.FromVersionResponse(await response.Content.ReadAsStringAsync(cancellationToken))
                : null;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    /// <summary>Telemetry: status-gated (only a 2xx answer is read).</summary>
    private static readonly OptionalRead<TelemetrySnapshot> TelemetryRead =
        OptionalRead.StatusGated((body, readAt) => TelemetrySnapshot.Parse(body!, readAt));

    /// <summary>Health detail: status-agnostic (a failing check answers 503 with the same JSON).</summary>
    private static readonly OptionalRead<HealthDetail> HealthDetailRead =
        OptionalRead.AnyStatus((body, readAt) => HealthDetail.Parse(body, readAt));

    /// <summary>A node's build, or the dashboard's own: status-gated.</summary>
    private static readonly OptionalRead<BuildInfo> BuildRead =
        OptionalRead.StatusGated((body, _) => BuildInfo.Parse(body));

    /// <summary>Delivery facts: status-gated.</summary>
    private static readonly OptionalRead<DeliveryReport> DeliveryRead =
        OptionalRead.StatusGated((body, _) => DeliveryReport.Parse(body));

    /// <summary>Work items: status-gated.</summary>
    private static readonly OptionalRead<WorkItemsReport> WorkItemsRead =
        OptionalRead.StatusGated((body, _) => WorkItemsReport.Parse(body));

    /// <summary>Azure cost: status-gated.</summary>
    private static readonly OptionalRead<CostReport> CostRead =
        OptionalRead.StatusGated((body, _) => CostReport.Parse(body));

    /// <summary>Deployments in flight: status-gated.</summary>
    private static readonly OptionalRead<DeploymentsReport> DeploymentsRead =
        OptionalRead.StatusGated((body, _) => DeploymentsReport.Parse(body));

    /// <summary>Resource Health: status-gated.</summary>
    private static readonly OptionalRead<ResourceHealthReport> ResourceHealthRead =
        OptionalRead.StatusGated((body, _) => ResourceHealthReport.Parse(body));

    /// <summary>
    /// A node's own count of its calls (<see cref="TelemetrySnapshot"/>). Like the version, a courtesy: a node without
    /// the endpoint, or one that does not answer in time, has no numbers, and that is no failure. Status-gated like the
    /// other report reads: only a 2xx answer is read.
    /// </summary>
    public Task<TelemetrySnapshot?> ReadTelemetryAsync(Uri baseAddress, string telemetryPath, CancellationToken cancellationToken) =>
        ReadAsync(ProbeUrl.Combine(baseAddress, telemetryPath), TelemetryRead, cancellationToken);

    /// <summary>
    /// The entries of a node's detailed health check (<see cref="HealthDetail"/>). A courtesy like the telemetry: no
    /// answer, or anything but the expected JSON, is no entries. Read by the status-agnostic rule
    /// (<see cref="OptionalRead.AnyStatus{T}"/>), unlike the status-gated report reads: a failing health check answers
    /// 503 with the same JSON, and that answer is the one worth reading.
    /// </summary>
    public Task<HealthDetail?> ReadHealthDetailAsync(Uri baseAddress, string detailPath, CancellationToken cancellationToken) =>
        ReadAsync(ProbeUrl.Combine(baseAddress, detailPath), HealthDetailRead, cancellationToken);

    /// <summary>
    /// The build a node runs (<see cref="BuildInfo"/>), from its build endpoint. A courtesy like the telemetry: no
    /// answer, another status or anything but the expected JSON is no build facts.
    /// </summary>
    public Task<BuildInfo?> ReadBuildAsync(Uri baseAddress, string buildPath, CancellationToken cancellationToken) =>
        ReadAsync(ProbeUrl.Combine(baseAddress, buildPath), BuildRead, cancellationToken);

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
        return ReadAsync(ProbeUrl.ResolveRelative(pageAddress, buildPath), BuildRead, cancellationToken);
    }

    /// <summary>The system's delivery facts (<see cref="DeliveryReport"/>), from the address the topology gives.</summary>
    public Task<DeliveryReport?> ReadDeliveryAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, DeliveryRead, cancellationToken);

    /// <summary>The work items the system's bots are handling (<see cref="WorkItemsReport"/>), from <c>workitems.json</c>.</summary>
    public Task<WorkItemsReport?> ReadWorkItemsAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, WorkItemsRead, cancellationToken);

    /// <summary>What the system cost in Azure (<see cref="CostReport"/>), from the address the topology gives.</summary>
    public Task<CostReport?> ReadCostAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, CostRead, cancellationToken);

    /// <summary>The system's deployments in flight (<see cref="DeploymentsReport"/>), from the address the topology gives.</summary>
    public Task<DeploymentsReport?> ReadDeploymentsAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, DeploymentsRead, cancellationToken);

    /// <summary>What Resource Health said of the system's resources (<see cref="ResourceHealthReport"/>), from <c>containers.json</c>.</summary>
    public Task<ResourceHealthReport?> ReadResourceHealthAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, ResourceHealthRead, cancellationToken);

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

        var outcome = await ProbeTransport.GetAsync(
            http,
            address,
            Timeout,
            time,
            HttpCompletionOption.ResponseContentRead,
            cancellationToken);

        return outcome.Failure is null && outcome.Status is { } status && spec.Reads(status)
            ? spec.Parse(outcome.Body, time.GetUtcNow())
            : null;
    }

}
