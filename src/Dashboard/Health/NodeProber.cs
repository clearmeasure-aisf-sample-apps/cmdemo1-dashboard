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
    /// The await ordering fixes who is heard first: the probe result is reported first, the caller's cancellation is
    /// re-checked after the version await (<see cref="CancellationToken.ThrowIfCancellationRequested" />), and the
    /// version is attached last, so a caller cancellation surfaces even when the probe itself answered.
    /// </summary>
    public async Task<ProbeResult> ProbeAsync(
        Uri baseAddress,
        string probePath,
        string? versionPath,
        CancellationToken cancellationToken)
    {
        var checkedAt = time.GetUtcNow();

        // The probe/version await ordering is deliberate: (1) the version request is STARTED inside
        // ProbeTransport.GetAsync's onLinkedToken callback, so it is linked to the probe's own wait through
        // that linked token and costs no extra timeout; (2) it is AWAITED only at the very end, after the
        // probe has already produced `result` and right where the caller's cancellation is re-checked, which
        // is what keeps a node to one timeout at most.
        Task<string?> version = Task.FromResult<string?>(null);

        var started = time.GetTimestamp();
        var outcome = await ProbeTransport.GetAsync(
            http,
            ProbeUrl.Combine(baseAddress, probePath),
            Timeout,
            time,
            HttpCompletionOption.ResponseHeadersRead,
            configure: null,
            onLinkedToken: linkedToken =>
            {
                if (versionPath is not null)
                    version = ReadVersionAsync(ProbeUrl.Combine(baseAddress, versionPath), linkedToken);
            },
            caller: cancellationToken);

        ProbeResult result;
        if (outcome.Failure is { } failure)
        {
            result = failure == ProbeDefaults.NoAnswerWithin(Timeout)
                ? Unreachable(checkedAt, ProbeDefaults.NoAnswerSentence(Timeout))
                : Unreachable(checkedAt, ProbeDefaults.NodeNotReadable);
        }
        else
        {
            var status = outcome.Status!.Value;
            result = new ProbeResult(HealthClassifier.FromStatusCode(status), status, Elapsed(started), checkedAt);
        }

        // Awaited last, deliberately: the version shares the probe's wait (see the invariant above), so this
        // cannot add a second timeout.
        var reported = await version;
        cancellationToken.ThrowIfCancellationRequested();
        return result with { Version = reported };
    }

    /// <summary>Whole milliseconds since <paramref name="started" />, rounded the way <see cref="Math.Round(double)" /> rounds.</summary>
    private int Elapsed(long started) => (int)Math.Round(time.GetElapsedTime(started).TotalMilliseconds);

    private static ProbeResult Unreachable(DateTimeOffset checkedAt, string detail) =>
        new(HealthState.Unreachable, StatusCode: null, LatencyMs: null, checkedAt, Detail: detail);

    /// <summary>
    /// Asks a container app (<see cref="ContainerAppProbe"/>) at its health path (<c>/_healthcheck</c> by default), never
    /// the root page, and selects one of two strategies by <paramref name="corsRefused"/>: with it, the opaque-only
    /// ask (<see cref="ProbeOpaqueOnly"/>) runs at once, one request per probe; without it, the readable-then-opaque
    /// ask (<see cref="ProbeReadableThenOpaque"/>) runs first, and its not-readable result is asked again without
    /// reading. Never throws for a failing app: no answer is an answer without a status. Only the caller's
    /// cancellation throws.
    /// </summary>
    public async Task<ContainerAppAnswer> ProbeContainerAppAsync(ContainerAppTarget target, ProbeKind probe, bool corsRefused, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);
        var path = target.PathFor(probe);
        var ask = new ContainerAppAsk(path, target.ReadsHealth(probe), ProbeUrl.Combine(target.Url, path), time.GetUtcNow());
        var started = time.GetTimestamp();

        // corsRefused asks without reading at once; otherwise the readable ask first, and its not-readable result
        // is asked again without reading from the moment captured there.
        return corsRefused
            ? await ProbeOpaqueOnly(ask, started, cancellationToken)
            : await ProbeReadableThenOpaque(ask, started, cancellationToken);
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

        if (failure == ProbeDefaults.NotReadable)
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
            ? ask.NoAnswer(failure == ProbeDefaults.NotReadable ? ProbeDefaults.NothingAnswers : ProbeDefaults.NoAnswerSentence(Timeout))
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

    /// <summary>
    /// A node's own count of its calls (<see cref="TelemetrySnapshot"/>). Like the version, a courtesy: a node without
    /// the endpoint, or one that does not answer in time, has no numbers, and that is no failure. Status-gated like the
    /// other report reads: only a 2xx answer is read.
    /// </summary>
    public Task<TelemetrySnapshot?> ReadTelemetryAsync(Uri baseAddress, string telemetryPath, CancellationToken cancellationToken) =>
        ReadAsync(ProbeUrl.Combine(baseAddress, telemetryPath), (body, readAt) => TelemetrySnapshot.Parse(body!, readAt), cancellationToken);

    /// <summary>
    /// The entries of a node's detailed health check (<see cref="HealthDetail"/>). A courtesy like the telemetry: no
    /// answer, or anything but the expected JSON, is no entries. Read by the status-agnostic read
    /// (<see cref="ReadAnyAsync{T}"/>), unlike the status-gated report reads: a failing health check answers 503 with
    /// the same JSON, and that answer is the one worth reading.
    /// </summary>
    public Task<HealthDetail?> ReadHealthDetailAsync(Uri baseAddress, string detailPath, CancellationToken cancellationToken) =>
        ReadAnyAsync(ProbeUrl.Combine(baseAddress, detailPath), (body, readAt) => HealthDetail.Parse(body, readAt), cancellationToken);

    /// <summary>
    /// The build a node runs (<see cref="BuildInfo"/>), from its build endpoint. A courtesy like the telemetry: no
    /// answer, another status or anything but the expected JSON is no build facts.
    /// </summary>
    public Task<BuildInfo?> ReadBuildAsync(Uri baseAddress, string buildPath, CancellationToken cancellationToken) =>
        ReadAsync(ProbeUrl.Combine(baseAddress, buildPath), (body, _) => BuildInfo.Parse(body), cancellationToken);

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
        var own = ProbeUrl.ResolveRelative(pageAddress, buildPath);
        return own is null ? Task.FromResult<BuildInfo?>(null) : ReadAsync(own, (body, _) => BuildInfo.Parse(body), cancellationToken);
    }

    /// <summary>The system's delivery facts (<see cref="DeliveryReport"/>), from the address the topology gives.</summary>
    public Task<DeliveryReport?> ReadDeliveryAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, (body, _) => DeliveryReport.Parse(body), cancellationToken);

    /// <summary>The work items the system's bots are handling (<see cref="WorkItemsReport"/>), from <c>workitems.json</c>.</summary>
    public Task<WorkItemsReport?> ReadWorkItemsAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, (body, _) => WorkItemsReport.Parse(body), cancellationToken);

    /// <summary>What the system cost in Azure (<see cref="CostReport"/>), from the address the topology gives.</summary>
    public Task<CostReport?> ReadCostAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, (body, _) => CostReport.Parse(body), cancellationToken);

    /// <summary>The system's deployments in flight (<see cref="DeploymentsReport"/>), from the address the topology gives.</summary>
    public Task<DeploymentsReport?> ReadDeploymentsAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, (body, _) => DeploymentsReport.Parse(body), cancellationToken);

    /// <summary>What Resource Health said of the system's resources (<see cref="ResourceHealthReport"/>), from <c>containers.json</c>.</summary>
    public Task<ResourceHealthReport?> ReadResourceHealthAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, (body, _) => ResourceHealthReport.Parse(body), cancellationToken);

    /// <summary>
    /// The status-gated read of an optional JSON answer, with the node's timeout: null whenever it cannot be read.
    /// Only a 2xx answer is read; for the courtesy reads (telemetry, build, reports) a non-2xx means there is nothing
    /// to read. Contrast the status-agnostic read the health detail uses (<see cref="ReadAnyAsync{T}"/>).
    /// </summary>
    private Task<T?> ReadAsync<T>(
        Uri address,
        Func<string?, DateTimeOffset, T?> parse,
        CancellationToken cancellationToken)
        where T : class
        => ReadCoreAsync(address, status => status is >= 200 and < 300, parse, cancellationToken);

    /// <summary>
    /// The status-agnostic read, for the health detail only: the body is parsed whenever the browser read an answer
    /// (<see cref="ProbeTransport.Outcome.Failure" /> is null), whatever the HTTP status. The contrast with
    /// <see cref="ReadAsync{T}" /> is deliberate: that status-gated read serves the courtesy reads (telemetry, build,
    /// reports), where a non-2xx means there is nothing to read; the health detail is the one read that is not, because
    /// a failing health check answers 503 with the same JSON a healthy one does, and that answer is the one worth
    /// reading.
    /// </summary>
    private Task<T?> ReadAnyAsync<T>(
        Uri address,
        Func<string?, DateTimeOffset, T?> parse,
        CancellationToken cancellationToken)
        where T : class
        => ReadCoreAsync(address, _ => true, parse, cancellationToken);

    /// <summary>
    /// The one read core both courtesy reads share: the GET with the node's timeout, the body, the parse, and null
    /// whenever the answer cannot be used (<see cref="ProbeTransport.Outcome.Failure" /> is not null, or the status
    /// policy refuses the status). The status policy is the single deliberate difference the two reads keep — see
    /// <see cref="ReadAsync{T}" /> and <see cref="ReadAnyAsync{T}" />.
    /// </summary>
    private async Task<T?> ReadCoreAsync<T>(
        Uri address,
        Func<int, bool> statusPolicy,
        Func<string?, DateTimeOffset, T?> parse,
        CancellationToken cancellationToken)
        where T : class
    {
        var outcome = await ProbeTransport.GetAsync(
            http,
            address,
            Timeout,
            time,
            HttpCompletionOption.ResponseContentRead,
            cancellationToken);

        return outcome.Failure is null && statusPolicy(outcome.Status!.Value)
            ? parse(outcome.Body, time.GetUtcNow())
            : null;
    }

}
