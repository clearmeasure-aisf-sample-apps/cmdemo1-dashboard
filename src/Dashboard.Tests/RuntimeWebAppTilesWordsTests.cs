namespace Dashboard.Tests;

/// <summary>
/// #3282: the web app tile's fixed words (the "req", "exceptions" and "error" nouns, the "CPU " lead, the " in flight"
/// tail and the "ready, no traffic" verdict) are named once as private consts of <c>RuntimeWebAppTiles</c>. These tests
/// pin the exact text the tile says, built only through <see cref="RuntimePayloadBuilder.Build"/>, and a source-scan
/// guard that each word is typed only in its const declaration.
/// </summary>
public class RuntimeWebAppTilesWordsTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);
    private static readonly Uri FrontDoorUrl = new("https://fd-uat.example.net");
    private static readonly string[] Regions = ["westus3", "eastus2"];

    private static string WebAppTiles => RuntimeTileSources.Text("RuntimeWebAppTiles.cs");

    /// <summary>uat with ui behind its Front Door endpoint: a primary and a standby node, both answering 200.</summary>
    private static EnvironmentStatus Uat()
    {
        var uat = new EnvironmentStatus(TopologyParser.Parse($$"""
            { "environments": [ { "name": "uat", "deployables": [ {
                "name": "ui", "frontDoor": "{{FrontDoorUrl}}", "nodes": [
                  { "name": "uat-0", "region": "{{Regions[0]}}", "role": "primary", "url": "https://uat-0.example.net" },
                  { "name": "uat-1", "region": "{{Regions[1]}}", "role": "standby", "url": "https://uat-1.example.net" } ] } ] } ] }
            """).Topology!.Environments[0]);
        var deployable = uat.Deployables[0];
        foreach (var target in new[] { deployable.FrontDoor!, deployable.Nodes[0], deployable.Nodes[1] })
        {
            target.Record(new ProbeResult(HealthClassifier.FromStatusCode(200), 200, 40, Now, "2.4.21"));
        }

        return uat;
    }

    private static RuntimeTile Tile(EnvironmentStatus uat, string alias)
    {
        var nodes = uat.Deployables[0].Nodes.Select((node, index) => new RuntimeNode(
            $"app_{index}", RuntimeNodeKind.WebApp, $"uat-{index}", node.Url, "ui", node.Role, Regions[index], $"region_{index}"));
        var frontDoor = new RuntimeNode("fd_ui", RuntimeNodeKind.FrontDoor, "fd-uat", FrontDoorUrl, "ui");
        var payload = RuntimePayloadBuilder.Build(new RuntimeManifest("uat", [frontDoor, .. nodes], [], []), new RuntimePayloadBuilder.RuntimeUpdate(uat, null, TimeZoneInfo.Utc));
        return payload.Nodes.Single(tile => tile.Alias == alias);
    }

    private static string[] TelemetryTexts(int requests, int errors, ProcessVitals? vitals)
    {
        var uat = Uat();
        uat.Deployables[0].Nodes[0].RecordTelemetry(new TelemetrySnapshot(requests, requests, 0, errors, null, 0, 0, 0, null, 0, Now) { Process = vitals });
        return [.. Tile(uat, "app_0").Lines.Select(line => line.Text)];
    }

    [Fact]
    public void TheTrafficLineSaysTheRequestsPerMinute()
    {
        var texts = TelemetryTexts(120, 0, null);

        Assert.Equal("120 req" + RuntimePayloadBuilder.PerMinute, texts[1]);
        Assert.Equal("120 req/min", texts[1]);
    }

    [Fact]
    public void TheFailuresLineSaysTheExceptionsPerMinute()
    {
        var texts = TelemetryTexts(5, 0, new ProcessVitals(null, null, null, null, null, 3, null));

        Assert.Equal("0 errors" + RuntimePayloadBuilder.PartSeparator + "3 exceptions" + RuntimePayloadBuilder.PerMinute, texts[2]);
        Assert.Equal("0 errors · 3 exceptions/min", texts[2]);
    }

    [Theory]
    [InlineData(1, "1 error")]
    [InlineData(2, "2 errors")]
    public void TheFailuresLineSaysTheErrorsInTheirNumber(int errors, string line)
    {
        var texts = TelemetryTexts(5, errors, null);

        Assert.Equal(line, texts[2]);
    }

    [Fact]
    public void TheProcessLineLeadsWithCpuAndEndsWithTheRequestsInFlight()
    {
        var texts = TelemetryTexts(5, 0, new ProcessVitals(41.7, null, null, null, 7, null, null));

        Assert.Equal("CPU 42 %" + RuntimePayloadBuilder.PartSeparator + "7 in flight", texts[3]);
        Assert.StartsWith("CPU ", texts[3], StringComparison.Ordinal);
        Assert.EndsWith(" in flight", texts[3], StringComparison.Ordinal);
    }

    [Fact]
    public void AHealthyNodeTheTrafficSkipsSaysItsRoleReadyWithNoTraffic()
    {
        var standby = Tile(Uat(), "app_1");

        Assert.Equal("standby: ready, no traffic", standby.Lines[^1].Text);
        Assert.Equal(RuntimeLineTone.Muted, standby.Lines[^1].Tone);
    }

    public static TheoryData<string> TileWords =>
    [
        "\"req\"",
        "\"exceptions\"",
        "\"error\"",
        "\"CPU \"",
        "\" in flight\"",
        "\"ready, no traffic\""
    ];

    [Theory]
    [MemberData(nameof(TileWords))]
    public void TheTileWordIsTypedOnlyInItsConstDeclaration(string literal)
    {
        var source = WebAppTiles;
        var lines = source.Split('\n').Where(line => line.Contains(literal, StringComparison.Ordinal)).ToList();

        Assert.True(source.Length > 2_000, "only a few characters read from the web app tiles: the guard is checking nothing");
        Assert.Single(lines);
        Assert.Contains("private const string ", lines[0], StringComparison.Ordinal);
        Assert.Equal(1, MarkupGuards.CountOccurrences(source, literal));
    }

    [Theory]
    [InlineData("CPU ")]
    [InlineData(" in flight")]
    [InlineData("ready, no traffic")]
    public void TheInterpolatedWordIsNotTypedInlineInAnInterpolation(string word)
    {
        var source = WebAppTiles;

        Assert.DoesNotContain("$\"" + word, source, StringComparison.Ordinal);
        var code = source.Split('\n').Where(line => !line.TrimStart().StartsWith("///", StringComparison.Ordinal));
        Assert.Single(code, line => line.Contains(word, StringComparison.Ordinal));
    }
}
