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
                ? Unreachable(checkedAt, NoAnswer)
                : Unreachable(checkedAt, NodeNotReadable);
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

    /// <summary>
    /// The sentence a node's probe says when the browser could not read an answer at all: a network failure, or
    /// an origin the node refuses.
    /// </summary>
    private const string NodeNotReadable =
        "The browser could not read an answer: the network failed, or the node does not allow this origin (CORS).";

    /// <summary>
    /// The sentence a container app's probe says when the browser got no answer at all: a network failure, or
    /// nothing that answers at the address.
    /// </summary>
    private const string NothingAnswers =
        "The browser got no answer: the network failed, or nothing answers at the address.";

    /// <summary>The shared timeout clause (<see cref="ProbeDefaults.NoAnswerWithin" />) as a sentence of its own,
    /// capitalised and full-stopped: <c>No answer within 10 s.</c></summary>
    private string NoAnswer
    {
        get
        {
            var clause = ProbeDefaults.NoAnswerWithin(Timeout);
            return $"{char.ToUpperInvariant(clause[0])}{clause[1..]}.";
        }
    }

    /// <summary>Whole milliseconds since <paramref name="started" />, rounded the way <see cref="Math.Round(double)" /> rounds.</summary>
    private int Elapsed(long started) => (int)Math.Round(time.GetElapsedTime(started).TotalMilliseconds);

    private static ProbeResult Unreachable(DateTimeOffset checkedAt, string detail) =>
        new(HealthState.Unreachable, StatusCode: null, LatencyMs: null, checkedAt, Detail: detail);

    /// <summary>
    /// The container-app answer with no status, not opaque, no latency, and a sentence of why: the no-answer shape
    /// the two failure arms of <see cref="ProbeContainerAppAsync" /> share.
    /// </summary>
    private static ContainerAppAnswer NoAnswerFrom(string path, bool readsHealth, DateTimeOffset checkedAt, string detail) =>
        new(path, readsHealth, StatusCode: null, Opaque: false, LatencyMs: null, checkedAt, Detail: detail);

    /// <summary>
    /// Asks a container app (<see cref="ContainerAppProbe"/>) at its health path (<c>/_healthcheck</c> by default),
    /// never the root page. An answer the browser may not read (the app does not allow this page's origin) is asked
    /// again without reading it, so an app that answers is told from one that does not; with
    /// <paramref name="corsRefused"/> it is asked that way at once, one request per probe. Never throws for a failing
    /// app: no answer is an answer without a status. Only the caller's cancellation throws.
    /// </summary>
    public async Task<ContainerAppAnswer> ProbeContainerAppAsync(ContainerAppTarget target, ProbeKind probe, bool corsRefused, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);
        var path = target.PathFor(probe);
        var readsHealth = target.ReadsHealth(probe);
        var address = ProbeUrl.Combine(target.Url, path);
        var checkedAt = time.GetUtcNow();
        var started = time.GetTimestamp();

        if (!corsRefused)
        {
            var readable = await ProbeTransport.GetAsync(
                http,
                address,
                Timeout,
                time,
                HttpCompletionOption.ResponseContentRead,
                caller: cancellationToken);

            if (readable.Failure is not { } readFailure)
            {
                return new ContainerAppAnswer(
                    path,
                    readsHealth,
                    readable.Status!.Value,
                    false,
                    Elapsed(started),
                    checkedAt,
                    HealthyPayload: ContainerAppProbe.IsHealthyPayload(readable.Status.Value, readable.Body));
            }

            if (readFailure != ProbeDefaults.NotReadable)
            {
                // The wait ended before any answer came.
                return NoAnswerFrom(path, readsHealth, checkedAt, NoAnswer);
            }

            // Not readable: refused by CORS, or no answer at all. Asked without reading, the browser tells which.
            started = time.GetTimestamp();
        }

        var opaque = await ProbeTransport.GetAsync(
            http,
            address,
            Timeout,
            time,
            HttpCompletionOption.ResponseHeadersRead,
            configure: request => request.SetBrowserRequestMode(BrowserRequestMode.NoCors),
            onLinkedToken: null,
            caller: cancellationToken);

        return opaque.Failure is { } failure
            ? NoAnswerFrom(path, readsHealth, checkedAt,
                  failure == ProbeDefaults.NotReadable ? NothingAnswers : NoAnswer)
            : new ContainerAppAnswer(path, readsHealth, null, true, Elapsed(started), checkedAt);
    }

    /// <summary>The version is a courtesy: when it cannot be read, the node has no version, not a failure.</summary>
    private async Task<string?> ReadVersionAsync(Uri address, CancellationToken cancellationToken)
    {
        try
        {
            using var request = ProbeTransport.NewRequest(address);
            using var response = await http.SendAsync(request, cancellationToken);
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
    /// the endpoint, or one that does not answer in time, has no numbers, and that is no failure.
    /// </summary>
    public async Task<TelemetrySnapshot?> ReadTelemetryAsync(Uri baseAddress, string telemetryPath, CancellationToken cancellationToken)
    {
        var outcome = await ProbeTransport.GetAsync(
            http,
            ProbeUrl.Combine(baseAddress, telemetryPath),
            Timeout,
            time,
            HttpCompletionOption.ResponseContentRead,
            cancellationToken);

        return outcome.Failure is null && outcome.Status is >= 200 and < 300
            ? TelemetrySnapshot.Parse(outcome.Body!, time.GetUtcNow())
            : null;
    }

    /// <summary>
    /// The entries of a node's detailed health check (<see cref="HealthDetail"/>). A courtesy like the telemetry: no
    /// answer, or anything but the expected JSON, is no entries. The body is read whatever the HTTP status: a health
    /// check that fails answers 503 with the same JSON, and that answer is the one worth reading.
    /// </summary>
    public async Task<HealthDetail?> ReadHealthDetailAsync(Uri baseAddress, string detailPath, CancellationToken cancellationToken)
    {
        var outcome = await ProbeTransport.GetAsync(
            http,
            ProbeUrl.Combine(baseAddress, detailPath),
            Timeout,
            time,
            HttpCompletionOption.ResponseContentRead,
            cancellationToken);

        // A health check that fails answers 503 with the same JSON; the body is read whatever the status.
        return outcome.Failure is null ? HealthDetail.Parse(outcome.Body, time.GetUtcNow()) : null;
    }

    /// <summary>
    /// The build a node runs (<see cref="BuildInfo"/>), from its build endpoint. A courtesy like the telemetry: no
    /// answer, another status or anything but the expected JSON is no build facts.
    /// </summary>
    public Task<BuildInfo?> ReadBuildAsync(Uri baseAddress, string buildPath, CancellationToken cancellationToken) =>
        ReadAsync(ProbeUrl.Combine(baseAddress, buildPath), BuildInfo.Parse, cancellationToken);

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
        return own is null ? Task.FromResult<BuildInfo?>(null) : ReadAsync(own, BuildInfo.Parse, cancellationToken);
    }

    /// <summary>The system's delivery facts (<see cref="DeliveryReport"/>), from the address the topology gives.</summary>
    public Task<DeliveryReport?> ReadDeliveryAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, DeliveryReport.Parse, cancellationToken);

    /// <summary>The work items the system's bots are handling (<see cref="WorkItemsReport"/>), from <c>workitems.json</c>.</summary>
    public Task<WorkItemsReport?> ReadWorkItemsAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, WorkItemsReport.Parse, cancellationToken);

    /// <summary>What the system cost in Azure (<see cref="CostReport"/>), from the address the topology gives.</summary>
    public Task<CostReport?> ReadCostAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, CostReport.Parse, cancellationToken);

    /// <summary>The system's deployments in flight (<see cref="DeploymentsReport"/>), from the address the topology gives.</summary>
    public Task<DeploymentsReport?> ReadDeploymentsAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, DeploymentsReport.Parse, cancellationToken);

    /// <summary>What Resource Health said of the system's resources (<see cref="ResourceHealthReport"/>), from <c>containers.json</c>.</summary>
    public Task<ResourceHealthReport?> ReadResourceHealthAsync(Uri address, CancellationToken cancellationToken) =>
        ReadAsync(address, ResourceHealthReport.Parse, cancellationToken);

    /// <summary>An optional JSON answer, read with the node's timeout: null whenever it cannot be read.</summary>
    private async Task<T?> ReadAsync<T>(Uri address, Func<string?, T?> parse, CancellationToken cancellationToken)
        where T : class
    {
        var outcome = await ProbeTransport.GetAsync(
            http,
            address,
            Timeout,
            time,
            HttpCompletionOption.ResponseContentRead,
            cancellationToken);

        return outcome.Failure is null && outcome.Status is >= 200 and < 300
            ? parse(outcome.Body)
            : null;
    }

}
