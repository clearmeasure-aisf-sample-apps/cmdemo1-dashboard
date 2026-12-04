using Dashboard.Health;

namespace Dashboard.Runtime;

/// <summary>
/// The tile vocabulary the database, dependency and container app tile families share: the neutral and not-probed
/// labels, the liveness line, the waiting tile, and the small set of helpers every family of tiles builds on
/// (<see cref="NeutralTile"/>, <see cref="NotProbedTile"/>, <see cref="HealthOrNeutral"/>, <see cref="UnprobedUnder"/>,
/// <see cref="WaitingTile"/>, <see cref="Names"/>). The families reach it through this class; the entry type, the tile
/// context and the description length stay on <see cref="RuntimePayloadBuilder"/>.
/// </summary>
internal static class RuntimeTileShared
{
    /// <summary>The label of a neutral tile this page does not check.</summary>
    private const string NotProbed = "Not probed";

    /// <summary>
    /// The mark between the app names a reachable title speaks: <c>app1, app2</c>. It reads the one owner,
    /// <see cref="CardParts.PartSeparator" />, instead of keeping its own copy.
    /// </summary>
    private const string NameSeparator = CardParts.PartSeparator;

    /// <summary>The lead of the host a tile's subject names after the node: the space and opening bracket of <c>name (host)</c>.</summary>
    private const string HostLead = " (";

    /// <summary>The closing bracket of the host a tile's subject names after the node.</summary>
    private const string HostClose = ")";

    /// <summary>The label of a neutral tile whose address is not known.</summary>
    internal const string NoAddress = "No address";

    /// <summary>The muted line of a node tile whose clients are all probed for liveness only (<see cref="RuntimeDependencyTiles.OnlyProbesLiveness"/>).</summary>
    internal const string LivenessLine = "probe Liveness leaves it alone";

    /// <summary>The label of a neutral tile that no passing health check confirms: the entry may be healthy while every app that reports it fails its own check, so neither side is called the cause.</summary>
    internal const string NotConfirmed = "Not confirmed";

    /// <summary>What the background SQL commands are (<see cref="TelemetrySnapshot.SqlBackground" />), said after their count.</summary>
    public const string BackgroundSql = "in the background (mostly the message bus polling the database)";

    /// <summary>The apps a web app's health check speaks for, as a tile's words name them.</summary>
    internal const string WebApps = "web apps";

    /// <summary>
    /// The list of app names that the reachable titles (<see cref="RuntimeDependencyTiles.ReadTitle"/>, <see cref="RuntimeDatabaseTiles.DatabaseReachedTitle"/>) speak,
    /// joined with <see cref="NameSeparator"/>.
    /// </summary>
    internal static string Names(IEnumerable<string> names) => string.Join(NameSeparator, names);

    /// <summary>
    /// The subject of a tile that names a node together with its host: <c>name (host)</c>, between
    /// <see cref="HostLead"/> and <see cref="HostClose"/>. The one owner of that shape for the unchecked tiles
    /// (<see cref="RuntimeUncheckedTiles"/>) and the this-page tile of <see cref="RuntimePayloadBuilder"/>.
    /// </summary>
    internal static string NameAndHost(string name, string host) => name + HostLead + host + HostClose;

    internal static RuntimeTile NeutralTile(RuntimeNode node, string label, string line, string title) =>
        new(node.Alias, TileState.Neutral.Word(), label, null, line.Length > 0 ? [new RuntimeTileLine(line, RuntimeLineTone.Muted)] : [], null, title);

    /// <summary>A node this page does not check: neutral, labelled <see cref="NotProbed"/>.</summary>
    internal static RuntimeTile NotProbedTile(RuntimeNode node, string line, string title) =>
        NeutralTile(node, NotProbed, line, title);

    /// <summary>
    /// What Resource Health said of a node, or else a neutral tile under <paramref name="label"/> with
    /// <paramref name="line"/>, titled with the node's name and <paramref name="why"/> - the reason this page has just
    /// worked out for not checking it (#1709).
    /// </summary>
    internal static RuntimeTile HealthOrNeutral(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node, string why, string label, string line) =>
        ctx.Health.Tile(node, why) ?? NeutralTile(node, label, line, $"{node.Name}: {why}");

    /// <summary>What Resource Health said of a node, or else not probed under <paramref name="why"/> (#1709).</summary>
    internal static RuntimeTile UnprobedUnder(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node, string why, string line) =>
        HealthOrNeutral(ctx, node, why, NotProbed, line);

    /// <summary>A tile still waiting for the health checks of the apps that use the node; <paramref name="users"/> names those apps (<see cref="WebApps"/>, and the database tiles' container apps).</summary>
    internal static RuntimeTile WaitingTile(RuntimeNode node, string users)
    {
        // The label is the dashboard's pending badge word, owned by HealthClassifier; the lowercase state word
        // "checking" is a different word, at the JSON boundary, from TileState.Checking.Word().
        return new(node.Alias, TileState.Checking.Word(), HealthClassifier.CheckingWord, null, [new RuntimeTileLine("waiting for the health checks", RuntimeLineTone.Muted)], null, $"{node.Name}: waiting for the health checks of the {users} that use it.");
    }
}
