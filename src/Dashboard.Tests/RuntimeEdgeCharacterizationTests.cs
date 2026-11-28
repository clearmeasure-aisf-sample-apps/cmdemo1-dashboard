namespace Dashboard.Tests;

/// <summary>
/// The edge marks <see cref="RuntimePayloadBuilder.Build"/> gives the branches the other edge tests leave open,
/// each asserted as the whole mark - the id, the state, the number and its unit, the short text, the tooltip, the
/// link and the trend. The manifest is read with <see cref="RuntimeManifestParser"/> and the topologies these tests
/// draw name no links, so a link the builder would not give stays absent.
/// </summary>
public class RuntimeEdgeCharacterizationTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);
    private static readonly Uri Page = new("http://localhost:5210/");

    private const string Browser = """"{ "alias": "browser", "kind": "person", "name": "Browser" }"""";
    private const string FrontDoor = """"{ "alias": "fd_ui", "kind": "frontdoor", "name": "fd-uat", "deployable": "ui", "url": "https://fd-uat.example.net" }"""";
    private const string Primary = """"{ "alias": "app_ui_primary", "kind": "webapp", "name": "uat-ui", "deployable": "ui", "role": "primary", "url": "https://ui.uat.example.net" }"""";
    private const string Standby = """"{ "alias": "app_ui_standby", "kind": "webapp", "name": "uat-ui-east", "deployable": "ui", "role": "standby", "url": "https://ui-east.uat.example.net" }"""";
    private const string Database = """"{ "alias": "sqldb", "kind": "sql", "name": "sql-uat" }"""";
    private const string Container = """"{ "alias": "ca_ui", "kind": "containerapp", "name": "ca-ui", "url": "https://ca-ui.example.io" }"""";
    private const string Site = """"{ "alias": "swa_dashboard", "kind": "staticsite", "name": "uat/dashboard", "deployable": "dashboard", "url": "https://dashboard.uat.example.net" }"""";

    private const string PublicEdge = """"{ "id": "browser-to-fd_ui", "from": "browser", "to": "fd_ui", "kind": "public" }"""";
    private const string OriginPrimary = """"{ "id": "fd_ui-to-app_ui_primary", "from": "fd_ui", "to": "app_ui_primary", "kind": "origin", "priority": 1 }"""";
    private const string OriginStandby = """"{ "id": "fd_ui-to-app_ui_standby", "from": "fd_ui", "to": "app_ui_standby", "kind": "origin", "priority": 2 }"""";

    private const string SingleApp = """"{ "name": "ui", "nodes": [ { "name": "uat-ui", "role": "primary", "url": "https://ui.uat.example.net" } ] }"""";
    private const string WithFrontDoor = """
        { "name": "ui", "frontDoor": "https://fd-uat.example.net",
          "nodes": [ { "name": "uat-ui", "role": "primary", "url": "https://ui.uat.example.net" },
                     { "name": "uat-ui-east", "role": "standby", "url": "https://ui-east.uat.example.net" } ] }
        """;
    private const string DashboardSite = """"{ "name": "dashboard", "nodes": [ { "name": "uat/dashboard", "role": "primary", "url": "https://dashboard.uat.example.net" } ] }"""";

    private static RuntimeManifest Manifest(string nodes, string edges) =>
        RuntimeManifestParser.ParseManifest($$"""
            { "environment": "uat", "nodes": [ {{nodes}} ], "edges": [ {{edges}} ] }
            """).Value!;

    private static EnvironmentStatus System(string deployable) =>
        new(TopologyParser.Parse($$"""
            { "environments": [ { "name": "uat", "deployables": [ {{deployable}} ] } ] }
            """).Topology!.Environments[0]);

    private static ProbeResult Answer() => new(HealthState.Healthy, 200, 40, Now, "2.4.21");

    private static RuntimeEdgeMark Edge(RuntimePayload payload, string id) => payload.Edges.Single(edge => edge.Id == id);

    /// <summary>The tooltip of the database arrow ends in the sentence the counted-queries tests stop before.</summary>
    [Fact]
    public void TheDatabaseArrowOfAnOlderAppEndsItsTooltipInTheHealthChecks()
    {
        var system = System(SingleApp);
        var node = system.Deployables[0].Nodes[0];
        node.Record(Answer());
        node.RecordTelemetry(new TelemetrySnapshot(12, 10, 2, 0, 85, 0, 0, 30, 12, 1, Now));

        Assert.Equal(
            new RuntimeEdgeMark("app_ui_primary-to-sqldb", "active", "30", "calls/min", "app queries",
                "app_ui_primary to the database. Carries the traffic. Last minute, counted by the web app: 30 SQL commands, p95 12 ms; its health checks query the database too."),
            Edge(RuntimePayloadBuilder.Build(Manifest($"{Primary}, {Database}", """"{ "id": "app_ui_primary-to-sqldb", "from": "app_ui_primary", "to": "sqldb", "kind": "sql" }""""), system, Page, TimeZoneInfo.Utc), "app_ui_primary-to-sqldb"));
    }

    /// <summary>One state of the page's probe per line of the container app's arrow to the database.</summary>
    [Theory]
    [InlineData(ContainerAppState.Healthy, "active", "Carries the traffic.")]
    [InlineData(ContainerAppState.Unhealthy, "idle", "Idle: no traffic expected.")]
    [InlineData(ContainerAppState.NotResponding, "idle", "Idle: no traffic expected.")]
    [InlineData(ContainerAppState.Probing, "checking", "Being checked.")]
    [InlineData(ContainerAppState.Waking, "checking", "Being checked.")]
    [InlineData(ContainerAppState.Responding, "neutral", "Not checked.")]
    public void TheContainerAppsArrowToTheDatabaseTakesTheStateOfThePagesProbe(ContainerAppState state, string word, string sentence)
    {
        var manifest = Manifest($"{Container}, {Database}", """"{ "id": "ca_ui-to-sqldb", "from": "ca_ui", "to": "sqldb", "kind": "sql" }"""");
        var payload = RuntimePayloadBuilder.Build(manifest, null, Page, TimeZoneInfo.Utc,
            containerApps: _ => new ContainerAppStatus(state, new ContainerAppAnswer("/_healthcheck", true, 200, false, 40, Now)));

        Assert.Equal(
            new RuntimeEdgeMark("ca_ui-to-sqldb", word, RuntimePayloadBuilder.NoNumber, "calls/min", null,
                $"ca_ui to the database. {sentence} Queries per minute: this page does not count a container app's SQL commands."),
            Edge(payload, "ca_ui-to-sqldb"));
    }

    /// <summary>A Front Door whose origins all report no telemetry: a dash, not that the web app does.</summary>
    [Fact]
    public void AFrontDoorWhoseOriginsReportNoTelemetryCountsNoCalls()
    {
        var system = System(WithFrontDoor);
        var ui = system.Deployables[0];
        ui.FrontDoor!.Record(Answer());
        ui.Nodes[0].Record(Answer());
        ui.Nodes[1].Record(Answer());
        var manifest = Manifest($"{Browser}, {FrontDoor}, {Primary}, {Standby}", $"{PublicEdge}, {OriginPrimary}, {OriginStandby}");

        Assert.Equal(
            new RuntimeEdgeMark("browser-to-fd_ui", "active", RuntimePayloadBuilder.NoNumber, "calls/min", null,
                "The browser to fd_ui: Carries the traffic. Calls per minute: no origin reports them."),
            Edge(RuntimePayloadBuilder.Build(manifest, system, Page, TimeZoneInfo.Utc), "browser-to-fd_ui"));
    }

    /// <summary>The same arrow before the first check: being checked, and with no probe no telemetry to sum.</summary>
    [Fact]
    public void AFrontDoorNotCheckedYetIsBeingChecked()
    {
        var manifest = Manifest($"{Browser}, {FrontDoor}, {Primary}, {Standby}", $"{PublicEdge}, {OriginPrimary}, {OriginStandby}");

        Assert.Equal(
            new RuntimeEdgeMark("browser-to-fd_ui", "checking", RuntimePayloadBuilder.NoNumber, "calls/min", null,
                "The browser to fd_ui: Being checked. Calls per minute: no origin reports them."),
            Edge(RuntimePayloadBuilder.Build(manifest, System(WithFrontDoor), Page, TimeZoneInfo.Utc), "browser-to-fd_ui"));
    }

    /// <summary>A public arrow whose end is no node the monitor checks.</summary>
    [Fact]
    public void APublicArrowWithoutANodeAtItsEndTakesTheStateOfTheNodeItHas()
    {
        var system = System(SingleApp);
        system.Deployables[0].Nodes[0].Record(Answer());
        var manifest = Manifest(Primary, """"{ "id": "app_ui_primary-to-gone", "from": "app_ui_primary", "to": "gone", "kind": "public" }"""");

        Assert.Equal(
            new RuntimeEdgeMark("app_ui_primary-to-gone", "active", RuntimePayloadBuilder.NoNumber, "calls/min", null,
                "The browser to gone: Carries the traffic. Calls per minute: the web app reports none."),
            Edge(RuntimePayloadBuilder.Build(manifest, system, Page, TimeZoneInfo.Utc), "app_ui_primary-to-gone"));
    }

    /// <summary>A dashboard the topology lists, before the first check has reached it: being checked.</summary>
    [Fact]
    public void ADashboardTheTopologyListsButNoCheckHasReachedIsBeingChecked()
    {
        var manifest = Manifest($"{Browser}, {Site}", """"{ "id": "browser-to-swa_dashboard", "from": "browser", "to": "swa_dashboard", "kind": "dashboard" }"""");

        Assert.Equal(
            new RuntimeEdgeMark("browser-to-swa_dashboard", "checking", null, null, null, "The browser to uat/dashboard: Being checked."),
            Edge(RuntimePayloadBuilder.Build(manifest, System(DashboardSite), Page, TimeZoneInfo.Utc), "browser-to-swa_dashboard"));
    }

    /// <summary>The arrows the builder has no arm for - a dashboard arrow without its node and a kind the page does not name: neutral, with the two aliases they join and nothing else.</summary>
    [Theory]
    [InlineData(""""{ "id": "browser-to-swa_gone", "from": "browser", "to": "swa_gone", "kind": "dashboard" }"""", "browser-to-swa_gone", "browser to swa_gone")]
    [InlineData(""""{ "id": "browser-to-fd_ui", "from": "browser", "to": "fd_ui", "kind": "cache" }"""", "browser-to-fd_ui", "browser to fd_ui")]
    public void AnArrowTheBuilderHasNoArmForIsDrawnNeutralWithItsTwoEnds(string edge, string id, string title)
    {
        var manifest = Manifest(Browser, edge);

        Assert.Equal(
            new RuntimeEdgeMark(id, "neutral", null, null, null, title),
            Edge(RuntimePayloadBuilder.Build(manifest, null, Page, TimeZoneInfo.Utc), id));
    }
}
