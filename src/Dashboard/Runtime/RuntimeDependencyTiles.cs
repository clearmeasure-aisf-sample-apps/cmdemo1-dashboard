using Dashboard.Health;

namespace Dashboard.Runtime;

/// <summary>
/// The tile of a dependency node: the entry of the web apps' detailed health checks the manifest names says its state.
/// Shared with the database family the builder still holds; the database's exits move here with it (#2555).
/// </summary>
internal static class RuntimeDependencyTiles
{
    /// <summary>The label of a neutral tile whose state the detailed health checks of the apps that use it do not tell: no entry of that name, no answer, or an entry that knows nothing. Owned by <see cref="Dashboard.Health.HealthDetailText.NotKnown" /> so this page and the health-check words cannot drift (#2055).</summary>
    private const string NotKnown = HealthDetailText.NotKnown;

    /// <summary>The label of a tile a passing health check reached; the browser itself calls neither the database nor a dependency.</summary>
    private const string Reachable = "Reachable";

    /// <summary>How many characters of a health check's own words fit the line of a dependency's tile.</summary>
    public const int DescriptionLength = 36;

    /// <summary>How many characters of a health check entry's name fit the line of a dependency's tile, where no description stands in for it.</summary>
    private const int CheckNameLength = 14;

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
            return RuntimePayloadBuilder.NotProbedTile(node, "no web app that uses it is checked", $"{node.Name}: this page checks no web app that uses it.");
        }

        if (node.HealthCheck is not { } check)
        {
            return RuntimePayloadBuilder.NotProbedTile(
                node,
                "no health check names it",
                $"{node.Name}: the system names no entry of the web apps' detailed health check for it (dependencies[].healthCheck in system.json), so this page cannot tell its state.");
        }

        if (OnlyProbesLiveness(clients))
        {
            return RuntimePayloadBuilder.NotProbedTile(
                node,
                RuntimePayloadBuilder.LivenessLine,
                $"{node.Name}: {LivenessWhy("read what the web apps' health checks found", "its state")}");
        }

        var found = clients
            .Select(entry => (entry.Target, Check: entry.Target.HealthDetail?.Find(check)))
            .Where(reading => reading.Check is not null)
            .Select(reading => (reading.Target, Check: reading.Check!))
            .ToList();
        if (found.Count == 0)
        {
            if (clients.Any(entry => entry.Target.State == HealthState.Pending))
            {
                return RuntimePayloadBuilder.WaitingTile(node, RuntimePayloadBuilder.WebApps);
            }

            return clients.Any(entry => entry.Target.HealthDetail is not null)
                ? RuntimePayloadBuilder.NeutralTile(
                    node,
                    NotKnown,
                    $"no health check entry {HealthDetailText.Brief(check, CheckNameLength)}",
                    $"{node.Name}: the detailed health check of the web apps that use it has no entry named {check}, so this page cannot tell its state.")
                : RuntimePayloadBuilder.NeutralTile(
                    node,
                    NotKnown,
                    "no detailed health check answers",
                    $"{node.Name}: no web app that uses it answers its detailed health check, where the entry {check} would tell its state.");
        }

        var worst = found.OrderBy(reading => HealthDetailText.Severity(reading.Check.State)).First();
        var passed = found.Where(reading => reading.Check.IsHealthy && reading.Target.Last is { State: HealthState.Healthy, Probe: ProbeKind.Health }).ToList();
        if (passed.Count > 0)
        {
            var (target, entry) = passed[0];
            var names = RuntimePayloadBuilder.Names(passed.Select(reading => reading.Target.Name));
            var reachable = ReadTitle(node, "reachable, ", names, target.Last!.CheckedAt, ctx.Zone, entry);

            // One web app reaches it and another says otherwise: reachable, and the line names the one that differs.
            if (!worst.Check.IsHealthy)
            {
                return ReachableTile(
                    node,
                    new RuntimeTileLine($"{worst.Target.Label} reports it {HealthDetailText.Label(worst.Check.State).ToLowerInvariant()}", RuntimeLineTone.Warn),
                    null,
                    $"{reachable} Not so for {worst.Target.Name}: {HealthDetailText.Title(worst.Check)}");
            }

            var line = entry.Description is { } description
                ? HealthDetailText.Brief(description, DescriptionLength)
                : $"health check {HealthDetailText.Brief(check, CheckNameLength)} passed";
            return ReachableTile(node, new RuntimeTileLine(line, RuntimeLineTone.Ok), null, reachable);
        }

        // The label is the health check's own word ("Degraded", "Unhealthy", ...), owned by HealthDetailText.Label.
        var label = HealthDetailText.Label(worst.Check.State);
        var words = worst.Check.Description is { } said ? HealthDetailText.Brief(said, DescriptionLength) : $"health check {HealthDetailText.Brief(check, CheckNameLength)}: {label.ToLowerInvariant()}";
        var title = ReadTitle(node, string.Empty, worst.Target.Name, worst.Target.Last?.CheckedAt ?? worst.Target.HealthDetail!.ReadAt, ctx.Zone, worst.Check);
        return worst.Check.State switch
        {
            CheckState.Unhealthy or CheckState.Degraded => new RuntimeTile(node.Alias, TileState.Unhealthy.Word(), label, null, [new RuntimeTileLine(words, RuntimeLineTone.Warn)], null, title),
            CheckState.Unknown => RuntimePayloadBuilder.NeutralTile(node, NotKnown, words, title),
            _ => RuntimePayloadBuilder.NeutralTile(
                node,
                RuntimePayloadBuilder.NotConfirmed,
                "no web app that reports it passes",
                $"{node.Name}: the entry {check} is healthy, but no web app that reports it passes its own health check, so this page does not call it reachable."),
        };
    }

    /// <summary>
    /// The title of a dependency read from the detailed health check of the web apps that use it, written once for its
    /// reachable exit (<paramref name="verdict"/> "reachable, ") and its other readings (no verdict): who read it, when,
    /// that the browser does not call it, and the entry's own words (#1753).
    /// <para>
    /// Its words differ from the database's (<c>DatabaseReachedTitle</c>) on purpose, so do not merge the two:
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
