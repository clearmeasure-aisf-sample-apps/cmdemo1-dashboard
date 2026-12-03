namespace Dashboard.Tests;

/// <summary>
/// #2555 (slice 2 of #2526): the database tile family lives in <c>Runtime/RuntimeDatabaseTiles.cs</c>, and
/// <c>RuntimePayloadBuilder</c> asks <c>RuntimeDatabaseTiles.Tile</c> for each SQL node. The source-scan guards below
/// pin that the builder holds none of the moved members, and that the database tiles reach the shared tile
/// vocabulary through <c>RuntimeTileShared</c> and the two shared types through <c>RuntimePayloadBuilder</c>.
/// </summary>
public class RuntimeDatabaseTilesFileTests
{
    private static string Builder => RuntimeTileSources.Text(RuntimeTileSources.Builder);

    private static string DatabaseTiles => RuntimeTileSources.Text("RuntimeDatabaseTiles.cs");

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
        Assert.Equal(
            ["BackgroundSql", "LivenessLine", "Names", "NeutralTile", "NotConfirmed", "UnprobedUnder", "WaitingTile", "WebApps"],
            RuntimeTileSources.SharedMembers(DatabaseTiles, "RuntimeTileShared"));

        Assert.Equal(
            ["Entry", "RuntimeTileContext"],
            RuntimeTileSources.SharedMembers(DatabaseTiles, "RuntimePayloadBuilder"));
        // #2556: the per-minute rate of the queries moved with the web app tiles, and the database tiles ask them for it.
        Assert.Contains("RuntimeWebAppTiles.PerMinuteRate(", DatabaseTiles, StringComparison.Ordinal);
    }

    /// <summary>#3176: each fixed word of the database tiles has one named owner, a private const at the top of the class.</summary>
    public static TheoryData<string, string> NamedWords => new()
    {
        { "NotProbedLine", "not probed from the browser" },
        { "NotProbedWhy", "the database takes no call from a browser, and this page checks no web app that uses it." },
        { "NoCheckPassesLine", "no health check of its apps passes" },
        { "CheckNotReadLine", "health check not read" },
        { "ContainerAppUser", "the container app that uses it" },
        { "ContainerAppsUser", "the container apps that use it" },
        { "QueriesNoun", "queries" },
        { "ConnectWhat", "connect to the database" },
        { "ConnectTells", "whether it answers" }
    };

    [Theory]
    [MemberData(nameof(NamedWords))]
    public void TheTileWordIsTypedOnceAsItsPrivateConst(string name, string word)
    {
        var quoted = $"\"{word}\"";

        var source = DatabaseTiles;
        var inDocAttributes = MarkupGuards.CountOccurrences(source, $"name={quoted}");

        Assert.Equal(1, MarkupGuards.CountOccurrences(source, quoted) - inDocAttributes);
        Assert.Contains($"private const string {name} = {quoted};", source, StringComparison.Ordinal);
    }
}
