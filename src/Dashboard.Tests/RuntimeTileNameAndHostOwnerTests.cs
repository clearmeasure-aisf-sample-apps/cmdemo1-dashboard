namespace Dashboard.Tests;

/// <summary>
/// A runtime tile's <c>name (host)</c> subject has one owner, <see cref="RuntimeTileShared.NameAndHost"/> (#3229): the
/// other-kind node tile, the unchecked dashboard-node tile and the this-page static-site tile read it instead of typing the
/// brackets by hand, and their titles stay exactly as before.
/// </summary>
public class RuntimeTileNameAndHostOwnerTests
{
    private static readonly Uri Page = new("http://localhost:5210/");

    // ---------------------------------------------------------------- the owner

    /// <summary>The owner names the node, then its host in brackets.</summary>
    [Fact]
    public void NameAndHostPutsTheHostInBracketsAfterTheName()
    {
        Assert.Equal("web (example.net)", RuntimeTileShared.NameAndHost("web", "example.net"));
    }

    // ---------------------------------------------------------------- behaviour pins

    /// <summary>A node of a kind this page does not know, with an address, keeps its title.</summary>
    [Fact]
    public void TheOtherKindNodeTitleIsUnchanged()
    {
        var tile = TileOf("""{ "alias": "n", "kind": "gateway", "name": "web", "url": "https://example.net" }""");

        Assert.Equal("web (example.net): the dashboard does not check it.", tile.Title);
    }

    /// <summary>The dashboard node that is not this page keeps its title, with and without an address.</summary>
    [Fact]
    public void TheDashboardNodeTitleIsUnchangedWithAndWithoutAHost()
    {
        var hosted = TileOf("""{ "alias": "swa", "kind": "staticsite", "name": "swa-uat", "url": "https://example.net" }""");
        var bare = TileOf("""{ "alias": "swa", "kind": "staticsite", "name": "swa-uat" }""");

        Assert.Equal("swa-uat: the dashboard of this environment (example.net). This page does not check it.", hosted.Title);
        Assert.Equal("swa-uat: the dashboard of this environment. This page does not check it.", bare.Title);
    }

    /// <summary>The static site that serves this page keeps its title.</summary>
    [Fact]
    public void TheThisPageStaticSiteTitleIsUnchanged()
    {
        var tile = TileOf("""{ "alias": "swa", "kind": "staticsite", "name": "swa-tdd", "url": "http://localhost:5210" }""");

        Assert.Equal("This page", tile.Label);
        Assert.Equal("swa-tdd (localhost) serves the page you are looking at.", tile.Title);
    }

    // ---------------------------------------------------------------- source guard

    /// <summary>Each reader names the owner and types no <c>({…Host})</c> by hand.</summary>
    [Theory]
    [InlineData("RuntimeUncheckedTiles.cs")]
    [InlineData(RuntimeTileSources.Builder)]
    public void TheReaderNamesTheOwnerAndTypesNoHostInBrackets(string file)
    {
        var source = RuntimeTileSources.Text(file);

        Assert.Contains("RuntimeTileShared.NameAndHost(", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Host})", source, StringComparison.Ordinal);
    }

    private static RuntimeTile TileOf(string node)
    {
        var parsed = RuntimeManifestParser.ParseManifest($$"""{ "environment": "uat", "nodes": [ {{node}} ], "edges": [] }""");
        Assert.True(parsed.IsValid);
        var payload = RuntimePayloadBuilder.Build(parsed.Value!, new RuntimePayloadBuilder.RuntimeUpdate(null, Page, TimeZoneInfo.Utc));
        return Assert.Single(payload.Nodes);
    }
}
