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
    public static readonly ProbeTarget Probe = new(Node, "/_healthcheck", "/_version");

    /// <summary>The <see cref="ProbeTarget" /> of the well-known node without a version path.</summary>
    public static readonly ProbeTarget ProbeWithoutVersion = new(Node, "/_healthcheck", null);

    /// <summary>A fresh <see cref="SignallingTimeProvider" /> for the test to advance.</summary>
    internal static SignallingTimeProvider Time() => new();

    /// <summary>A <see cref="NodeProber" /> on the given handler and the given time provider.</summary>
    internal static NodeProber Prober(StubHandler handler, SignallingTimeProvider time) => new(new HttpClient(handler), time);
}
