namespace Dashboard.Tests;

/// <summary>
/// The element words <see cref="RuntimeManifestParser" /> reads through its named consts (#2761): an edge without its
/// <c>from</c> is refused with exactly the sentence the parser says, and the words <c>roles</c>, <c>priority</c>,
/// <c>regionAlias</c>, <c>deployable</c>, the <c>unplaced</c> entry's <c>type</c>, <c>group</c>, <c>words</c> and its
/// <c>links.portal</c> / <c>links.site</c>, and a node's <c>healthPath</c>, <c>architecture</c> and <c>ids</c> read
/// from exactly those words - the <c>roles</c> read keeps what the file writes, an empty word among them included.
/// </summary>
public class RuntimeManifestParserElementWordNamingTests
{
    /// <summary>An edge without its <c>from</c> is refused with exactly the edge refusal, and nowhere else.</summary>
    [Fact]
    public void AnEdgeWithoutFromIsRefusedWithTheExactEdgeSentence()
    {
        const string json = """{ "environment": "tdd", "edges": [ { "id": "a-to-b", "to": "b" } ] }""";

        var result = RuntimeManifestParser.ParseManifest(json);

        Assert.False(result.IsValid);
        Assert.Equal(["edges[0]: id, from and to are required."], result.Errors);
    }

    /// <summary>A region's <c>roles</c> stand on the list the file writes under that word, empty word included - the
    /// read keeps what it reads, so it is not a <see cref="Health.JsonRead.Names" /> read.</summary>
    [Fact]
    public void ARegionKeepsItsRolesExactlyAsTheFileWritesThem()
    {
        const string json = """{ "environment": "tdd", "regions": [ { "alias": "r", "roles": [ "primary", "" ] } ] }""";

        var result = RuntimeManifestParser.ParseManifest(json);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.Equal(["primary", ""], Assert.Single(result.Value!.Regions).Roles);
    }

    /// <summary>An edge's <c>priority</c> stands on the number the file writes under that word.</summary>
    [Fact]
    public void AnEdgeKeepsItsPriorityFromThatWord()
    {
        const string json = """{ "environment": "tdd", "edges": [ { "id": "a-to-b", "from": "a", "to": "b", "priority": 1 } ] }""";

        var result = RuntimeManifestParser.ParseManifest(json);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.Equal(1, Assert.Single(result.Value!.Edges).Priority);
    }

    /// <summary>A node's <c>deployable</c> and <c>regionAlias</c> stand on their fields, from exactly those words.</summary>
    [Fact]
    public void ANodeKeepsItsDeployableAndRegionAliasFromTheirWords()
    {
        const string json = """{ "environment": "tdd", "nodes": [ { "alias": "a", "deployable": "demo-ui", "regionAlias": "westus" } ] }""";

        var result = RuntimeManifestParser.ParseManifest(json);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        var node = Assert.Single(result.Value!.Nodes);
        Assert.Equal("demo-ui", node.Deployable);
        Assert.Equal("westus", node.RegionAlias);
    }

    /// <summary>An <c>unplaced</c> entry keeps its <c>type</c>, <c>group</c> and <c>words</c> and its <c>links.portal</c> /
    /// <c>links.site</c> from exactly those words.</summary>
    [Fact]
    public void AnUnplacedEntryKeepsItsTypeGroupWordsPortalAndSiteFromTheirWords()
    {
        const string json = """
            {
              "environment": "tdd",
              "unplaced": [ { "name": "n", "type": "vm", "group": "rg1", "words": "no environment tag",
                            "links": { "portal": "https://portal.example.com/", "site": "https://site.example.com/" } } ]
            }
            """;

        var result = RuntimeManifestParser.ParseManifest(json);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        var unplaced = Assert.Single(result.Value!.Unplaced!);
        Assert.Equal("vm", unplaced.Type);
        Assert.Equal("rg1", unplaced.Group);
        Assert.Equal("no environment tag", unplaced.Words);
        Assert.Equal(new Uri("https://portal.example.com/"), unplaced.Portal);
        Assert.Equal(new Uri("https://site.example.com/"), unplaced.Site);
    }

    /// <summary>A web app node's <c>healthPath</c>, <c>architecture</c> and <c>ids</c> round-trip from exactly those words.</summary>
    [Fact]
    public void AWebAppNodeKeepsItsHealthPathArchitectureAndIdsFromTheirWords()
    {
        const string json = """
            {
              "environment": "tdd",
              "nodes": [ { "alias": "a", "kind": "webapp", "healthPath": "/healthcheck",
                          "architecture": "https://repo.example.com/", "ids": [ "id1", "id2" ] } ]
            }
            """;

        var result = RuntimeManifestParser.ParseManifest(json);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        var node = Assert.Single(result.Value!.Nodes);
        Assert.Equal("/healthcheck", node.HealthPath);
        Assert.Equal(new Uri("https://repo.example.com/"), node.Architecture);
        Assert.Equal(["id1", "id2"], node.Ids);
    }
}
