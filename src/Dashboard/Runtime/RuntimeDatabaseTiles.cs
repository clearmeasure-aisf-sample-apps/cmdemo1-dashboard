using System.Globalization;
using Dashboard.Health;

namespace Dashboard.Runtime;

/// <summary>
/// The tile of the database: it takes no call from a browser, so the health checks of the apps that connect to it
/// say its state (#2555, slice 2 of #2526). It shares the clients, liveness and reachable helpers with
/// <see cref="RuntimeDependencyTiles"/>. It takes the shared tile vocabulary from <see cref="RuntimeTileShared"/>
/// and the shared types from <see cref="RuntimePayloadBuilder"/>.
/// </summary>
internal static class RuntimeDatabaseTiles
{
    // The unconfirmed sentence names the two client sources in singular (#1790), beside the plural noun of the
    // container apps (#1708); the web apps' plural noun is shared with the dependency tiles and stays on the builder.

    /// <summary>The apps a container app's probe speaks for, as a tile's words name them.</summary>
    private const string ContainerApps = "container apps";

    /// <summary>The app a web app's health check speaks for, singular: the unconfirmed sentence's word, both for the app that uses the database and for the other possible cause of its failed check.</summary>
    private const string WebApp = "web app";

    /// <summary>The app a container app's probe speaks for, singular: the unconfirmed sentence's word for the app that uses the database.</summary>
    private const string ContainerApp = "container app";

    /// <summary>The app itself: the unconfirmed sentence's word for the other possible cause of a container app's failed check.</summary>
    private const string App = "app";

    /// <summary>The muted line of a database no app this page checks uses: nothing the browser asks reaches it.</summary>
    private const string NotProbedLine = "not probed from the browser";

    /// <summary>The title of a database no app this page checks uses: the browser cannot call it, and no checked web app speaks for it.</summary>
    private const string NotProbedWhy = "the database takes no call from a browser, and this page checks no web app that uses it.";

    /// <summary>The muted line of a database no passing health check confirms: a failed check may be the app, so it does not say down.</summary>
    private const string NoCheckPassesLine = "no health check of its apps passes";

    /// <summary>The muted line of a database whose container apps answered without a health check: the answer says nothing of the database.</summary>
    private const string CheckNotReadLine = "health check not read";

    /// <summary>The one container app that answered without a health check, as the title's subject names it.</summary>
    private const string ContainerAppUser = "the container app that uses it";

    /// <summary>The several container apps that answered without a health check, as the title's subject names them.</summary>
    private const string ContainerAppsUser = "the container apps that use it";

    /// <summary>The noun of the web apps' per-minute rate of the database's queries; only the database tiles count queries.</summary>
    private const string QueriesNoun = "queries";

    /// <summary>What a web app's health check would do that a liveness probe does not: the database's own words, not a dependency's (#1753).</summary>
    private const string ConnectWhat = "connect to the database";

    /// <summary>What that connection would tell of the database, which a liveness probe leaves unsaid.</summary>
    private const string ConnectTells = "whether it answers";

    /// <summary>A container app with a SQL relationship to the database, and the probe of it when the page has one.</summary>
    private readonly record struct ContainerSqlApp(RuntimeNode App, ContainerAppStatus? Status);

    /// <summary>
    /// One reading of an app that uses the database, as either client source projects it (#1752): what the title
    /// names it, what the tile's line calls it (a web app's label - its region or its name - and a container app's
    /// name), and when its health check last found the database healthy.
    /// </summary>
    private readonly record struct Reached(string Name, string Label, DateTimeOffset CheckedAt);

    /// <summary>
    /// The database from the health checks of the apps that connect to it: one that passes says the database answered.
    /// One that fails does not say it did not, since the app itself may be the cause; the liveness probe leaves the
    /// database alone. A web app's check is the one the health view reads. Where no web app uses the database, a
    /// container app's own probe does: its health path queries the database, and the page asks that path while the
    /// diagram is open. Where nothing tells, what Resource Health said of it. Its name leads to the topology's link.
    /// </summary>
    internal static RuntimeTile Tile(
        RuntimePayloadBuilder.RuntimeTileContext ctx,
        RuntimeNode node,
        RuntimeDiagramIndex<RuntimePayloadBuilder.Entry> index,
        Dictionary<string, ContainerAppStatus> probed,
        LinkSet? links) =>
        Tile(ctx, node, RuntimeDependencyTiles.Clients(index, node, RuntimeEdgeKind.Sql), ContainerSqlApps(index, node, probed))
            with
        { NameLink = RuntimeLink.To(links?[LinkSet.Database], LinkText.For(LinkSet.Database, node.Name)) };

