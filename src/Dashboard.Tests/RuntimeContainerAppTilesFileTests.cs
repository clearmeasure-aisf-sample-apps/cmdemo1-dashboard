namespace Dashboard.Tests;

/// <summary>
/// #2566 (slice of #2526): the container-app tile and its helpers live in <c>Runtime/RuntimeContainerAppTiles.cs</c>, and
/// <c>RuntimePayloadBuilder</c> keeps the tiles and the regions and asks <c>RuntimeContainerAppTiles.Tile</c> for each
/// container-app node. The source-scan guards below pin that the builder holds no second copy for them to miss, and
/// that the container-app tiles reach the builder's shared words only through <c>RuntimePayloadBuilder.&lt;member&gt;</c>.
/// </summary>
public class RuntimeContainerAppTilesFileTests
{
    private static string Builder => File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimePayloadBuilder.cs")));

    private static string ContainerAppTiles => File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimeContainerAppTiles.cs")));

    /// <summary>
    /// The members of the container-app tile family the issue moves out of the builder, as the builder spelled them;
    /// the entry point <c>ContainerAppTile</c> is <c>RuntimeContainerAppTiles.Tile</c> in its new home. The builder's
    /// public entry points <c>ContainerTarget</c> and <c>Watch</c> are not moved but delegated, and are pinned by
    /// <see cref="TheBuilderDelegatesItsPublicEntryPointsToTheContainerAppTiles"/> instead - listing them here would
    /// collide with that delegation, which necessarily spells <c>RuntimeContainerAppTiles.ContainerTarget(</c> and
    /// <c>RuntimeContainerAppTiles.Watch(</c> in the builder.
    /// </summary>
    public static TheoryData<string> MovedMembers =>
    [
        "ContainerAppTile(",
        "NoAddress(",
    ];

    [Theory]
    [MemberData(nameof(MovedMembers))]
    public void TheMovedMemberLivesInTheContainerAppTilesAndNotInTheBuilder(string member)
    {
        var builder = Builder;
        var containerAppTiles = ContainerAppTiles;

        Assert.True(builder.Length > 10_000, "only a few characters read from the builder: the guard is checking nothing");
        Assert.Contains("internal static class RuntimeContainerAppTiles", containerAppTiles, StringComparison.Ordinal);
        if (member == "ContainerAppTile(")
        {
            // The tile is renamed Tile in its new home; the builder must hold no bare tile body under the old name.
            Assert.DoesNotContain("ContainerAppTile(", builder, StringComparison.Ordinal);
            Assert.Contains("static RuntimeTile Tile(", containerAppTiles, StringComparison.Ordinal);
        }
        else
        {
            Assert.DoesNotContain(member, builder, StringComparison.Ordinal);
            Assert.Contains(member, containerAppTiles, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheBuilderAsksTheContainerAppTilesExactlyOnce()
    {
        var builder = Builder;

        Assert.True(builder.Length > 10_000, "only a few characters read from the builder: the guard is checking nothing");
        Assert.Equal(1, MarkupGuards.CountOccurrences(builder, "RuntimeNodeKind.ContainerApp => RuntimeContainerAppTiles.Tile("));
    }

    [Fact]
    public void TheBuilderDelegatesItsPublicEntryPointsToTheContainerAppTiles()
    {
        var builder = Builder;

        Assert.True(builder.Length > 10_000, "only a few characters read from the builder: the guard is checking nothing");
        Assert.Equal(1, MarkupGuards.CountOccurrences(builder, "RuntimeContainerAppTiles.ContainerTarget("));
        Assert.Equal(1, MarkupGuards.CountOccurrences(builder, "RuntimeContainerAppTiles.Watch("));
        Assert.Equal(1, MarkupGuards.CountOccurrences(builder, "RuntimeContainerAppTiles.Probes("));
    }

    [Fact]
    public void TheContainerAppTilesReachOnlyTheBuildersSharedMembers()
    {
        var reaches = System.Text.RegularExpressions.Regex.Matches(ContainerAppTiles, @"RuntimePayloadBuilder\.(\w+)")
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);

        Assert.Equal(["HealthOrNeutral", "NoAddress", "RuntimeTileContext"], reaches);
    }
}
