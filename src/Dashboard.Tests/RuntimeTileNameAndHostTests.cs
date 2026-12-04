namespace Dashboard.Tests;

/// <summary>
/// A runtime tile's <c>name (host)</c> subject has one owner, <see cref="RuntimeTileShared.NameAndHost"/> (#3229):
/// the other-kind node tile, the dashboard-node tile of <c>RuntimeUncheckedTiles</c> and the this-page tile of
/// <see cref="RuntimePayloadBuilder"/> read it, and their titles stay the same to the character.
/// </summary>
public class RuntimeTileNameAndHostTests
{
    private static readonly Uri Page = new("http://localhost:5210/");

    private static RuntimeTile TileOf(RuntimeNode node) =>
        RuntimePayloadBuilder.Build(
                new RuntimeManifest("uat", [new RuntimeNode("browser", RuntimeNodeKind.Person, "Browser"), node], [], []),
                new RuntimePayloadBuilder.RuntimeUpdate(null, Page, TimeZoneInfo.Utc))
            .Nodes.Single(tile => tile.Alias == node.Alias);

    [Fact]
    public void NameAndHostPutsTheHostInBracketsAfterTheName()
    {
        Assert.Equal("web (example.net)", RuntimeTileShared.NameAndHost("web", "example.net"));
    }

    [Fact]
    public void TheOtherKindNodeTileKeepsItsTitle()
    {
        var tile = TileOf(new RuntimeNode("n", RuntimeNodeKind.Other, "ai-gateway", new Uri("https://ai.example.net")));

        Assert.Equal("ai-gateway (ai.example.net): the dashboard does not check it.", tile.Title);
    }

    [Fact]
    public void TheDashboardNodeTileKeepsItsTitleWithAndWithoutAHost()
    {
        var withHost = TileOf(new RuntimeNode("swa", RuntimeNodeKind.StaticSite, "swa-uat-dashboard", new Uri("https://dashboard.uat.example.net")));
        var bare = TileOf(new RuntimeNode("swa", RuntimeNodeKind.StaticSite, "swa-uat-dashboard"));

        Assert.Equal("swa-uat-dashboard: the dashboard of this environment (dashboard.uat.example.net). This page does not check it.", withHost.Title);
        Assert.Equal("swa-uat-dashboard: the dashboard of this environment. This page does not check it.", bare.Title);
    }

    [Fact]
    public void TheThisPageStaticSiteTileKeepsItsTitle()
    {
        var tile = TileOf(new RuntimeNode("swa", RuntimeNodeKind.StaticSite, "swa-uat-dashboard", Page));

        Assert.Equal("swa-uat-dashboard (localhost) serves the page you are looking at.", tile.Title);
    }

    [Theory]
    [InlineData("RuntimeUncheckedTiles.cs")]
    [InlineData(RuntimeTileSources.Builder)]
    public void TheTileSourceReadsTheOwnerAndTypesNoBracketedHost(string file)
    {
        var source = RuntimeTileSources.Text(file);

        Assert.Contains("RuntimeTileShared.NameAndHost(", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Host})", source, StringComparison.Ordinal);
    }
}
