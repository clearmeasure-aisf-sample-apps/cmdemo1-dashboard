namespace Dashboard.Tests;

/// <summary>
/// #3099: a runtime node tile's tooltip title, "&lt;name&gt;: &lt;why&gt;", has one owner,
/// <c>RuntimeTileShared.NodeTitle</c>; the dependency and unchecked tiles read it and their titles stay word for word.
/// </summary>
public class RuntimeNodeTitleTests
{
    private static RuntimePayloadBuilder.RuntimeTileContext Context() =>
        new(TimeZoneInfo.Utc, new RuntimePayloadBuilder.HealthSource(null, null, TimeZoneInfo.Utc), null, null, null, null);

    [Fact]
    public void NodeTitleLeadsWithTheNodesNameThenWhy()
    {
        var node = new RuntimeNode("db", RuntimeNodeKind.Other, "Orders DB");

        Assert.Equal("Orders DB: waiting for the health checks", RuntimeTileShared.NodeTitle(node, "waiting for the health checks"));
    }

    [Fact]
    public void TheWaitingTitleReadsAsBefore()
    {
        var node = new RuntimeNode("db", RuntimeNodeKind.Other, "Orders DB");

        var tile = RuntimeTileShared.WaitingTile(node, RuntimeTileShared.WebApps);

        Assert.Equal("Orders DB: waiting for the health checks of the web apps that use it.", tile.Title);
    }

    [Fact]
    public void TheDependencyWithNoCheckedClientReadsAsBefore()
    {
        var node = new RuntimeNode("bus", RuntimeNodeKind.Other, "Service Bus");

        var tile = RuntimeDependencyTiles.Tile(Context(), node, []);

        Assert.Equal("Service Bus: this page checks no web app that uses it.", tile.Title);
        Assert.Equal("Not probed", tile.Label);
    }

    [Fact]
    public void TheWebAppNotInTheTopologyReadsAsBefore()
    {
        var node = new RuntimeNode("ui", RuntimeNodeKind.WebApp, "Orders UI", new Uri("https://orders.example.com/"));

        var tile = RuntimeUncheckedTiles.Tile(Context(), node);

        Assert.Equal(
            "Orders UI: the topology this page loaded has no such address, so it is not checked. Reload the topology, or deploy the dashboard again.",
            tile.Title);
        Assert.Equal(RuntimePayloadBuilder.NotChecked, tile.Label);
    }
}
