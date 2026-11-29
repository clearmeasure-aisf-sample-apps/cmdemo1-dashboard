namespace Dashboard.Tests;

/// <summary>
/// The ObjectMother of the NodeProber test fixtures: the well-known node and container-app Uris, a
/// <see cref="ContainerAppTarget" />, a <see cref="SignallingTimeProvider" />, and the
/// <see cref="NodeProber" /> factory. The four NodeProber* test classes read their fixtures from here by name
/// instead of re-declaring them.
/// </summary>
public static class NodeProberMother
{
    /// <summary>The well-known demo node the NodeProber tests probe.</summary>
    public static readonly Uri Node = new("https://app-demo-tdd-ui.azurewebsites.net");

    /// <summary>The well-known demo container app the NodeProber tests probe.</summary>
    public static readonly Uri App = new("https://ca-demo-tdd-ui.graybush-1.southcentralus.azurecontainerapps.io");

    /// <summary>The <see cref="ContainerAppTarget" /> of the well-known container app and its health path.</summary>
    public static readonly ContainerAppTarget Target = new(App, "/_healthcheck");

    /// <summary>The <see cref="ProbeTarget" /> of the well-known node: its health path and its version path.</summary>
    public static readonly ProbeTarget Probe = new(Node, new NodePath("/_healthcheck"), new NodePath("/_version"));

    /// <summary>The <see cref="ProbeTarget" /> of the well-known node without a version path.</summary>
    public static readonly ProbeTarget ProbeWithoutVersion = new(Node, new NodePath("/_healthcheck"), null);

    /// <summary>The <see cref="ProbeTarget" /> of the well-known node's health detail path.</summary>
    public static readonly ProbeTarget HealthDetail = new(Node, new NodePath("/_healthcheck/detailed"));

    /// <summary>The <see cref="ProbeTarget" /> of the well-known node's telemetry path.</summary>
    public static readonly ProbeTarget Telemetry = new(Node, new NodePath("/_telemetry"));

    /// <summary>The address of the well-known <c>containers.json</c> report the NodeProber tests read.</summary>
    public static readonly Uri Containers = new("https://raw.githubusercontent.com/org/demo-system/status/containers.json");

    /// <summary>A version endpoint body: the node's version with its commit suffix.</summary>
    public const string VersionJson = "{\"version\":\"2.4.21+0a1b2c3\"}";

    /// <summary>The health-detail entries body the NodeProber tests answer with.</summary>
    public const string HealthDetailJson =
        """
        {
            "entries": [
                { "name": "DataAccess", "status": "Unhealthy", "description": "Login failed", "durationMs": 42.1 },
                { "name": "LlmGateway", "status": "Healthy" }
            ]
        }
        """;

    /// <summary>The telemetry body the NodeProber tests answer with.</summary>
    public const string TelemetryJson =
        """
        {
            "requests": { "perMinute": 12, "frontDoor": 9, "direct": 3, "errors": 1, "p95Ms": 88 },
            "probes": { "perMinute": 4, "frontDoor": 2 },
            "sql": { "perMinute": 30 },
            "http": { "perMinute": 5 }
        }
        """;

    /// <summary>What the page's Build writes beside <c>index.html</c>: the dashboard's own build facts body.</summary>
    public const string OwnBuildFacts = "{ \"version\": \"1.0.57\", \"commit\": \"5c0ffee5c0ffee5c0ffee\", \"builtAt\": \"2026-10-04T20:00:00Z\"}";

    /// <summary>A <c>containers.json</c> report body with one healthy reading.</summary>
    public const string ContainersReport =
        "{ \"generated\": \"2026-10-04T21:37:00Z\", \"resources\": { \"nonprod\": [ { \"id\": \"/s/kv\", \"health\": { \"status\": \"available\", \"source\": \"resourceHealth\", \"checkedAt\": \"2026-10-04T21:37:00Z\" } } ] } }";

    /// <summary>A fresh <see cref="SignallingTimeProvider" /> for the test to advance.</summary>
    internal static SignallingTimeProvider Time() => new();

    /// <summary>A <see cref="NodeProber" /> on the given handler and the given time provider.</summary>
    internal static NodeProber Prober(StubHandler handler, SignallingTimeProvider time) => new(new HttpClient(handler), time);

    /// <summary>The option Blazor's browser HTTP handler passes to <c>fetch</c>.</summary>
    internal static object? FetchOption(HttpRequestMessage request, string name) =>
        request.Options.TryGetValue(new HttpRequestOptionsKey<IDictionary<string, object>>("WebAssemblyFetchOptions"), out var options)
        && options.TryGetValue(name, out var value)
            ? value
            : null;

    /// <summary>True for a request the browser makes without reading the answer (fetch mode no-cors).</summary>
    internal static bool NoCors(HttpRequestMessage request) => Equals(FetchOption(request, "mode"), "no-cors");

    /// <summary>True for the version endpoint of a probe request: the <c>/_version</c> absolute path.</summary>
    public static bool IsVersion(HttpRequestMessage request) => request.RequestUri!.AbsolutePath == "/_version";
}
