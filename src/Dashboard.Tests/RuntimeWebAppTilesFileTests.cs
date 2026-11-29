namespace Dashboard.Tests;

/// <summary>
/// #2556 (slice 3 of #2526): the web app tile family lives in <c>Runtime/RuntimeWebAppTiles.cs</c>, and
/// <c>RuntimePayloadBuilder</c> asks <c>RuntimeWebAppTiles.Tile</c> for each web app the monitor checks. The
/// source-scan guards below pin that the builder holds none of the moved members, and that the web app tiles reach the
/// builder only through its shared tile words and helpers.
/// </summary>
public class RuntimeWebAppTilesFileTests
{
    private static string Builder => File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimePayloadBuilder.cs")));

    private static string WebAppTiles => File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimeWebAppTiles.cs")));

    /// <summary>The moved members, as the builder spelled them; the entry point <c>WebAppTile</c> is
    /// <c>RuntimeWebAppTiles.Tile</c> in its new home.</summary>
    public static TheoryData<string> MovedMembers =>
    [
        "WebAppTile(",
        "ChecksLine(",
        "RoleLine(",
        "SingleNodeLine(",
        "PerMinuteRate(",
        "TelemetryLines(",
        "string Errors(",
        "ServesTraffic",
    ];

    [Theory]
    [MemberData(nameof(MovedMembers))]
    public void TheMovedMemberLivesInTheWebAppTilesAndNotInTheBuilder(string member)
    {
        var builder = Builder;

        Assert.True(builder.Length > 10_000, "only a few characters read from the builder: the guard is checking nothing");
        Assert.DoesNotContain(member, builder, StringComparison.Ordinal);
        Assert.Contains(member == "WebAppTile(" ? "static RuntimeTile Tile(" : member, WebAppTiles, StringComparison.Ordinal);
    }

    [Fact]
    public void TheBuilderAsksTheWebAppTilesExactlyOnce()
    {
        var builder = Builder;

        Assert.Contains("internal static class RuntimeWebAppTiles", WebAppTiles, StringComparison.Ordinal);
        Assert.Equal(1, MarkupGuards.CountOccurrences(builder, "RuntimeWebAppTiles.Tile("));
    }

    [Fact]
    public void TheWebAppTilesReachOnlyTheBuildersSharedMembers()
    {
        var reaches = System.Text.RegularExpressions.Regex.Matches(WebAppTiles, @"RuntimePayloadBuilder\.(\w+)")
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);

        Assert.Equal(
            ["Entry", "MostMarks", "NotServing", "PartSeparator", "PerMinute", "RuntimeTileContext"],
            reaches);
    }
}
