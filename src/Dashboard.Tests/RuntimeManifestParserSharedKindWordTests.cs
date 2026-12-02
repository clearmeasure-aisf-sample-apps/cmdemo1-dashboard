namespace Dashboard.Tests;

/// <summary>
/// The manifest <c>kind</c> words a node and an edge share (#3134): <c>sql</c> and <c>dependency</c> are named once
/// in <see cref="RuntimeManifestParser" />, so in any letter case they read as the same kind for a node and for an edge.
/// </summary>
public class RuntimeManifestParserSharedKindWordTests
{
    [Theory]
    [InlineData("sql", RuntimeNodeKind.Sql, RuntimeEdgeKind.Sql)]
    [InlineData("SQL", RuntimeNodeKind.Sql, RuntimeEdgeKind.Sql)]
    [InlineData("Sql", RuntimeNodeKind.Sql, RuntimeEdgeKind.Sql)]
    [InlineData("dependency", RuntimeNodeKind.Dependency, RuntimeEdgeKind.Dependency)]
    [InlineData("DEPENDENCY", RuntimeNodeKind.Dependency, RuntimeEdgeKind.Dependency)]
    [InlineData("Dependency", RuntimeNodeKind.Dependency, RuntimeEdgeKind.Dependency)]
    public void ASharedKindWordReadsTheSameForANodeAndAnEdge(string kind, RuntimeNodeKind node, RuntimeEdgeKind edge)
    {
        var json = $$"""
            {
              "environment": "tdd",
              "nodes": [ { "alias": "a", "kind": "{{kind}}" }, { "alias": "b" } ],
              "edges": [ { "id": "a-to-b", "from": "a", "to": "b", "kind": "{{kind}}" } ]
            }
            """;

        var result = RuntimeManifestParser.ParseManifest(json);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.Equal(node, result.Value!.Nodes.Single(n => n.Alias == "a").Kind);
        Assert.Equal(edge, Assert.Single(result.Value.Edges).Kind);
    }
}
