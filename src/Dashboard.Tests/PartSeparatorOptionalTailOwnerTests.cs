namespace Dashboard.Tests;

/// <summary>
/// #3130: the three optional ", &lt;tail&gt;" leads that used to type <c>", "</c> by hand now read
/// <see cref="Dashboard.Health.CardParts.PartSeparator" /> — the SQL edge's p95 tail, the AKS reports as-of tail and
/// a work place title's when tail. The rendered text is pinned against the owner's value, and a source scan asserts
/// none of the three files keeps a second <c>$", {</c> literal.
/// </summary>
public class PartSeparatorOptionalTailOwnerTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);

    private static readonly Uri Page = new("http://localhost:5210/");

    private const string Primary = """{ "alias": "app_ui_primary", "kind": "webapp", "name": "uat-ui", "deployable": "ui", "role": "primary", "url": "https://ui.uat.example.net" }""";
    private const string Database = """{ "alias": "sqldb", "kind": "sql", "name": "sql-uat" }""";
    private const string SingleApp = """{ "name": "ui", "nodes": [ { "name": "uat-ui", "role": "primary", "url": "https://ui.uat.example.net" } ] }""";

    private static RuntimeManifest Manifest(string nodes, string edges) =>
        RuntimeManifestParser.ParseManifest($$"""
            { "environment": "uat", "nodes": [ {{nodes}} ], "edges": [ {{edges}} ] }
            """).Value!;

    private static EnvironmentStatus System(string deployable) =>
        new(TopologyParser.Parse($$"""
            { "environments": [ { "name": "uat", "deployables": [ {{deployable}} ] } ] }
            """).Topology!.Environments[0]);

    private static ProbeResult Answer() => new(HealthState.Healthy, 200, 40, Now, "2.4.21");

    /// <summary>
    /// An SQL edge title with <c>SqlP95Ms</c> set contains the owner's <c>", "</c> followed by the p95 phrase: the
    /// tail reads <see cref="Dashboard.Health.CardParts.PartSeparator" />, not a hand-typed comma.
    /// </summary>
    [Fact]
    public void TheSqlEdgeP95TailReadsThePartSeparator()
    {
        const int p95 = 12;
        var system = System(SingleApp);
        var node = system.Deployables[0].Nodes[0];
        node.Record(Answer());
        node.RecordTelemetry(new TelemetrySnapshot(12, 10, 2, 0, 85, 0, 0, 30, p95, 1, Now));

        var payload = RuntimePayloadBuilder.Build(
            Manifest($"{Primary}, {Database}", """{ "id": "app_ui_primary-to-sqldb", "from": "app_ui_primary", "to": "sqldb", "kind": "sql" }"""),
            new RuntimePayloadBuilder.RuntimeUpdate(system, Page, TimeZoneInfo.Utc));
        var title = payload.Edges.Single(edge => edge.Id == "app_ui_primary-to-sqldb").Title;

        Assert.Contains($", {HistoryText.Percentile95(p95)}", title, StringComparison.Ordinal);
    }

    /// <summary>
    /// The AKS reports sentence with a <c>Generated</c> stamp contains the owner's <c>", "</c> followed by the as-of
    /// words: the tail reads <see cref="Dashboard.Health.CardParts.PartSeparator" />, not a hand-typed comma.
    /// </summary>
    [Fact]
    public void TheAksReportsAsOfTailReadsThePartSeparator()
    {
        var generated = new DateTimeOffset(2026, 10, 4, 21, 55, 0, TimeSpan.Zero);
        var service = new AksService(
            Generated: generated,
            Name: null,
            ResourceGroup: null,
            Location: null,
            Availability: new AksAvailability("Available", null, null, null),
            PowerState: "Running",
            ProvisioningState: null,
            KubernetesVersion: null,
            Tier: null,
            Pools: [],
            Metrics: null);

        var sentence = ClusterAssessment.AzureReports(ClusterFixture.Read(service), generated, TimeZoneInfo.Utc);

        Assert.NotNull(sentence);
        var expectedTail = $", {ClusterText.AsOf(generated, generated, TimeZoneInfo.Utc)}";
        Assert.Contains(expectedTail, sentence, StringComparison.Ordinal);
    }

    /// <summary>
    /// <see cref="WorkItemsText.PlaceTitle"/> with <c>DeployedAt</c> set equals <c>"Deployed to &lt;name&gt; as
    /// &lt;v&gt;, &lt;ago&gt;"</c>: the when tail reads <see cref="Dashboard.Health.CardParts.PartSeparator" />.
    /// </summary>
    [Fact]
    public void ThePlaceTitleWhenTailReadsThePartSeparator()
    {
        var deployedAt = Now.AddHours(-2);
        var place = new WorkPlace("prod", "2.4.82", deployedAt);

        Assert.Equal($"Deployed to prod as 2.4.82, {TimeText.Ago(deployedAt, Now)}", WorkItemsText.PlaceTitle(place, Now));
    }

    /// <summary>
    /// None of the three refactored files keeps a hand-typed <c>$", {</c> opening of an interpolated optional tail:
    /// each reads <see cref="Dashboard.Health.CardParts.PartSeparator" /> instead.
    /// </summary>
    [Theory]
    [InlineData("Runtime", "RuntimeEdgeMarks.cs", "LatencyLead = CardParts.PartSeparator")]
    [InlineData("Cluster", "ClusterAssessment.cs", "AsOfLead = CardParts.PartSeparator")]
    [InlineData("Work", "WorkItemsText.cs", "WhenLead = CardParts.PartSeparator")]
    public void TheOptionalTailFilesReadThePartSeparatorAndKeepNoLiteral(string folder, string file, string expected)
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(Path.Combine(folder, file)));

        Assert.DoesNotContain("$\", {", source, StringComparison.Ordinal);
        Assert.Contains(expected, source, StringComparison.Ordinal);
    }
}
