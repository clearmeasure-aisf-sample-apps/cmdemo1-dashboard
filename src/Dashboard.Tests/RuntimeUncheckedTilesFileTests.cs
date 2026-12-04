namespace Dashboard.Tests;

/// <summary>
/// #2569 (after #2526): the tiles of a node no check of the monitor speaks for (the static site that is not this page,
/// a web app or Front Door endpoint not in the topology, a node of an unknown kind, a resource) live in
/// <c>Runtime/RuntimeUncheckedTiles.cs</c>, and <c>RuntimePayloadBuilder</c> asks <c>RuntimeUncheckedTiles.Tile</c>
/// once, from its dispatcher. The source-scan guards below pin that the builder holds none of the moved members, and
/// that the unchecked tiles reach the builder only through its shared tile words and helpers.
/// </summary>
public class RuntimeUncheckedTilesFileTests
{
    private static string Builder => RuntimeTileSources.Text(RuntimeTileSources.Builder);

    private static string UncheckedTiles => RuntimeTileSources.Text("RuntimeUncheckedTiles.cs");

    /// <summary>The moved members, as the builder spelled them.</summary>
    public static TheoryData<string> MovedMembers =>
    [
        "UncheckedStaticSiteTile(",
        "NotInTopologyTile(",
        "OtherNodeTile(",
        "UnprobedNodeTile(",
        "not in topology.json",
        "its address is not in this deployment",
    ];

    [Theory]
    [MemberData(nameof(MovedMembers))]
    public void TheMovedMemberLivesInTheUncheckedTilesAndNotInTheBuilder(string member)
    {
        var builder = Builder;

        Assert.True(builder.Length > 10_000, "only a few characters read from the builder: the guard is checking nothing");
        Assert.DoesNotContain(member, builder, StringComparison.Ordinal);
        Assert.Contains(member, UncheckedTiles, StringComparison.Ordinal);
    }

    [Fact]
    public void TheBuilderAsksTheUncheckedTilesExactlyOnce()
    {
        var builder = Builder;

        Assert.Contains("internal static class RuntimeUncheckedTiles", UncheckedTiles, StringComparison.Ordinal);
        Assert.Contains("static RuntimeTile Tile(", UncheckedTiles, StringComparison.Ordinal);
        Assert.Equal(1, MarkupGuards.CountOccurrences(builder, "RuntimeUncheckedTiles.Tile("));
    }

    [Fact]
    public void TheUncheckedTilesReachOnlyTheBuildersSharedMembers()
    {
        var reaches = System.Text.RegularExpressions.Regex.Matches(UncheckedTiles, @"RuntimePayloadBuilder\.(\w+)")
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);

        Assert.Equal(
            ["NotChecked", "RuntimeTileContext"],
            reaches);

        var shared = System.Text.RegularExpressions.Regex.Matches(UncheckedTiles, @"RuntimeTileShared\.(\w+)")
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);

        Assert.Equal(["NameAndHost", "NeutralTile", "NotProbedTile", "UnprobedUnder"], shared);
    }
}
