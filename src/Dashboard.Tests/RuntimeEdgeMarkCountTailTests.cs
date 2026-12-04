namespace Dashboard.Tests;

/// <summary>
/// #3227: the "&lt;mark text&gt; · &lt;count&gt; &lt;word&gt;" tail of an arrow's text has one owner in
/// <c>RuntimeEdgeMarks</c>, a private <c>WithCount</c>, and its unit words are named consts beside the other arrow words.
/// </summary>
public class RuntimeEdgeMarkCountTailTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 1, 0, 0, TimeSpan.Zero);
    private static readonly Uri Page = new("http://localhost:5210/");

    private static string Source() => File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimeEdgeMarks.cs")));

    [Theory]
    [InlineData("""private const string ProbesWord = "probes";""")]
    [InlineData("""private const string BackgroundWord = "background";""")]
    public void EachUnitWordIsDeclaredOnceAsAPrivateConst(string declaration)
    {
        Assert.Equal(1, MarkupGuards.CountOccurrences(Source(), declaration));
    }

    [Fact]
    public void WithCountIsDeclared()
    {
        Assert.Contains("private static string WithCount(", Source(), StringComparison.Ordinal);
    }

    [Fact]
    public void ThePartSeparatorIsInterpolatedOnlyOnce()
    {
        var source = Source();

        Assert.Equal(1, MarkupGuards.CountOccurrences(source, "{RuntimePayloadBuilder.PartSeparator}"));
        Assert.DoesNotContain("FrontDoorProbes} probes\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("SqlBackground} background\"", source, StringComparison.Ordinal);
    }

    [Fact]
    public void AnOriginWithZeroFrontDoorProbesSaysItsBareRole()
    {
        var topology = TopologyParser.Parse(WebAppDiagram.Topology).Topology!;
        var uat = new EnvironmentStatus(topology.Environments.Single(environment => environment.Name == "uat"));
        uat.Deployables[0].FrontDoor!.Record(Answer());
        uat.Deployables[0].Nodes[0].Record(Answer());
        uat.Deployables[0].Nodes[0].RecordTelemetry(TelemetrySnapshots.Quiet(Now) with { FromFrontDoor = 10, FrontDoorProbes = 0 });
        uat.Deployables[0].Nodes[1].Record(Answer());

        var manifest = RuntimeManifestParser.ParseManifest(WebAppDiagram.Sample("uat.json")).Value!;
        var payload = RuntimePayloadBuilder.Build(manifest, new RuntimePayloadBuilder.RuntimeUpdate(uat, Page, TimeZoneInfo.Utc));
        var mark = payload.Edges.Single(edge => edge.Id == "fd_ui-to-app_ui_primary");

        Assert.Equal("first, while healthy", mark.Text);
        Assert.Equal("10", mark.Number);
    }

    private static ProbeResult Answer() => new(HealthClassifier.FromStatusCode(200), 200, 40, Now, "2.4.21");
}