    /// <summary>The container apps with a SQL relationship to the database. A web app's relationship is not one of these.</summary>
    private static List<ContainerSqlApp> ContainerSqlApps(RuntimeDiagramIndex<RuntimePayloadBuilder.Entry> index, RuntimeNode database, Dictionary<string, ContainerAppStatus> probed) =>
        [.. new RuntimeClients(index.Manifest, database, RuntimeEdgeKind.Sql)
            .Of(index.ContainerApp)
            .Select(app => new ContainerSqlApp(app, probed.GetValueOrDefault(app.Alias)))];

    private static RuntimeTile Tile(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node, List<RuntimePayloadBuilder.Entry> clients, List<ContainerSqlApp> containerApps)
    {
        if (clients.Count == 0)
        {
            return containerApps.Count == 0
                ? DatabaseUnprobed(ctx, node)
                : DatabaseFromContainerApps(ctx, node, containerApps);
        }

        var reached = clients
            .Where(entry => entry.Target.Last is { State: HealthState.Healthy, Probe: ProbeKind.Health })
            .Select(entry => new Reached(entry.Target.Name, entry.Target.Label, entry.Target.Last!.CheckedAt))
            .ToList();
        if (reached.Count > 0)
        {
            var queries = clients.Select(entry => entry.Target.Telemetry).OfType<TelemetrySnapshot>().ToList();
            return DatabaseReachedTile(
                ctx,
                node,
                reached,
                PassedLine(reached.Count, reached[0].Label, RuntimeTileShared.WebApps),
                queries.Count == 0 ? null : RuntimeWebAppTiles.PerMinuteRate(queries.Sum(telemetry => telemetry.SqlOfTraffic), QueriesNoun),
                queries);
        }

        if (RuntimeDependencyTiles.OnlyProbesLiveness(clients))
        {
            return RuntimeTileShared.UnprobedUnder(ctx, node, RuntimeDependencyTiles.LivenessWhy(ConnectWhat, ConnectTells), RuntimeTileShared.LivenessLine);
        }

        if (clients.Any(entry => entry.Target.State == HealthState.Pending))
        {
            return RuntimeTileShared.WaitingTile(node, RuntimeTileShared.WebApps);
        }

        return DatabaseUnconfirmed(node, WebApp, WebApp);
    }

    /// <summary>No app this page checks uses the database.</summary>
    private static RuntimeTile DatabaseUnprobed(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node) =>
        RuntimeTileShared.UnprobedUnder(ctx, node, NotProbedWhy, NotProbedLine);

    /// <summary>
    /// The database no passing health check confirms: a failed check may be the app, not the database, so it is not
    /// called down. <paramref name="user"/> names the apps that use it (<see cref="WebApp"/>, <see cref="ContainerApp"/>);
    /// <paramref name="cause"/> names the other possible cause of a failed check (<see cref="WebApp"/>, <see cref="App"/>).
    /// </summary>
    private static RuntimeTile DatabaseUnconfirmed(RuntimeNode node, string user, string cause) =>
        RuntimeTileShared.NeutralTile(
            node,
            RuntimeTileShared.NotConfirmed,
            NoCheckPassesLine,
            $"{node.Name}: no {user} that uses it passes its health check, so this page cannot tell whether it answers: the database or the {cause} may be the cause.");

    /// <summary>
    /// The title of a reachable database, naming the apps whose health checks connected to it. Both the web apps'
    /// exit and the container apps' exit say it (<c>Tile</c>, <see cref="DatabaseFromContainerApps"/>), so it is written once here. <paramref name="queries"/> holds the web
    /// apps' telemetry snapshots (none on the container apps' exit); when an app tells its requests' queries from its
    /// background ones, the optional sentence of the web apps' queries per minute is appended after the first
    /// sentence's period (#1733).
    /// Its words differ from a dependency's (<c>RuntimeDependencyTiles.ReadTitle</c>) on purpose, so do not merge the two:
    /// a passing check here is the database answering a connection, so it says "connected to it" (#1753).
    /// </summary>
    private static string DatabaseReachedTitle(RuntimeNode node, string names, DateTimeOffset latest, TimeZoneInfo zone, IReadOnlyList<TelemetrySnapshot> queries) =>
        $"{node.Name}: reachable. The database takes no call from a browser; the health check of {names} connected to it (last {TimeText.Clock(latest, zone)})."
        + QueriesSentence(queries);

