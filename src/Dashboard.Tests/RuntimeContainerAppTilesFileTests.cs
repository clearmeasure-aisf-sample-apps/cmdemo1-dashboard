namespace Dashboard.Tests;

/// <summary>
/// #2569 (after #2526): the container app tile family lives in <c>Runtime/RuntimeContainerAppTiles.cs</c>, and
/// <c>RuntimePayloadBuilder</c> asks <c>RuntimeContainerAppTiles.Tile</c> for each container app and
/// <c>RuntimeContainerAppTiles.Probes</c> once for what the probes saw. The source-scan guards below pin that the
/// builder holds none of the moved members, and that the container app tiles reach the shared tile vocabulary through
/// <c>RuntimeTileShared</c> and the shared tile context through <c>RuntimePayloadBuilder</c>.
/// </summary>
public class RuntimeContainerAppTilesFileTests
{
    private static string Builder => RuntimeTileSources.Text(RuntimeTileSources.Builder);

    private static string ContainerAppTiles => RuntimeTileSources.Text("RuntimeContainerAppTiles.cs");

    /// <summary>The moved members, as the builder spelled them; the entry point <c>ContainerAppTile</c> is
    /// <c>RuntimeContainerAppTiles.Tile</c> in its new home.</summary>
    public static TheoryData<string> MovedMembers =>
    [
        "ContainerAppTile(",
        "Dictionary<string, ContainerAppStatus> Probes(",
        "HourlyCheckText.Result(",
        "ContainerAppText.Title(",
        "no public address known",
    ];

    [Theory]
    [MemberData(nameof(MovedMembers))]
    public void TheMovedMemberLivesInTheContainerAppTilesAndNotInTheBuilder(string member)
    {
        var builder = Builder;

        Assert.True(builder.Length > 10_000, "only a few characters read from the builder: the guard is checking nothing");
        Assert.DoesNotContain(member, builder, StringComparison.Ordinal);
        Assert.Contains(member == "ContainerAppTile(" ? "static RuntimeTile Tile(" : member, ContainerAppTiles, StringComparison.Ordinal);
    }

    [Fact]
    public void TheBuilderAsksTheContainerAppTilesExactlyOnceForEach()
    {
        var builder = Builder;

        Assert.Contains("internal static class RuntimeContainerAppTiles", ContainerAppTiles, StringComparison.Ordinal);
        Assert.Equal(1, MarkupGuards.CountOccurrences(builder, "RuntimeContainerAppTiles.Tile("));
        Assert.Equal(1, MarkupGuards.CountOccurrences(builder, "RuntimeContainerAppTiles.Probes("));
    }

    /// <summary>#2566: the probe target and the watch list live with the container app tiles; the builder keeps its
    /// public <c>ContainerTarget</c> / <c>Watch</c> entry points only as one-line forwarders.</summary>
    [Fact]
    public void TheBuildersContainerTargetAndWatchForwardToTheContainerAppTiles()
    {
        var builder = Builder;

        Assert.Contains("public static ContainerAppTarget? ContainerTarget(RuntimeNode node) => RuntimeContainerAppTiles.ContainerTarget(node);", builder, StringComparison.Ordinal);
        Assert.Contains("public static RuntimeWatch Watch(RuntimeManifest manifest) => RuntimeContainerAppTiles.Watch(manifest);", builder, StringComparison.Ordinal);
        Assert.DoesNotContain("new ContainerAppTarget(", builder, StringComparison.Ordinal);
        Assert.Contains("internal static ContainerAppTarget? ContainerTarget(RuntimeNode node)", ContainerAppTiles, StringComparison.Ordinal);
        Assert.Contains("internal static RuntimeWatch Watch(RuntimeManifest manifest)", ContainerAppTiles, StringComparison.Ordinal);
    }

    [Fact]
    public void TheContainerAppTilesReachOnlyTheBuildersSharedMembers()
    {
        var shared = System.Text.RegularExpressions.Regex.Matches(ContainerAppTiles, @"RuntimeTileShared\.(\w+)")
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);

        Assert.Equal(
            ["HealthOrNeutral", "NoAddress"],
            shared);

        var reaches = System.Text.RegularExpressions.Regex.Matches(ContainerAppTiles, @"RuntimePayloadBuilder\.(\w+)")
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);

        Assert.Equal(
            ["RuntimeTileContext"],
            reaches);
    }
}
