using Dashboard.Health;

namespace Dashboard.Runtime;

/// <summary>
/// The tile of a dependency node: the entry of the web apps' detailed health checks the manifest names says its state.
/// Its clients, liveness and reachable helpers are shared with the database's tile (<see cref="RuntimeDatabaseTiles"/>, #2555).
/// It takes the shared tile vocabulary from <see cref="RuntimeTileShared"/> and the shared types from
/// <see cref="RuntimePayloadBuilder"/>.
/// </summary>
internal static class RuntimeDependencyTiles
{
    /// <summary>The label of a neutral tile whose state the detailed health checks of the apps that use it do not tell: no entry of that name, no answer, or an entry that knows nothing. Owned by <see cref="Dashboard.Health.HealthDetailText.NotKnown" /> so this page and the health-check words cannot drift (#2055).</summary>
    private const string NotKnown = HealthDetailText.NotKnown;

    /// <summary>The label of a tile a passing health check reached; the browser itself calls neither the database nor a dependency.</summary>
    private const string Reachable = "Reachable";

    /// <summary>How many characters of a health check entry's name fit the line of a dependency's tile, where no description stands in for it.</summary>
    private const int CheckNameLength = 14;

    /// <summary>The muted line of a dependency no web app that uses it is checked for, so nothing reads its entry.</summary>
    private const string NoClientCheckedLine = "no web app that uses it is checked";

    /// <summary>The muted line of a dependency the manifest names no health check entry for (no <c>dependencies[].healthCheck</c>).</summary>
    private const string NoCheckNamedLine = "no health check names it";

    /// <summary>The lead of the muted line of a dependency whose entry no answering detailed health check has; the entry's name, cut to <see cref="CheckNameLength"/>, follows.</summary>
    private const string NoEntryLead = "no health check entry ";

    /// <summary>The muted line of a dependency no web app that uses it answers a detailed health check for.</summary>
    private const string NoDetailAnswersLine = "no detailed health check answers";

    /// <summary>The muted line of a dependency whose entry is healthy while every web app that reports it fails its own health check.</summary>
    private const string NoPassingReporterLine = "no web app that reports it passes";

    /// <summary>The verdict <see cref="ReadTitle"/> opens with on the reachable exit; its other readings give none.</summary>
    private const string ReachableVerdict = "reachable, ";

    /// <summary>The tail of a reachable dependency's line when its entry gives no words of its own: <see cref="CheckWords"/> then this.</summary>
    private const string PassedTail = " passed";

    /// <summary>The lead of <see cref="CheckWords"/>: the words before the entry's name, cut to <see cref="CheckNameLength"/>.</summary>
    private const string CheckWordsLead = "health check ";

    /// <summary>
    /// One web app's reading of the entry the manifest names: the app, the detailed health check it answered and the
    /// entry found in it. A reading exists only when both were read, so its time and its entry need no null-forgiving.
    /// </summary>
    private readonly record struct DependencyReading(TargetStatus Target, HealthDetail Detail, HealthCheckEntry Check)
    {
        /// <summary>When the reading was taken: the app's last probe, else when its detailed health check was read.</summary>
        public DateTimeOffset At => Target.Last?.CheckedAt ?? Detail.ReadAt;

        /// <summary>True when the entry is healthy on a web app whose own health check passed.</summary>
        public bool Passed => Check.IsHealthy && Target.Last is { State: HealthState.Healthy, Probe: ProbeKind.Health };

        /// <summary>The app's reading of the entry named <paramref name="check"/>; null when it read no detailed health check or that has no such entry.</summary>
        public static DependencyReading? Of(TargetStatus target, string check) =>
            target.HealthDetail is { } detail && detail.Find(check) is { } entry ? new DependencyReading(target, detail, entry) : null;
    }

