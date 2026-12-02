namespace Dashboard.Tests;

/// <summary>
/// #3099: a runtime node tile's tooltip title, "&lt;name&gt;: &lt;why&gt;", has one owner,
/// <c>RuntimeTileShared.NodeTitle</c>. These tests pin its shape, pin that the dependency and unchecked titles built
/// through it still read exactly as before, and guard that the tile families no longer type the shape inline.
/// </summary>
public class RuntimeNodeTitleTests
{
    private static readonly RuntimePayloadBuilder.RuntimeTileContext Context =
        new(TimeZoneInfo.Utc, new RuntimePayloadBuilder.HealthSource(null, null, TimeZoneInfo.Utc), null, null, null, null);

    [Fact]
    public void NodeTitleLeadsTheReasonWithTheNodesName()
    {
        var node = new RuntimeNode("sqldb", RuntimeNodeKind.Sql, "Orders DB");

        Assert.Equal("Orders DB: waiting for the health checks.", RuntimeTileShared.NodeTitle(node, "waiting for the health checks."));
        Assert.Equal("Orders DB: ", RuntimeTileShared.NodeTitle(node, string.Empty));
    }

    [Fact]
    public void TheDependencyNotProbedTitleReadsAsBefore()
    {
        var mail = new RuntimeNode("dep_mail", RuntimeNodeKind.Dependency, "Mail");

        var tile = RuntimeDependencyTiles.Tile(Context, mail, []);

        Assert.Equal("Mail: this page checks no web app that uses it.", tile.Title);
    }

    [Fact]
    public void TheWaitingTitleReadsAsBefore()
    {
        var mail = new RuntimeNode("dep_mail", RuntimeNodeKind.Dependency, "Mail");

        var tile = RuntimeTileShared.WaitingTile(mail, RuntimeTileShared.WebApps);

        Assert.Equal("Mail: waiting for the health checks of the web apps that use it.", tile.Title);
    }

    [Fact]
    public void TheNotInTopologyTitleReadsAsBefore()
    {
        var app = new RuntimeNode("app_ui", RuntimeNodeKind.WebApp, "app-cmdemo2-uat-ui");

        var tile = RuntimeUncheckedTiles.Tile(Context, app);

        Assert.Equal(
            "app-cmdemo2-uat-ui: the topology this page loaded has no such address, so it is not checked. Reload the topology, or deploy the dashboard again.",
            tile.Title);
    }

    [Theory]
    [InlineData("RuntimeDependencyTiles.cs")]
    [InlineData("RuntimeUncheckedTiles.cs")]
    public void TheTileFamilyLeadsNodeTitlesOnlyThroughNodeTitle(string file)
    {
        var source = RuntimeTileSources.Text(file);

        Assert.True(source.Length > 1_000, "only a few characters read: the guard is checking nothing");
        Assert.DoesNotContain("$\"{node.Name}: ", source, StringComparison.Ordinal);
        Assert.Contains("RuntimeTileShared.NodeTitle(node, ", source, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSharedTilesTypeTheNodeTitleShapeOnlyInItsOwner()
    {
        var source = RuntimeTileSources.Text("RuntimeTileShared.cs");

        Assert.Equal(1, MarkupGuards.CountOccurrences(source, "$\"{node.Name}: "));
        Assert.Contains("internal static string NodeTitle(RuntimeNode node, string why) => $\"{node.Name}: {why}\";", source, StringComparison.Ordinal);
        Assert.Contains("NeutralTile(node, label, line, NodeTitle(node, why))", source, StringComparison.Ordinal);
    }
}
