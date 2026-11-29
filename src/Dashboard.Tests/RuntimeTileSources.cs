namespace Dashboard.Tests;

/// <summary>
/// The source files that build the runtime page's tiles: the builder, the shared tile vocabulary, and each tile
/// family it asks (#2569). The
/// source-scan guards (<see cref="RuntimePayloadLabelVocabularyTests"/>, <see cref="RuntimePayloadAppKindWordsTests"/>,
/// <see cref="RuntimeLineToneTests"/>, <see cref="OnlyProbesLivenessTests"/>,
/// <see cref="RuntimePayloadDatabaseReachedReadingTests"/>) read them through this one list, so a tile family moved
/// into a file of its own is scanned by every guard as soon as it is named here.
/// </summary>
internal static class RuntimeTileSources
{
    /// <summary>The builder's own file name.</summary>
    public const string Builder = "RuntimePayloadBuilder.cs";

    /// <summary>The builder, then the tile family files, as names under <c>Runtime/</c>.</summary>
    public static readonly string[] Files =
    [
        Builder,
        "RuntimeTileShared.cs",
        "RuntimeDependencyTiles.cs",
        "RuntimeDatabaseTiles.cs",
        "RuntimeFrontDoorTiles.cs",
        "RuntimeWebAppTiles.cs",
        "RuntimeContainerAppTiles.cs",
        "RuntimeUncheckedTiles.cs",
    ];

    /// <summary>The text of one file under <c>Runtime/</c>.</summary>
    public static string Text(string file) => File.ReadAllText(PathOf(file));

    /// <summary>The lines of every tile source, in the order of <see cref="Files"/>.</summary>
    public static string[] Lines() =>
        [.. Files.SelectMany(file => File.ReadAllLines(PathOf(file)))];

    /// <summary>The full path of one file under <c>Runtime/</c>, the one path rule <see cref="Text"/> and <see cref="Lines"/> share.</summary>
    private static string PathOf(string file) => MarkupGuards.SourcePath(Path.Combine("Runtime", file));

    /// <summary>The text of every tile source, one file after another.</summary>
    public static string AllText() => string.Join("\n", Files.Select(Text));

    /// <summary>
    /// The qualified members a tile source reaches through one shared type: the distinct, ordered names after
    /// <c>qualifier</c>'s <c>.</c> in <paramref name="sourceText"/> (for example the members reached through
    /// <c>RuntimeTileShared</c> or <c>RuntimePayloadBuilder</c>), the shape every reach guard derives (#2699).
    /// </summary>
    public static IReadOnlyList<string> SharedMembers(string sourceText, string qualifier) =>
        System.Text.RegularExpressions.Regex.Matches(sourceText, $"{qualifier}\\.(\\w+)")
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();
}
