namespace Dashboard.Tests;

/// <summary>
/// #3099: a runtime node tile's tooltip title, <c>&lt;name&gt;: &lt;why&gt;</c>, has one owner,
/// <c>RuntimeTileShared.NodeTitle</c>, that the shared, dependency and unchecked tiles read. These pin the shape and that
/// the titles built through it still read exactly as before.
/// </summary>
public class RuntimeNodeTitleTests
{
    private static readonly Uri Page = new("http://localhost:5210/");
    private static readonly DateTimeOffset Now = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);

    [Fact]
    public void NodeTitleLeadsTheReasonWithTheNodesName()
    {
        var node = new RuntimeNode("dep_db", RuntimeNodeKind.Dependency, "Orders DB", null, "Orders DB");

        Assert.Equal("Orders DB: waiting for the health checks.", RuntimeTileShared.NodeTitle(node, "waiting for the health checks."));
        Assert.Equal("Orders DB: ", RuntimeTileShared.NodeTitle(node, string.Empty));
    }

    [Fact]
    public void TheWaitingTileTitleReadsAsBefore()
    {
        var node = new RuntimeNode("dep_llm", RuntimeNodeKind.Dependency, "LLM gateway", null, "LLM gateway");

        var tile = RuntimeTileShared.WaitingTile(node, RuntimeTileShared.WebApps);

        Assert.Equal("LLM gateway: waiting for the health checks of the web apps that use it.", tile.Title);
    }

    [Fact]
    public void TheNotProbedDependencyTitleReadsAsBefore()
    {
        var tile = TileOf("""{ "alias": "dep_mail", "kind": "dependency", "name": "Mail" }""");

        Assert.Equal(("neutral", "Not probed"), (tile.State, tile.Label));
        Assert.Equal("Mail: this page checks no web app that uses it.", tile.Title);
    }

    [Fact]
    public void TheNotInTopologyTitleReadsAsBefore()
    {
        var tile = TileOf("""{ "alias": "n", "kind": "webapp", "name": "app-uat-ui-westeurope", "url": "https://app-uat-ui-westeurope.azurewebsites.net" }""");

        Assert.Equal(("neutral", "Not checked"), (tile.State, tile.Label));
        Assert.Equal(
            "app-uat-ui-westeurope: the topology this page loaded has no such address, so it is not checked. Reload the topology, or deploy the dashboard again.",
            tile.Title);
    }

    private static RuntimeTile TileOf(string node)
    {
        var parsed = RuntimeManifestParser.ParseManifest($$"""{ "environment": "uat", "nodes": [ {{node}} ], "edges": [] }""");
        Assert.True(parsed.IsValid);
        var payload = RuntimePayloadBuilder.Build(parsed.Value!, new RuntimePayloadBuilder.RuntimeUpdate(null, Page, TimeZoneInfo.Utc, Now: Now));
        return Assert.Single(payload.Nodes);
    }
}
