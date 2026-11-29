namespace Dashboard.Tests;

/// <summary>
/// #2558 (slice 5 of #2526): the container app's tile and the unmonitored node kinds' tiles live in
/// <c>Runtime/RuntimeNodeTiles.cs</c>, and <c>RuntimePayloadBuilder</c> keeps the dispatch and asks
/// <c>RuntimeNodeTiles</c> for each of those kinds. The source-scan guards below pin that the builder holds no
/// definition of the moved members (it still spells them as <c>RuntimeNodeTiles.&lt;tile&gt;(&lt;...&gt;)</c> at the
/// dispatch), and that the node tiles reach the builder only through its shared tile words and helpers.
/// </summary>
public class RuntimeNodeTilesFileTests
{
    private static string Builder => File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimePayloadBuilder.cs")));

    private static string NodeTiles => File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimeNodeTiles.cs")));

    /// <summary>The definitions of the moved tiles, as the builder spelled them; each now lives on <c>RuntimeNodeTiles</c>.</summary>
    public static TheoryData<string> MovedDefinitions =>
    [
        "static RuntimeTile ContainerAppTile(",
        "static RuntimeTile UncheckedStaticSiteTile(",
        "static RuntimeTile UnprobedNodeTile(",
        "static RuntimeTile NotInTopologyTile(",
        "static RuntimeTile OtherNodeTile(",
    ];

    [Theory]
    [MemberData(nameof(MovedDefinitions))]
    public void TheMovedTileIsDefinedInTheNodeTilesAndNotInTheBuilder(string definition)
    {
        var builder = Builder;
        var nodeTiles = NodeTiles;

        Assert.True(builder.Length > 10_000, "only a few characters read from the builder: the guard is checking nothing");
        Assert.DoesNotContain(definition, builder, StringComparison.Ordinal);
        Assert.Contains(definition, nodeTiles, StringComparison.Ordinal);
    }

    /// <summary>The <c>NotChecked</c> label word moved with its only call site: one declaration, in the node tiles.</summary>
    [Fact]
    public void TheNotCheckedWordMovedOutOfTheBuilder()
    {
        Assert.DoesNotContain("NotChecked", Builder, StringComparison.Ordinal);
        Assert.Contains("private const string NotChecked = \"Not checked\";", NodeTiles, StringComparison.Ordinal);
    }

    /// <summary>The builder's dispatch asks the node tiles for each of the five kinds: once each, the unprobed node twice.</summary>
    [Fact]
    public void TheBuilderAsksTheNodeTilesForEachOfTheMovedKinds()
    {
        var builder = Builder;

        Assert.Contains("internal static class RuntimeNodeTiles", NodeTiles, StringComparison.Ordinal);
        Assert.Equal(1, MarkupGuards.CountOccurrences(builder, "RuntimeNodeTiles.ContainerAppTile("));
        Assert.Equal(1, MarkupGuards.CountOccurrences(builder, "RuntimeNodeTiles.UncheckedStaticSiteTile("));
        Assert.Equal(2, MarkupGuards.CountOccurrences(builder, "RuntimeNodeTiles.UnprobedNodeTile("));
        Assert.Equal(1, MarkupGuards.CountOccurrences(builder, "RuntimeNodeTiles.NotInTopologyTile("));
        Assert.Equal(1, MarkupGuards.CountOccurrences(builder, "RuntimeNodeTiles.OtherNodeTile("));
    }

    /// <summary>The node tiles read the builder's shared context, the container app target and the neutral helpers,
    /// never one of its private tile builders.</summary>
    [Fact]
    public void TheNodeTilesReachOnlyTheBuildersSharedMembers()
    {
        var reaches = System.Text.RegularExpressions.Regex.Matches(NodeTiles, @"RuntimePayloadBuilder\.(\w+)")
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);

        Assert.Equal(
            ["ContainerTarget", "HealthOrNeutral", "NeutralTile", "NoAddress", "NotProbedTile", "RuntimeTileContext", "UnprobedUnder"],
            reaches);
    }
}
