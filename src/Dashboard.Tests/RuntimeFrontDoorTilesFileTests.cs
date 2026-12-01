namespace Dashboard.Tests;

/// <summary>
/// #2557 (slice 4 of #2526): the Front Door tile family lives in <c>Runtime/RuntimeFrontDoorTiles.cs</c>, and
/// <c>RuntimePayloadBuilder</c> asks <c>RuntimeFrontDoorTiles.Tile</c> (and <c>Undeployed</c> for a Front Door node
/// with no address) for each Front Door node. The source-scan guards below pin that the builder holds none of the
/// moved members, that it keeps only a forwarding <c>VersionLink</c>, and that the Front Door tiles reach the builder
/// only through its shared tile words and helpers.
/// </summary>
public class RuntimeFrontDoorTilesFileTests
{
    private static string Builder => File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimePayloadBuilder.cs")));

    private static string FrontDoorTiles => File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimeFrontDoorTiles.cs")));

    /// <summary>The moved members, as the builder spelled them. The entry points were renamed in their new home:
    /// <c>FrontDoorTile</c> is <c>RuntimeFrontDoorTiles.Tile</c> and <c>UndeployedFrontDoorTile</c> is
    /// <c>RuntimeFrontDoorTiles.Undeployed</c>, so the builder holds none of the original names. The shared checked
    /// helpers keep their names, and <c>VersionLink</c> survives only as a forwarder (checked separately).</summary>
    public static TheoryData<string> MovedMembers =>
    [
        "FrontDoorTile(",
        "UndeployedFrontDoorTile(",
        "CheckedTitle(",
        "HistoryWords(",
        "static RuntimeTileLine VersionLine(",
        "static RuntimeTileLine? PinnedLine(",
    ];

    [Theory]
    [MemberData(nameof(MovedMembers))]
    public void TheMovedMemberLivesInTheFrontDoorTilesAndNotInTheBuilder(string member)
    {
        var builder = Builder;

        Assert.True(builder.Length > 10_000, "only a few characters read from the builder: the guard is checking nothing");
        Assert.DoesNotContain(member, builder, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFrontDoorTilesHoldTheMovedLogic()
    {
        // The entry points, renamed: FrontDoorTile is Tile, UndeployedFrontDoorTile is Undeployed.
        Assert.Contains("static RuntimeTile Tile(", FrontDoorTiles, StringComparison.Ordinal);
        Assert.Contains("static RuntimeTile Undeployed(", FrontDoorTiles, StringComparison.Ordinal);
        // The shared checked helpers, keeping their names.
        Assert.Contains("CheckedTitle(", FrontDoorTiles, StringComparison.Ordinal);
        Assert.Contains("HistoryWords(", FrontDoorTiles, StringComparison.Ordinal);
        Assert.Contains("static RuntimeTileLine VersionLine(", FrontDoorTiles, StringComparison.Ordinal);
        Assert.Contains("static RuntimeTileLine? PinnedLine(", FrontDoorTiles, StringComparison.Ordinal);
        // The checked tile itself.
        Assert.Contains("static RuntimeTile Checked(", FrontDoorTiles, StringComparison.Ordinal);
    }

    [Fact]
    public void TheBuilderAsksTheFrontDoorTilesForEachFrontDoorNode()
    {
        var builder = Builder;

        Assert.Contains("internal static class RuntimeFrontDoorTiles", FrontDoorTiles, StringComparison.Ordinal);
        Assert.Equal(1, MarkupGuards.CountOccurrences(builder, "RuntimeFrontDoorTiles.Tile("));
        // #2569: the undeployed endpoint is asked from the fallback of a node without a monitor target, which moved
        // with the unchecked tiles; it is still asked exactly once.
        Assert.Equal(0, MarkupGuards.CountOccurrences(builder, "RuntimeFrontDoorTiles.Undeployed("));
        Assert.Equal(1, MarkupGuards.CountOccurrences(RuntimeTileSources.Text("RuntimeUncheckedTiles.cs"), "RuntimeFrontDoorTiles.Undeployed("));
    }

    [Fact]
    public void TheBuilderKeepsOnlyAForwardingVersionLink()
    {
        var builder = Builder;

        // The builder keeps a public VersionLink for callers, but it no longer implements the link logic: the
        // implementation markers (LinkText.Release / CommitTitle / the null check) live only in the Front Door tiles.
        Assert.Contains("public static RuntimeLink? VersionLink(", builder, StringComparison.Ordinal);
        Assert.Contains("RuntimeFrontDoorTiles.VersionLink(", builder, StringComparison.Ordinal);
        Assert.DoesNotContain("LinkText.Release(", builder, StringComparison.Ordinal);
        Assert.DoesNotContain("LinkText.CommitTitle(", builder, StringComparison.Ordinal);
        Assert.DoesNotContain("LinkText.ReleaseTitle(", builder, StringComparison.Ordinal);
        Assert.Contains("LinkText.Release(", FrontDoorTiles, StringComparison.Ordinal);
        Assert.Contains("LinkText.CommitTitle(", FrontDoorTiles, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFrontDoorTilesReachOnlyTheBuildersSharedMembers()
    {
        var reaches = System.Text.RegularExpressions.Regex.Matches(FrontDoorTiles, @"RuntimePayloadBuilder\.(\w+)")
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);

        Assert.Equal(
            ["Entry", "PartSeparator", "RuntimeTileContext"],
            reaches);

        var shared = System.Text.RegularExpressions.Regex.Matches(FrontDoorTiles, @"RuntimeTileShared\.(\w+)")
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);

        Assert.Equal(["NeutralTile", "NoAddress"], shared);
    }

    /// <summary>
    /// #3063: the tile-line words are named as private consts beside <c>WebAppsWord</c>. This source scan pins that
    /// the file declares each new const.
    /// </summary>
    [Fact]
    public void TheFrontDoorTilesDeclareTheTileLineWordConsts()
    {
        var source = FrontDoorTiles;

        var expectedConsts = new[]
        {
            "private const string NoHealthyOriginWords",
            "private const string NoOriginsWords",
            "private const string OriginsBeingCheckedWords",
            "private const string NotCheckedYetWords",
            "private const string VersionNotKnownWords",
            "private const string ReadingPinnedWords",
            "private const string NoPinnedWords",
            "private const string PinnedNotKnownWords",
            "private const string RotatesOverLead",
            "private const string RoutesToLead",
            "private const string VersionLead",
            "private const string DiffersFromPinnedLead",
            "private const string PinnedLead",
            "private const string RegionsTail",
            "private const string PriorityOneTail",
            "private const string FailedOverTail",
            "private const string InSyncTail",
            "private const string NotComparedTail"
        };

        foreach (var expected in expectedConsts)
        {
            Assert.Contains(expected, source, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// #3063: each former inline literal appears exactly once in the file (in its const declaration), so the word
    /// is not typed inline anywhere else.
    /// </summary>
    [Fact]
    public void TheFormerInlineLiteralsAppearExactlyOnceAsConsts()
    {
        var source = FrontDoorTiles;

        var literals = new[]
        {
            "no healthy origin",
            "no origins in the topology",
            "origins being checked",
            "not checked yet",
            "version not known",
            "reading the pinned version",
            "no pinned version",
            "pinned version not known"
        };

        foreach (var literal in literals)
        {
            Assert.Equal(1, MarkupGuards.CountOccurrences(source, $"\"{literal}\""));
        }
    }
}
