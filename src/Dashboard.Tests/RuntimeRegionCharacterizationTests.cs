namespace Dashboard.Tests;

/// <summary>
/// The band a region draws, reached only through <see cref="RuntimePayloadBuilder.Build"/>: every row is the same
/// diagram, read with the roles the row gives the region under test, its database reachable or not, and its web apps
/// answering as the row says. Each row asserts the whole <see cref="RuntimeRegionMark"/> Build writes for the region.
/// The arms: a region whose every web app the topology does not have (<c>not checked</c>); apps that carry the
/// traffic; apps all healthy while the primary elsewhere serves; an app nobody has asked yet; none healthy. A region
/// with no web app says its roles instead: the <c>data</c> role is dropped, <c>static</c> is read as <c>static
/// sites</c>, a role the page does not name passes through as written, and <c>database: reachable</c> is joined with
/// the rest by <c>"; "</c> or absent - and the region with no role and no web app says nothing at all.
/// </summary>
public class RuntimeRegionCharacterizationTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);

    /// <summary>The region every row reads.</summary>
    private const string Region = "region_east";

    /// <summary>The name the page draws for it, which the link of its name leads to.</summary>
    private const string RegionName = "eastus2";

    /// <summary>The other region of the fixture: where the primary stands, and the only web app whose Sql arrow reaches the region's database.</summary>
    private const string Home = "region_west";

    /// <summary>The address the region's name leads to: the resources of its resource group.</summary>
    private static readonly Uri Resources = new("https://portal.azure.com/#rg/eastus2/resources");

    /// <summary>A web app of the region the row gives no answer for: the page has asked it and nothing came.</summary>
    private const string NotAsked = "none";

    /// <summary>A web app of the region that answered with nothing at all.</summary>
    private const string NoReply = "0";

    /// <summary>A web app the diagram draws at an address the topology does not have.</summary>
    private const string Absent = "absent";

    /// <summary>The region's two web apps, in the order the rows answer for them.</summary>
    private static readonly (string Alias, string Name, string Url)[] RegionApps =
    [
        ("app_ui_east", "ui-east", "https://ui-east.uat.example.net"),
        ("app_ui_south", "ui-south", "https://ui-south.uat.example.net"),
    ];

    private const string WestUrl = "https://ui-west.uat.example.net";

    /// <summary>The topology the fixture's diagram is drawn from: one deployable, a primary in westus3 and two standbys in eastus2, no Front Door.</summary>
    private static readonly Topology Topology = TopologyParser.Parse("""
        { "environments": [ { "name": "uat", "deployables": [ {
            "name": "ui", "frontDoor": null, "nodes": [
                { "name": "ui-west", "role": "primary", "url": "https://ui-west.uat.example.net", "region": "westus3" },
                { "name": "ui-east", "role": "standby", "url": "https://ui-east.uat.example.net", "region": "eastus2" },
                { "name": "ui-south", "role": "standby", "url": "https://ui-south.uat.example.net", "region": "eastus2" } ] } ] } ] }
        """).Topology!;

    /// <summary>The one manifest of the fixture: the primary in <see cref="Home"/>, the database in <see cref="Region"/> with the primary's Sql arrow into it, and the region's web apps standing in as the row's answers name them - at their own address when the row says <see cref="Absent"/>, and not in the diagram at all when the row gives no answers, which is how a row reaches the arm of a region that holds no web app.</summary>
    private static RuntimeManifest Fixture(string roles, string answers)
    {
        var nodes = new List<RuntimeNode>
        {
            new("app_ui_west", RuntimeNodeKind.WebApp, "ui-west", new Uri(WestUrl), "ui", "primary", "westus3", Home),
        };
        nodes.AddRange(Each(answers).Select((answer, index) => App(answer, index)));
        nodes.Add(new RuntimeNode("sqldb", RuntimeNodeKind.Sql, "sql-cmdemo1-uat", null, null, null, "eastus2", Region));

        return new RuntimeManifest(
            "uat",
            nodes,
            [new RuntimeRegion(Home, "westus3", ["primary"]), new RuntimeRegion(Region, RegionName, Roles(roles), RegionLinks())],
            [new RuntimeEdge("app_ui_west-to-sqldb", "app_ui_west", "sqldb", RuntimeEdgeKind.Sql)]);
    }

    /// <summary>The web app of the region's band that a row answered with <paramref name="answer"/>.</summary>
    private static RuntimeNode App(string answer, int index)
    {
        var (alias, name, url) = RegionApps[index];
        return new RuntimeNode(
            alias,
            RuntimeNodeKind.WebApp,
            name,
            new Uri(answer == Absent ? url.Replace(".uat.", ".nowhere.", StringComparison.Ordinal) : url),
            "ui",
            "standby",
            "eastus2",
            Region);
    }

    /// <summary>The region's roles as the row wrote them; a row that writes none gives the region no role.</summary>
    private static string[] Roles(string roles) => roles.Length == 0 ? [] : roles.Split(',');

    /// <summary>The answers of the region's web apps, one per app, in the order of <see cref="RegionApps"/>.</summary>
    private static string[] Each(string answers) => answers.Length == 0 ? [] : answers.Split(',');

    /// <summary>The one link the region's name carries: the resources of its region.</summary>
    private static LinkSet RegionLinks() => new([new KeyValuePair<string, Uri>(RuntimeBoxLink.Resources, Resources)]);

    /// <summary>The environment with the answers of the row: the primary's, which is what makes the database reachable, and the region's own web apps.</summary>
    private static EnvironmentStatus Uat(bool database, string answers)
    {
        var uat = new EnvironmentStatus(Topology.Environments.Single(environment => environment.Name == "uat"));
        var ui = uat.Deployables[0];
        ui.Nodes[0].Record(database ? Answer(200) : Answer(503));
        foreach (var (answer, node) in Each(answers).Select((answer, index) => (answer, ui.Nodes[index + 1])))
        {
            if (answer is not (NotAsked or Absent))
            {
                node.Record(answer == NoReply ? NoAnswer : Answer(int.Parse(answer, System.Globalization.CultureInfo.InvariantCulture)));
            }
        }

        return uat;
    }

    private static ProbeResult Answer(int status) => new(HealthClassifier.FromStatusCode(status), status, 40, Now, "2.4.21");

    private static readonly ProbeResult NoAnswer = new(HealthState.Unreachable, null, null, Now, null, "No answer within 10 s.");

    /// <summary>One row per band of the builder, all of them the same diagram.</summary>
    [Theory]
    [InlineData("standby", true, "absent,absent", "neutral", "not checked")]
    [InlineData("standby", false, "200,200", "serving", "serving traffic")]
    [InlineData("standby", true, "200,200", "standby", "standby: ready")]
    [InlineData("standby", true, "none,none", "checking", "checking")]
    [InlineData("standby", true, "503,0", "down", "not serving")]
    [InlineData("data", true, "", "neutral", "database: reachable")]
    [InlineData("data", false, "", "neutral", "database: not probed")]
    [InlineData("data,static", true, "", "neutral", "database: reachable; static sites: not probed")]
    [InlineData("static", false, "", "neutral", "static sites: not probed")]
    [InlineData("edge", false, "", "neutral", "edge: not probed")]
    [InlineData("", false, "", "neutral", "")]
    public void TheBandOfARegionSaysWhatItsWebAppsSayAndWhatItsDatabaseSays(
        string roles,
        bool database,
        string answers,
        string expectedState,
        string expectedLabel)
    {
        var payload = RuntimePayloadBuilder.Build(Fixture(roles, answers), Uat(database, answers), null, TimeZoneInfo.Utc);

        Assert.Equal(
            new RuntimeRegionMark(Region, expectedState, expectedLabel, new RuntimeLink(Resources.AbsoluteUri, LinkText.Portal($"The resources in {RegionName}, a query in Azure Resource Graph Explorer"))),
            payload.Regions.Single(region => region.Alias == Region));
    }
}
