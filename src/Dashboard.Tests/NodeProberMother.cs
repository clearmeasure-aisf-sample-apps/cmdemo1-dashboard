namespace Dashboard.Tests;

/// <summary>
/// The ObjectMother of the <see cref="NodeProber" /> tests: the well-known node and container-app addresses, the
/// containers-report address, a fresh <see cref="SignallingTimeProvider" /> and the one place the prober is built
/// from a <see cref="StubHandler" />. The four NodeProber test classes read their fixtures by name from here rather
/// than re-declaring the same Uris, time provider and prober construction in every file.
/// </summary>
internal static class NodeProberMother
{
    /// <summary>The node the probe tests stand on: a web app on the Azure-Web-App host.</summary>
    public static readonly Uri Node = new("https://app-demo-tdd-ui.azurewebsites.net");

    /// <summary>The container app the container-app probes stand on: the graybush southcentralus address.</summary>
    public static readonly Uri App = new("https://ca-demo-tdd-ui.graybush-1.southcentralus.azurecontainerapps.io");

    /// <summary>The containers-report address the resource-health tests read <c>containers.json</c> from.</summary>
    public static readonly Uri Containers = new("https://raw.githubusercontent.com/org/demo-system/status/containers.json");

    /// <summary>The container-app target the container-app probes stand on: <see cref="App" /> with the health path
    /// the probes ask.</summary>
    public static readonly ContainerAppTarget Target = new(App, "/_healthcheck");

    /// <summary>A fresh <see cref="SignallingTimeProvider" />: a test that advances time needs its own instance, so
    /// the mother hands out a new one rather than sharing one across tests or classes.</summary>
    public static SignallingTimeProvider Time() => new();

    /// <summary>The one prober the tests stand on, built from the <paramref name="handler" /> and the test's own
    /// <paramref name="time" /> (a <see cref="SignallingTimeProvider" />, so the test can advance the clock).</summary>
    public static NodeProber Prober(StubHandler handler, TimeProvider time) => new(new HttpClient(handler), time);
}