    /// <summary>
    /// A dependency from the detailed health checks of the web apps that use it: the entry the manifest names says its
    /// state. Reachable when that entry is healthy on a web app that passes its health check; degraded or unhealthy as
    /// the entry says; and neutral, with the reason in words, whenever no web app tells (no entry named, no detailed
    /// health check, the probe Liveness, which reads none).
    /// </summary>
    internal static RuntimeTile Tile(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node, List<RuntimePayloadBuilder.Entry> clients)
    {
        if (clients.Count == 0)
        {
            return RuntimeTileShared.NotProbedTile(node, NoClientCheckedLine, $"{node.Name}: this page checks no web app that uses it.");
        }

        if (node.HealthCheck is not { } check)
        {
            return RuntimeTileShared.NotProbedTile(
                node,
                NoCheckNamedLine,
                $"{node.Name}: the system names no entry of the web apps' detailed health check for it (dependencies[].healthCheck in system.json), so this page cannot tell its state.");
        }

        if (OnlyProbesLiveness(clients))
        {
            return RuntimeTileShared.NotProbedTile(
                node,
                RuntimeTileShared.LivenessLine,
                $"{node.Name}: {LivenessWhy("read what the web apps' health checks found", "its state")}");
        }

        List<DependencyReading> found = [.. clients.Select(entry => DependencyReading.Of(entry.Target, check)).OfType<DependencyReading>()];
        if (found.Count == 0)
        {
            return NoReadingTile(node, clients, check);
        }

        var worst = found.OrderBy(reading => HealthDetailText.Severity(reading.Check.State)).First();
        List<DependencyReading> passed = [.. found.Where(reading => reading.Passed)];
        return passed.Count > 0
            ? ReachedTile(ctx, node, check, passed, worst)
            : WorstStateTile(ctx, node, check, worst);
    }

    /// <summary>No web app found the named entry: still waiting, an answer without that entry, or no answer at all.</summary>
    private static RuntimeTile NoReadingTile(RuntimeNode node, List<RuntimePayloadBuilder.Entry> clients, string check)
    {
        if (clients.Any(entry => entry.Target.State == HealthState.Pending))
        {
            return RuntimeTileShared.WaitingTile(node, RuntimeTileShared.WebApps);
        }

        if (clients.Any(entry => entry.Target.HealthDetail is not null))
        {
            return RuntimeTileShared.NeutralTile(
                node,
                NotKnown,
                NoEntryLead + HealthDetailText.Brief(check, CheckNameLength),
                $"{node.Name}: the detailed health check of the web apps that use it has no entry named {check}, so this page cannot tell its state.");
        }

        return RuntimeTileShared.NeutralTile(
            node,
            NotKnown,
            NoDetailAnswersLine,
            $"{node.Name}: no web app that uses it answers its detailed health check, where the entry {check} would tell its state.");
    }

    /// <summary>
    /// At least one web app that passes its health check found the entry healthy: reachable, and when another reading
    /// says otherwise the line names the one that differs.
    /// </summary>
    private static RuntimeTile ReachedTile(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node, string check, List<DependencyReading> passed, DependencyReading worst)
    {
        var first = passed[0];
        var names = RuntimeTileShared.Names(passed.Select(reading => reading.Target.Name));
        var reachable = ReadTitle(node, ReachableVerdict, names, first.At, ctx.Zone, first.Check);

        // One web app reaches it and another says otherwise: reachable, and the line names the one that differs.
        if (!worst.Check.IsHealthy)
        {
            return ReachableTile(
                node,
                new RuntimeTileLine($"{worst.Target.Label} reports it {HealthDetailText.Label(worst.Check.State).ToLowerInvariant()}", RuntimeLineTone.Warn),
                null,
                $"{reachable} Not so for {worst.Target.Name}: {HealthDetailText.Title(worst.Check)}");
        }

        var line = first.Check.Description is { } description
            ? HealthDetailText.Brief(description, RuntimePayloadBuilder.DescriptionLength)
            : CheckWords(check) + PassedTail;
        return ReachableTile(node, new RuntimeTileLine(line, RuntimeLineTone.Ok), null, reachable);
    }

    /// <summary>No web app that passes its health check found the entry healthy: the worst reading says the state.</summary>
    private static RuntimeTile WorstStateTile(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node, string check, DependencyReading worst)
    {
        // The label is the health check's own word ("Degraded", "Unhealthy", ...), owned by HealthDetailText.Label.
        var label = HealthDetailText.Label(worst.Check.State);
        var words = worst.Check.Description is { } said ? HealthDetailText.Brief(said, RuntimePayloadBuilder.DescriptionLength) : $"{CheckWords(check)}: {label.ToLowerInvariant()}";
        var title = ReadTitle(node, string.Empty, worst.Target.Name, worst.At, ctx.Zone, worst.Check);
        return worst.Check.State switch
        {
            CheckState.Unhealthy or CheckState.Degraded => new RuntimeTile(node.Alias, TileState.Unhealthy.Word(), label, null, [new RuntimeTileLine(words, RuntimeLineTone.Warn)], null, title),
            CheckState.Unknown => RuntimeTileShared.NeutralTile(node, NotKnown, words, title),
            _ => RuntimeTileShared.NeutralTile(
                node,
                RuntimeTileShared.NotConfirmed,
                NoPassingReporterLine,
                $"{node.Name}: the entry {check} is healthy, but no web app that reports it passes its own health check, so this page does not call it reachable."),
        };
    }

    /// <summary>The line's words for the named entry when it gives none of its own: "health check" and its name, cut to fit.</summary>
    private static string CheckWords(string check) => CheckWordsLead + HealthDetailText.Brief(check, CheckNameLength);

    /// <summary>
    /// The title of a dependency read from the detailed health check of the web apps that use it, written once for its
    /// reachable exit (<paramref name="verdict"/> <see cref="ReachableVerdict"/>) and its other readings (no verdict): who read it, when,
    /// that the browser does not call it, and the entry's own words (#1753).
    /// <para>
    /// Its words differ from the database's (<c>RuntimeDatabaseTiles.DatabaseReachedTitle</c>) on purpose, so do not merge the two:
    /// the database's says its health checks <em>connected to it</em> and names its kind ("The database takes no call
    /// from a browser"), because a passing check is the database answering a connection; a dependency's is only what
    /// one entry of a web app's detailed health check reports, so it says whose check told it and quotes that entry.
    /// </para>
    /// </summary>
    private static string ReadTitle(RuntimeNode node, string verdict, string names, DateTimeOffset at, TimeZoneInfo zone, HealthCheckEntry entry) =>
        $"{node.Name}: {verdict}by the health check of {names} (last {TimeText.Clock(at, zone)}). The browser does not call it. {HealthDetailText.Title(entry)}";

    /// <summary>
    /// A node reached through the health checks of the apps that use it: healthy, labelled <see cref="Reachable"/>,
    /// with one line. The database's exits and the dependency's reachable exits all build it (#1749, #1753).
    /// </summary>
    internal static RuntimeTile ReachableTile(RuntimeNode node, RuntimeTileLine line, string? facts, string title) =>
        new(node.Alias, TileState.Healthy.Word(), Reachable, facts, [line], null, title);

    /// <summary>The checked web apps with a relationship of that kind to the node (the database, a dependency).</summary>
    internal static List<RuntimePayloadBuilder.Entry> Clients(RuntimeDiagramIndex<RuntimePayloadBuilder.Entry> index, RuntimeNode node, RuntimeEdgeKind kind) =>
        [.. new RuntimeClients(index.Manifest, node, kind).Of(index.Entry)];

    /// <summary>True when every client that reports was probed for liveness only, so none of them read what the node answers.</summary>
    internal static bool OnlyProbesLiveness(List<RuntimePayloadBuilder.Entry> clients) =>
        clients.All(entry => entry.Target.Last is { Probe: ProbeKind.Liveness });

    /// <summary>
    /// Why a node whose clients are all probed for liveness only is not probed: what the Liveness probe does not do
    /// (<paramref name="cannot"/>) and what choosing Health check would show (<paramref name="toSee"/>).
    /// </summary>
    internal static string LivenessWhy(string cannot, string toSee) =>
        $"the probe is Liveness, which does not {cannot}. Choose Health check to see {toSee}.";
}
