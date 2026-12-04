namespace Dashboard.Tests;

/// <summary>
/// #3229: a runtime tile's <c>name (host)</c> subject has one owner, <see cref="RuntimeTileShared.NameAndHost"/>, that
/// the other-kind node tile, the dashboard static-site tile (<c>RuntimeUncheckedTiles</c>) and the tile of the site that
/// serves this page (<c>RuntimePayloadBuilder</c>) read instead of typing the brackets out. The titles stay the same to
/// the character.
/// </summary>
public class RuntimeTileNameAndHostOwnerTests
{
    private static readonly Uri Page = new("http://localhost:5210/");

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
    public void TheDashboardStaticSiteTileKeepsItsTitleWithAndWithoutAHost()
    {
        var hosted = TileOf(new RuntimeNode("n", RuntimeNodeKind.StaticSite, "swa-uat-dashboard", new Uri("https://dashboard.uat.example.net")));
        var bare = TileOf(new RuntimeNode("n", RuntimeNodeKind.StaticSite, "swa-uat-dashboard"));

        Assert.Equal("swa-uat-dashboard: the dashboard of this environment (dashboard.uat.example.net). This page does not check it.", hosted.Title);
        Assert.Equal("swa-uat-dashboard: the dashboard of this environment. This page does not check it.", bare.Title);
    }

    [Fact]
    public void TheThisPageStaticSiteTileKeepsItsTitle()
    {
        var tile = TileOf(new RuntimeNode("n", RuntimeNodeKind.StaticSite, "swa-tdd-dashboard", Page));

        Assert.Equal("This page", tile.Label);
        Assert.Equal("swa-tdd-dashboard (localhost) serves the page you are looking at.", tile.Title);
    }

    [Theory]
    [InlineData("RuntimeUncheckedTiles.cs", 2)]
    [InlineData(RuntimeTileSources.Builder, 1)]
    public void TheTileFileReadsTheOwnerAndTypesNoBracketedHost(string file, int reads)
    {
        var text = RuntimeTileSources.Text(file);

        Assert.Equal(reads, MarkupGuards.CountOccurrences(text, "RuntimeTileShared.NameAndHost("));
        Assert.DoesNotContain("Host})", text, StringComparison.Ordinal);
    }

    private static RuntimeTile TileOf(RuntimeNode node)
    {
        var manifest = new RuntimeManifest("uat", [node], [], []);
        return RuntimePayloadBuilder.Build(manifest, new RuntimePayloadBuilder.RuntimeUpdate(null, Page, TimeZoneInfo.Utc)).Nodes.Single(n => n.Alias == node.Alias);
    }
}
