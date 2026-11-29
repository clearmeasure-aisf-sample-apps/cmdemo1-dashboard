namespace Dashboard.Tests;

/// <summary>
/// #2555 (slice 2 of #2526): the database tile family lives in <c>Runtime/RuntimeDatabaseTiles.cs</c>, and
/// <c>RuntimePayloadBuilder</c> asks <c>RuntimeDatabaseTiles.Tile</c> for each SQL node. The source-scan guards below
/// pin that the builder holds none of the moved members, and that the database tiles reach the shared tile
/// vocabulary through <c>RuntimeTileShared</c> and the two shared types through <c>RuntimePayloadBuilder</c>.
/// </summary>
public class RuntimeDatabaseTilesFileTests
{
    private static string Builder => File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimePayloadBuilder.cs")));

    private static string DatabaseTiles => File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimeDatabaseTiles.cs")));

    /// <summary>The members of the database tile family the issue moves out of the builder, as the builder spelled
    /// them; the entry point <c>DatabaseTile</c> is <c>RuntimeDatabaseTiles.Tile</c> in its new home.</summary>
    public static TheoryData<string> MovedMembers =>
    [
        "DatabaseTile(",
        "DatabaseUnprobed(",
        "DatabaseUnconfirmed(",
        "DatabaseReachedTitle(",
        "QueriesSentence(",
        "DatabaseReachedTile(",
        "DatabaseFromContainerApps(",
        "PassedLine(",
        "ContainerSqlApps(",
        "record struct ContainerSqlApp(",
        "record struct Reached(",
    ];

    [Theory]
    [MemberData(nameof(MovedMembers))]
    public void TheMovedMemberLivesInTheDatabaseTilesAndNotInTheBuilder(string member)
    {
        var builder = Builder;

        Assert.True(builder.Length > 10_000, "only a few characters read from the builder: the guard is checking nothing");
        Assert.DoesNotContain(member, builder, StringComparison.Ordinal);
        Assert.Contains(member == "DatabaseTile(" ? "static RuntimeTile Tile(" : member, DatabaseTiles, StringComparison.Ordinal);
    }

    [Fact]
    public void TheBuilderAsksTheDatabaseTilesExactlyOnce()
    {
        var builder = Builder;

        Assert.Contains("internal static class RuntimeDatabaseTiles", DatabaseTiles, StringComparison.Ordinal);
        Assert.Equal(1, MarkupGuards.CountOccurrences(builder, "RuntimeDatabaseTiles.Tile("));
        Assert.Equal(1, MarkupGuards.CountOccurrences(builder, "RuntimeNodeKind.Sql => RuntimeDatabaseTiles.Tile("));
    }

    [Fact]
    public void TheDatabaseTilesReachOnlyTheBuildersSharedMembers()
    {
        var shared = System.Text.RegularExpressions.Regex.Matches(DatabaseTiles, @"RuntimeTileShared\.(\w+)")
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);

        Assert.Equal(
            ["BackgroundSql", "LivenessLine", "Names", "NeutralTile", "NotConfirmed", "UnprobedUnder", "WaitingTile", "WebApps"],
            shared);

        var reaches = System.Text.RegularExpressions.Regex.Matches(DatabaseTiles, @"RuntimePayloadBuilder\.(\w+)")
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);

        Assert.Equal(
            ["Entry", "RuntimeTileContext"],
            reaches);
        // #2556: the per-minute rate of the queries moved with the web app tiles, and the database tiles ask them for it.
        Assert.Contains("RuntimeWebAppTiles.PerMinuteRate(", DatabaseTiles, StringComparison.Ordinal);
    }
}
