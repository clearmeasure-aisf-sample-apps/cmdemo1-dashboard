namespace Dashboard.Tests;

/// <summary>
/// #2526 (step 4 of #534): the dependency tile and its helpers live in <c>Runtime/RuntimeDependencyTiles.cs</c>, and
/// <c>RuntimePayloadBuilder</c> keeps the tiles and the regions and asks <c>RuntimeDependencyTiles.Tile</c> for each
/// dependency node. The source-scan guards below pin that the builder holds no second copy for them to miss, and
/// that the dependency tiles reach the shared tile vocabulary through <c>RuntimeTileShared</c> and the shared
/// types (the entry type and the description length) through <c>RuntimePayloadBuilder</c>.
/// </summary>
public class RuntimeDependencyTilesFileTests
{
    private static string Builder => File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimePayloadBuilder.cs")));

    private static string DependencyTiles => File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimeDependencyTiles.cs")));

    [Fact]
    public void TheDependencyTilesOwnTheTileAndTheBuilderHoldsNoSecondCopy()
    {
        var builder = Builder;
        var dependencyTiles = DependencyTiles;

        Assert.Contains("internal static class RuntimeDependencyTiles", dependencyTiles, StringComparison.Ordinal);
        // The dependency tile's entry point, over the shared Entry list, is declared here; the builder's own web-app
        // Tile keeps its own signature and is not the dependency's.
        Assert.Matches(@"static RuntimeTile Tile\(RuntimePayloadBuilder\.RuntimeTileContext ctx, RuntimeNode node, List<RuntimePayloadBuilder\.Entry> clients\)", dependencyTiles);
    }

    /// <summary>
    /// #2568: a found reading is one record struct projected in one pass, so the entry and the read of the detailed
    /// health check it came from are never null and the tile needs no null-forgiving operator; the title sentence
    /// stays written once, in ReadTitle.
    /// </summary>
    [Fact]
    public void AFoundReadingIsOneRecordStructAndTheTileForgivesNoNull()
    {
        var dependencyTiles = DependencyTiles;

        Assert.Equal(1, MarkupGuards.CountOccurrences(dependencyTiles, "private readonly record struct DependencyReading(TargetStatus Target, HealthDetail Detail, HealthCheckEntry Check)"));
        Assert.DoesNotMatch(@"[\w\)\]]!(\.|\)|;|,)", dependencyTiles);
        Assert.Equal(1, MarkupGuards.CountOccurrences(dependencyTiles, "by the health check of"));
    }

    [Fact]
    public void TheBuilderAsksTheDependencyTilesExactlyOnce()
    {
        var builder = Builder;

        Assert.True(builder.Length > 10_000, "only a few characters read from the builder: the guard is checking nothing");
        Assert.Equal(1, MarkupGuards.CountOccurrences(builder, "RuntimeDependencyTiles.Tile("));
    }

    [Fact]
    public void TheEntryIsOneSharedInternalTypeAndTheDependencyTilesReachNoPrivateOfTheBuilder()
    {
        var builder = Builder;
        var dependencyTiles = DependencyTiles;
        var entry = typeof(RuntimePayloadBuilder).GetNestedType("Entry", System.Reflection.BindingFlags.NonPublic);

        // Internal (assembly), not private: the one entry type the builder and the dependency tiles share.
        Assert.NotNull(entry);
        Assert.True(entry.IsNestedAssembly, "RuntimePayloadBuilder.Entry is not internal");
        Assert.Equal(1, MarkupGuards.CountOccurrences(builder, "internal sealed record Entry("));
        Assert.DoesNotContain("record Entry(", dependencyTiles, StringComparison.Ordinal);

        // The dependency tiles read the shared tile vocabulary from RuntimeTileShared, and read the builder's entry
        // type and its shared description length (the description length stays public on the builder), never one of
        // its private helpers.
        var shared = System.Text.RegularExpressions.Regex.Matches(dependencyTiles, @"RuntimeTileShared\.(\w+)")
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);
        Assert.Equal(
            ["LivenessLine", "Names", "NeutralTile", "NotConfirmed", "NotProbedTile", "WaitingTile", "WebApps"],
            shared);

        var reaches = System.Text.RegularExpressions.Regex.Matches(dependencyTiles, @"RuntimePayloadBuilder\.(\w+)")
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);
        Assert.Equal(
            ["DescriptionLength", "Entry", "RuntimeTileContext"],
            reaches);
        Assert.Equal(36, RuntimePayloadBuilder.DescriptionLength);
    }
}
