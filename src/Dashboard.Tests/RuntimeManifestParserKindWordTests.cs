namespace Dashboard.Tests;

/// <summary>
/// The manifest's <c>kind</c> vocabulary <see cref="RuntimeManifestParser" /> reads through its named consts (#3134):
/// every edge kind word maps to its <see cref="RuntimeEdgeKind" /> in any letter case, an unknown or missing word is
/// <see cref="RuntimeEdgeKind.Other" />, and the words shared by nodes and edges (<c>sql</c>, <c>dependency</c>) read the
/// same way in both places.
/// </summary>
public class RuntimeManifestParserKindWordTests
{
    [Theory]
    [InlineData("public", RuntimeEdgeKind.Public)]
    [InlineData("PUBLIC", RuntimeEdgeKind.Public)]
    [InlineData("Public", RuntimeEdgeKind.Public)]
    [InlineData("origin", RuntimeEdgeKind.Origin)]
    [InlineData("ORIGIN", RuntimeEdgeKind.Origin)]
    [InlineData("OrIgIn", RuntimeEdgeKind.Origin)]
    [InlineData("sql", RuntimeEdgeKind.Sql)]
    [InlineData("SQL", RuntimeEdgeKind.Sql)]
    [InlineData("Sql", RuntimeEdgeKind.Sql)]
    [InlineData("dashboard", RuntimeEdgeKind.Dashboard)]
    [InlineData("DASHBOARD", RuntimeEdgeKind.Dashboard)]
    [InlineData("DashBoard", RuntimeEdgeKind.Dashboard)]
    [InlineData("dependency", RuntimeEdgeKind.Dependency)]
    [InlineData("DEPENDENCY", RuntimeEdgeKind.Dependency)]
    [InlineData("Dependency", RuntimeEdgeKind.Dependency)]
    [InlineData("webapp", RuntimeEdgeKind.Other)]
    [InlineData("", RuntimeEdgeKind.Other)]
    public void AnEdgeKindWordMapsToItsKindInAnyCase(string word, RuntimeEdgeKind expected)
    {
        var json = $$"""{ "environment": "tdd", "edges": [ { "id": "a-to-b", "from": "a", "to": "b", "kind": "{{word}}" } ] }""";

        var result = RuntimeManifestParser.ParseManifest(json);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.Equal(expected, Assert.Single(result.Value!.Edges).Kind);
    }

    [Fact]
    public void AnEdgeWithoutAKindIsOther()
    {
        const string json = """{ "environment": "tdd", "edges": [ { "id": "a-to-b", "from": "a", "to": "b" } ] }""";

        var result = RuntimeManifestParser.ParseManifest(json);

        Assert.True(result.IsValid);
        Assert.Equal(RuntimeEdgeKind.Other, Assert.Single(result.Value!.Edges).Kind);
    }

    [Theory]
    [InlineData("sql", RuntimeNodeKind.Sql, RuntimeEdgeKind.Sql)]
    [InlineData("SQL", RuntimeNodeKind.Sql, RuntimeEdgeKind.Sql)]
    [InlineData("dependency", RuntimeNodeKind.Dependency, RuntimeEdgeKind.Dependency)]
    [InlineData("Dependency", RuntimeNodeKind.Dependency, RuntimeEdgeKind.Dependency)]
    public void AWordSharedByNodesAndEdgesReadsTheSameInBoth(string word, RuntimeNodeKind node, RuntimeEdgeKind edge)
    {
        var json = $$"""
            {
              "environment": "tdd",
              "nodes": [ { "alias": "a", "kind": "{{word}}" } ],
              "edges": [ { "id": "a-to-b", "from": "a", "to": "b", "kind": "{{word}}" } ]
            }
            """;

        var result = RuntimeManifestParser.ParseManifest(json);

        Assert.True(result.IsValid);
        Assert.Equal(node, Assert.Single(result.Value!.Nodes).Kind);
        Assert.Equal(edge, Assert.Single(result.Value!.Edges).Kind);
    }
}