    /// <summary>
    /// The reachable database title's optional sentence of the web apps' queries per minute, said when a web app
    /// tells its requests' queries from its background ones: it stands after the first sentence's period and owns
    /// its own leading space and full stop, so no caller can run it into that period (#1754).
    /// </summary>
    private static string QueriesSentence(IReadOnlyList<TelemetrySnapshot> queries) =>
        queries.Any(telemetry => telemetry.SplitsSql)
            ? string.Create(CultureInfo.InvariantCulture, $" Queries per minute, counted by the web apps: {queries.Sum(telemetry => telemetry.SqlOfTraffic)} while handling requests, {queries.Sum(telemetry => telemetry.SqlBackground ?? 0)} {RuntimeTileShared.BackgroundSql}.")
            : string.Empty;

    /// <summary>
    /// The tile of a database a health check of its apps reached: healthy under the <c>Reachable</c> label, one
    /// ok line, and the title naming the apps (<see cref="DatabaseReachedTitle"/>). Written once over the readings of
    /// the apps that use it (#1752): the names the title speaks and the latest of their health checks are read off
    /// <paramref name="reached"/>, and the words each client source contributes stay with it - <paramref name="line"/>
    /// is the source's <see cref="PassedLine"/>, and only the web apps have <paramref name="facts"/> (their queries
    /// per minute, <paramref name="queries"/>).
    /// </summary>
    private static RuntimeTile DatabaseReachedTile(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node, IReadOnlyList<Reached> reached, string line, string? facts, IReadOnlyList<TelemetrySnapshot> queries)
    {
        var names = RuntimeTileShared.Names(reached.Select(app => app.Name));
        var latest = reached.Max(app => app.CheckedAt);
        return RuntimeDependencyTiles.ReachableTile(node, new RuntimeTileLine(line, RuntimeLineTone.Ok), facts, DatabaseReachedTitle(node, names, latest, ctx.Zone, queries));
    }

    /// <summary>
    /// The database from the container apps that use it. A healthy health-path probe connected to it. An app that has
    /// not been asked yet, or is still waking, leaves the database waiting. An answer that is not a health check
    /// (Liveness, or an app that refuses this page's origin) leaves it alone. A failed check does not call the
    /// database down: the app itself may be the cause.
    /// </summary>
    private static RuntimeTile DatabaseFromContainerApps(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node, List<ContainerSqlApp> apps)
    {
        var reached = apps
            .Where(app => app.Status is { State: ContainerAppState.Healthy, Last: not null })
            .Select(app => new Reached(app.App.Name, app.App.Name, app.Status!.Last!.CheckedAt))
            .ToList();
        if (reached.Count > 0)
        {
            return DatabaseReachedTile(ctx, node, reached, PassedLine(reached.Count, reached[0].Label, ContainerApps), null, []);
        }

        if (apps.Any(app => app.Status is null or { State: ContainerAppState.Probing or ContainerAppState.Waking }))
        {
            return RuntimeTileShared.WaitingTile(node, ContainerApps);
        }

        if (apps.All(app => app.Status!.State == ContainerAppState.Responding))
        {
            var who = Plural.Noun(apps.Count, ContainerAppUser, ContainerAppsUser);
            var why = $"{who} answered without a health check (the probe was Liveness, or the app does not allow this page's origin), so this page cannot tell whether the database answers.";
            return RuntimeTileShared.UnprobedUnder(ctx, node, why, CheckNotReadLine);
        }

        return DatabaseUnconfirmed(node, ContainerApp, App);
    }

    /// <summary>
    /// The line of a database a health check of its apps reached: one app is named, more than one are counted.
    /// </summary>
    private static string PassedLine(int count, string name, string apps) =>
        Plural.Noun(count, $"health check of {name} passed", string.Create(CultureInfo.InvariantCulture, $"health checks of {count} {apps} passed"));
}
