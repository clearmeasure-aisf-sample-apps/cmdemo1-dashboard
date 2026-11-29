namespace Dashboard.Tests;

/// <summary>
/// Pins the per-minute rates of <see cref="RuntimePayloadBuilder" /> and <c>RuntimeWebAppTiles</c> ("{count} {noun}/min"): the calls unit of the
/// edges, and the request and exception parts of a web app's tile, all read from one per-minute mark.
/// </summary>
public class RuntimePerMinuteRateTests
{
    private readonly SignallingTimeProvider _time = new();

    [Fact]
    public void TheCallsUnitIsCallsPerMinute() => Assert.Equal("calls/min", RuntimePayloadBuilder.CallsUnit);

    [Fact]
    public async Task TheRequestAndExceptionPartsAreCountsPerMinute()
    {
        var monitor = Optics.Monitor(new StubHandler(request => Optics.Answer(request, telemetry: Optics.Telemetry(requests: 12, exceptions: 3))), _time);
        await monitor.CheckAllAsync(ProbeKind.Health, CancellationToken.None);
        var manifest = new RuntimeManifest(
            "uat",
            [new RuntimeNode("app_ui_primary", RuntimeNodeKind.WebApp, "uat-west", new Uri("https://uat-west.example.net"), "ui", "primary", "westus3", "region_primary")],
            [],
            []);

        var tile = RuntimePayloadBuilder.Build(manifest, new RuntimePayloadBuilder.RuntimeUpdate(monitor.Environments[1], null, TimeZoneInfo.Utc)).Nodes.Single();
        var parts = tile.Lines.SelectMany(line => line.Parts ?? []).Select(part => part.Text).ToList();

        Assert.Contains("12 req/min", parts);
        Assert.Contains(" · 3 exceptions/min", parts);
    }
}
