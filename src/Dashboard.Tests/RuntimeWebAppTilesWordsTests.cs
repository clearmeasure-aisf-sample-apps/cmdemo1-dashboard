namespace Dashboard.Tests;

/// <summary>
/// #3282: the fixed words of the web app tile (the "req", "exceptions" and "error" nouns, the "CPU " lead, the
/// " in flight" tail and the "ready, no traffic" verdict) are private consts of <c>RuntimeWebAppTiles</c>. These tests pin
/// the tile text character for character, and a source scan pins that each word is typed once, as its const.
/// </summary>
public class RuntimeWebAppTilesWordsTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);
    private readonly SignallingTimeProvider _time = new();

    private static string WebAppTiles => File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimeWebAppTiles.cs")));

    private async Task<RuntimeTile> PrimaryTileAsync(string telemetry)
    {
        var monitor = Optics.Monitor(new StubHandler(request => Optics.Answer(request, telemetry: telemetry)), _time);
        await monitor.CheckAllAsync(ProbeKind.Health, CancellationToken.None);
        var manifest = new RuntimeManifest(
            "uat",
            [new RuntimeNode("app_ui_primary", RuntimeNodeKind.WebApp, "uat-west", new Uri("https://uat-west.example.net"), "ui", "primary", "westus3", "region_primary")],
            [],
            []);
        return RuntimePayloadBuilder.Build(manifest, new RuntimePayloadBuilder.RuntimeUpdate(monitor.Environments[1], null, TimeZoneInfo.Utc)).Nodes.Single();
    }

    private static string[] Texts(RuntimeTile tile) => [.. tile.Lines.Select(line => line.Text)];

    [Fact]
    public async Task TheRequestsLineSaysTheCountWithReqAndThePerMinuteMark()
    {
        var tile = await PrimaryTileAsync(Optics.Telemetry(requests: 120));

        Assert.Contains("120 req" + RuntimePayloadBuilder.PerMinute + " · p95 85 ms", Texts(tile));
        Assert.Equal("120 req/min", RuntimeWebAppTiles.PerMinuteRate(120, "req"));
    }

    [Theory]
    [InlineData(1, 3, "1 error · 3 exceptions/min")]
    [InlineData(2, 0, "2 errors · 0 exceptions/min")]
    [InlineData(0, 7, "0 errors · 7 exceptions/min")]
    public async Task TheFailedLineSaysTheErrorsAndTheExceptionsPerMinute(int errors, int exceptions, string expected)
    {
        var tile = await PrimaryTileAsync(Optics.Telemetry(errors: errors, exceptions: exceptions));

        Assert.Contains(expected, Texts(tile));
    }

    [Fact]
    public async Task TheErrorsOfAnAppWithoutVitalsAreCountedAlone()
    {
        var tile = await PrimaryTileAsync(Optics.Telemetry(errors: 1, uptime: null));

        Assert.Contains("1 error", Texts(tile));
    }

    [Fact]
    public async Task TheVitalsLineLeadsWithCpuAndEndsWithInFlight()
    {
        var tile = await PrimaryTileAsync(Optics.Telemetry(cpu: 41.7));

        Assert.Contains("CPU 42 % · 412 MB · 2 in flight", Texts(tile));
        Assert.Contains("CPU " + VitalsText.Cpu(41.7) + " · ", Texts(tile)[3], StringComparison.Ordinal);
        Assert.EndsWith(" · 2 in flight", Texts(tile)[3], StringComparison.Ordinal);
    }

    [Fact]
    public void AHealthyStandbyThatServesNoTrafficSaysReadyNoTraffic()
    {
        var parsed = TopologyParser.Parse("""
            { "environments": [ { "name": "uat", "deployables": [ {
                "name": "ui", "frontDoor": "https://fd-uat.example.net", "nodes": [
                  { "name": "uat-0", "region": "westus3", "role": "primary", "url": "https://uat-0.example.net" },
                  { "name": "uat-1", "region": "eastus2", "role": "standby", "url": "https://uat-1.example.net" } ] } ] } ] }
            """).Topology!.Environments[0];
        var uat = new EnvironmentStatus(parsed);
        var deployable = uat.Deployables[0];
        foreach (var target in new[] { deployable.FrontDoor!, deployable.Nodes[0], deployable.Nodes[1] })
        {
            target.Record(new ProbeResult(HealthState.Healthy, 200, 40, Now, "2.4.21"));
        }

        var nodes = deployable.Nodes.Select((node, index) => new RuntimeNode(
            $"app_{index}", RuntimeNodeKind.WebApp, $"uat-{index}", node.Url, "ui", node.Role, index == 0 ? "westus3" : "eastus2", $"region_{index}"));
        var frontDoor = new RuntimeNode("fd_ui", RuntimeNodeKind.FrontDoor, "fd-uat", new Uri("https://fd-uat.example.net"), "ui");
        var payload = RuntimePayloadBuilder.Build(new RuntimeManifest("uat", [frontDoor, .. nodes], [], []), new RuntimePayloadBuilder.RuntimeUpdate(uat, null, TimeZoneInfo.Utc));
        var standby = payload.Nodes.Single(tile => tile.Alias == "app_1");

        Assert.Equal("standby: ready, no traffic", standby.Lines[^1].Text);
        Assert.Equal(RuntimeLineTone.Muted, standby.Lines[^1].Tone);
    }

    [Theory]
    [InlineData("RequestsNoun", "\"req\"")]
    [InlineData("ExceptionsNoun", "\"exceptions\"")]
    [InlineData("ErrorNoun", "\"error\"")]
    [InlineData("CpuLead", "\"CPU \"")]
    [InlineData("InFlightTail", "\" in flight\"")]
    [InlineData("ReadyNoTraffic", "\"ready, no traffic\"")]
    public void TheTileWordIsTypedOnlyAsItsConst(string name, string literal)
    {
        var source = WebAppTiles;

        Assert.Equal(1, MarkupGuards.CountOccurrences(source, literal));
        Assert.Contains($"private const string {name} = {literal};", source, StringComparison.Ordinal);
        Assert.True(MarkupGuards.CountOccurrences(source, name) >= 2, $"{name} is declared but never read");
    }

    [Theory]
    [InlineData("$\"CPU ")]
    [InlineData("} in flight\"")]
    [InlineData("}: ready, no traffic\"")]
    [InlineData("Plural.Of(errors, \"error\")")]
    [InlineData(", \"req\")")]
    [InlineData(", \"exceptions\")")]
    public void NoMemberRetypesATileWordInline(string retyped) =>
        Assert.DoesNotContain(retyped, WebAppTiles, StringComparison.Ordinal);
}
