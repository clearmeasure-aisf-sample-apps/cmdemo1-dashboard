using System.Globalization;
using Dashboard.Health;

namespace Dashboard.Runtime;

/// <summary>
/// The runtime view's update from the monitor's current state: the same checks, serving decision and version
/// comparison the health view shows, mapped onto the diagram's elements by the manifest. A node of the manifest is
/// matched with a target of the monitor by its address (web app, Front Door endpoint), within the environment of the
/// same name; a node the monitor does not check is drawn neutral, with the reason in words. The database takes no call
/// from a browser: it is drawn reachable when the health check of a web app that uses it passes, or, where no web app
/// uses it, when the health check of a container app that uses it passes. The numbers on the
/// relationships are the web apps' own counts of the last minute (<see cref="TelemetrySnapshot"/>); a dash where a web
/// app reports none. A container app's arrow to the database carries no count: the page does not ask it for telemetry. A web app's tile also shows its process's vitals and, next to the numbers, their trend over the
/// last checks; where the topology has a link for a number or a name, the payload carries it. Where a web app
/// answers its detailed health check (<see cref="HealthDetail"/>), its tile has one mark per entry, and a dependency of
/// its deployable (a node of the manifest outside the subscription) takes its state from the entry the manifest names.
/// A deployment in flight (<see cref="DeploymentMark"/>) marks every node of its deployable, by the deployable the
/// manifest names for the node; and what the system's deployments file says about that deployable in words
/// (<see cref="DeploymentActivity.OfNode"/>) follows the node's own lines. A container app's box has the page's own
/// probe of it (<see cref="ContainerAppProbe"/>) and, under its address, what the pipeline's hourly health report last
/// found there (<see cref="HourlyCheckText"/>). A box the browser cannot ask (a resource, and the database or a static
/// site where nothing else tells) says what Resource Health last said of it (<see cref="ResourceHealthText"/>), in
/// neutral words.
/// </summary>
public static class RuntimePayloadBuilder
{
    public const string Healthy = "healthy";
    public const string Unhealthy = "unhealthy";
    public const string Unreachable = "unreachable";
    public const string Checking = "checking";
    public const string Neutral = "neutral";

    /// <summary>The number line's placeholder where no web app reports its calls.</summary>
    public const string NoNumber = "–";
    public const string CallsUnit = "calls" + PerMinute;

    /// <summary>The mark that says a count covers the last minute.</summary>
    private const string PerMinute = "/min";

    /// <summary>What the background SQL commands are (<see cref="TelemetrySnapshot.SqlBackground" />), said after their count.</summary>
    public const string BackgroundSql = "in the background (mostly the message bus polling the database)";

    /// <summary>The label of a neutral tile this page does not check.</summary>
    private const string NotProbed = "Not probed";

    /// <summary>The label of a neutral tile whose address is not known.</summary>
    private const string NoAddress = "No address";

    /// <summary>The muted line of a node tile whose clients are all probed for liveness only (<see cref="OnlyProbesLiveness"/>).</summary>
    private const string LivenessLine = "probe Liveness leaves it alone";

    // The rest of this page's tile-label vocabulary, one name per word (#1672): a word is one word here, so a typo
    // at a call site cannot silently split the page's vocabulary. "Not known" (the checks say nothing about it) and
    // "Not confirmed" (an entry speaks well of it, but nothing vouches for the speaker) are different words and keep
    // separate names. Three labels the vocabulary might have needed are not literals of this file at all: "Degraded"
    // is owned by HealthDetailText.DegradedWord and comes from the detailed health check's own words
    // (HealthDetailText.Label), "Not known" is owned by HealthDetailText (#2055) just like "Degraded" (#2430),
    // and "Available" from Resource Health (ResourceHealthText.Label), each named in its own file. The facts of a
    // tile's last check say the same silence, owned by ProbeDefaults.NoAnswer (#2455), beside the timeout form
    // ProbeDefaults.NoAnswerWithin. The lowercase words of a region mark (Region) and the state words at the JSON
    // boundary (RuntimeStateWords) are other vocabularies still, deliberately kept apart. The check-mark words a
// detailed health check's entry carries (MarkOf) now live on RuntimeStateWords too, beside the tile, edge and region
// words.

    /// <summary>The label of a neutral tile whose state the detailed health checks of the apps that use it do not tell: no entry of that name, no answer, or an entry that knows nothing. Owned by <see cref="Dashboard.Health.HealthDetailText.NotKnown" /> so this page and the health-check words cannot drift (#2055).</summary>
    private const string NotKnown = HealthDetailText.NotKnown;

    /// <summary>The label of a neutral tile that no passing health check confirms: the entry may be healthy while every app that reports it fails its own check, so neither side is called the cause.</summary>
    private const string NotConfirmed = "Not confirmed";

    /// <summary>The label of a neutral tile for an address the topology this page loaded does not name, so no check runs against it.</summary>
    private const string NotChecked = "Not checked";

    /// <summary>The label of the static site that serves this very dashboard.</summary>
    private const string ThisPage = "This page";

    /// <summary>The label of a tile a passing health check reached; the browser itself calls neither the database nor a dependency.</summary>
    private const string Reachable = "Reachable";

    /// <summary>The line of a checked node the deployable's serving decision sends traffic through; <see cref="RoleLine"/> says it with the node's role, <see cref="SingleNodeLine"/> bare.</summary>
    private const string ServesTraffic = "serves traffic";

    /// <summary>The line of a checked node the serving decision does not send traffic through, in its failed or unreachable state; the healthy-but-unrouted node says "ready, no traffic" instead. <see cref="RuntimeRegionMarks" /> reads it too, for the label of a region whose web apps are all in a failed or unreachable state and none serves.</summary>
    internal const string NotServing = "not serving";

    // The nouns naming which apps a tile waits for or was reached through (#1708): WaitingTile and PassedLine say the
    // same pair in two sentences, so each noun has one name here and a typo cannot split them. The database's
    // unconfirmed sentence names the same two sources in singular (#1790); its words keep their names here with the
    // sources too, and its call sites pass the names, never the words.

    /// <summary>The apps a web app's health check speaks for, as a tile's words name them.</summary>
    private const string WebApps = "web apps";

    /// <summary>The apps a container app's probe speaks for, as a tile's words name them.</summary>
    private const string ContainerApps = "container apps";

    /// <summary>The app a web app's health check speaks for, singular: the unconfirmed sentence's word, both for the app that uses the database and for the other possible cause of its failed check.</summary>
    private const string WebApp = "web app";

    /// <summary>The app a container app's probe speaks for, singular: the unconfirmed sentence's word for the app that uses the database.</summary>
    private const string ContainerApp = "container app";

    /// <summary>The app itself: the unconfirmed sentence's word for the other possible cause of a container app's failed check.</summary>
    private const string App = "app";

    /// <summary>How many marks of a detailed health check a tile's line holds; the entries that are not healthy come first.</summary>
    public const int MostMarks = 8;

    /// <summary>How many characters of a health check's own words fit the line of a dependency's tile.</summary>
    public const int DescriptionLength = 36;

    /// <summary>How many characters of a health check entry's name fit the line of a dependency's tile, where no description stands in for it.</summary>
    private const int CheckNameLength = 14;

    /// <summary>The mark between the parts of one tile line: the request rate, then ` · p95 40 ms`.</summary>
    internal const string PartSeparator = " · ";

    /// <summary>The mark between the app names a reachable title speaks: `app1, app2`.</summary>
    private const string NameSeparator = ", ";

    /// <summary>
    /// A monitor target as the payload reads it: its deployable, the target, the serving decision of the deployable,
    /// and whether that decision sends traffic through it. Internal so the edge marks (<see cref="RuntimeEdgeMarks"/>)
    /// share it with the tiles and the regions (#1829).
    /// </summary>
    /// <param name="Serves">True for a node the serving decision expects to serve: one node, or every healthy primary of a rotation.</param>
    internal sealed record Entry(DeployableStatus Deployable, TargetStatus Target, ServingAssessment Assessment, bool Serves);

    /// <summary>
    /// The runtime payload from the monitor's current state: the same checks, serving decision and version
    /// comparison the health view shows, mapped onto the diagram's elements by the manifest. The update is the
    /// monitor's state as one value (<see cref="RuntimeUpdate"/>).
    /// </summary>
    /// <param name="manifest">The environment's manifest.</param>
    /// <param name="update">The runtime view's update from the monitor's current state (<see cref="RuntimeUpdate"/>).</param>
    public static RuntimePayload Build(RuntimeManifest manifest, RuntimeUpdate update)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(update);
        ArgumentNullException.ThrowIfNull(update.Zone, "zone");
        var hourly = update.Now is null ? null : update.Delivery?.ContainerAppsOf(manifest.Environment);
        var ctx = new RuntimeTileContext(update.Zone, new HealthSource(update.Resources, update.Now, update.Zone), update.ContainerApps, hourly, update.Now, update.Page);
        var probed = Probes(manifest, update.ContainerApps);
        var entries = Index(update.Environment);
        var index = new RuntimeDiagramIndex<Entry>(manifest, node => Find(entries, node));
        var tiles = Tiles(ctx, manifest, index, probed, update);
        var reachable = ReachableRegions(manifest.Nodes, tiles);
        var regions = Regions(manifest.Regions, index, reachable);
        var edges = Edges(manifest.Edges, index, probed);
        return new RuntimePayload(tiles, regions, edges, Names(manifest));
    }

    /// <summary>
    /// The runtime view's update from the monitor's current state, as one value: the monitor's own sources (the
    /// delivery facts, the container apps' probes and Resource Health) read off <paramref name="monitor"/>, with
    /// the view's context - the environment, the dashboard's own address, the viewer's time zone and the moment of
    /// the update - and the deployment marks and activity lines the view asks the monitor for.
    /// </summary>
    /// <param name="monitor">The page's monitor: the same checks the health view shows.</param>
    /// <param name="environment">The monitor's environment of the same name; null when the topology has none.</param>
    /// <param name="page">The dashboard's own address: the static site that serves it is "this page".</param>
    /// <param name="zone">The viewer's time zone, for the tooltips.</param>
    /// <param name="now">The moment of the update, for the age of a report; null leaves the reports out.</param>
    /// <param name="deployments">What is marked as being deployed in the environment; null without the file.</param>
    /// <param name="activity">The activity lines of a deployable in the environment, by its name; null without the file.</param>
    public static RuntimeUpdate FromMonitor(
        DashboardMonitor monitor,
        EnvironmentStatus? environment,
        Uri page,
        TimeZoneInfo zone,
        DateTimeOffset now,
        IReadOnlyList<DeploymentMark>? deployments,
        Func<string, IReadOnlyList<ActivityLine>>? activity) =>
        new(environment, page, zone, deployments, activity, monitor.Delivery, now, monitor.ContainerAppStatusOf, monitor.ResourceHealth);

    /// <summary>
    /// One tile per node of the manifest that is no person: the node's own tile (<c>node.Kind</c> switch), with the
    /// mark of what is being deployed to its deployable and the deployable's activity in words (<see cref="Deploying"/>),
    /// and with where its name leads (<see cref="Named"/>).
    /// </summary>
    private static List<RuntimeTile> Tiles(
        RuntimeTileContext ctx,
        RuntimeManifest manifest,
        RuntimeDiagramIndex<Entry> index,
        Dictionary<string, ContainerAppStatus> probed,
        RuntimeUpdate update)
    {
        var environment = update.Environment;
        return manifest.Nodes
            .Where(node => node.Kind != RuntimeNodeKind.Person)
            .Select(node => Named(
                Deploying(
                    node.Kind switch
                    {
                        RuntimeNodeKind.Sql => DatabaseTile(ctx, node, Clients(index, node, RuntimeEdgeKind.Sql), ContainerSqlApps(index, node, probed), environment?.Info.Links),
                        RuntimeNodeKind.Dependency => DependencyTile(ctx, node, Clients(index, node, RuntimeEdgeKind.Dependency)),
                        RuntimeNodeKind.ContainerApp => ContainerAppTile(ctx, node),
                        RuntimeNodeKind.Resource => UnprobedNodeTile(ctx, node),
                        _ => Tile(ctx, node, index.Entry(node.Alias), environment),
                    },
                    node,
                    update.Deployments,
                    update.Activity),
                node))
            .ToList();
    }

    /// <summary>
    /// The regions whose database is reachable: a SQL node whose tile is healthy makes its region reachable, so the
    /// region's mark can say so.
    /// </summary>
    private static HashSet<string?> ReachableRegions(IReadOnlyList<RuntimeNode> nodes, List<RuntimeTile> tiles) =>
        nodes
            .Where(node => node.Kind == RuntimeNodeKind.Sql && tiles.Any(tile => tile.Alias == node.Alias && tile.State == Healthy))
            .Select(node => node.RegionAlias)
            .ToHashSet(StringComparer.Ordinal);

    /// <summary>The region marks, one per region of the manifest, each with the link its name leads to.</summary>
    private static List<RuntimeRegionMark> Regions(IReadOnlyList<RuntimeRegion> regions, RuntimeDiagramIndex<Entry> index, HashSet<string?> reachable) =>
        regions
            .Select(region => RuntimeRegionMarks.Region(region, index, reachable.Contains(region.Alias)) with { NameLink = RuntimeBoxLink.Of(region) })
            .ToList();

    /// <summary>The edge marks, one per relationship of the manifest.</summary>
    private static List<RuntimeEdgeMark> Edges(IReadOnlyList<RuntimeEdge> edges, RuntimeDiagramIndex<Entry> index, Dictionary<string, ContainerAppStatus> probed) =>
        [.. edges.Select(edge => RuntimeEdgeMarks.Edge(edge, index, probed))];

    /// <summary>
    /// The tile with where its node's name leads: the link of the topology where it has one (a web app, a Front Door
    /// endpoint, the database), and else the one the deployment wrote into the manifest (a static site, a node of an
    /// application with its own runtime).
    /// </summary>
    private static RuntimeTile Named(RuntimeTile tile, RuntimeNode node) =>
        tile.NameLink is not null ? tile : tile with { NameLink = RuntimeBoxLink.Of(node) };

    /// <summary>
    /// The boxes with a name and nothing else to update, each with its link: the frames that are no region, and the
    /// browser. Null when the manifest has a link for none (a diagram from before the links), so the payload is as
    /// it was.
    /// </summary>
    private static List<RuntimeName>? Names(RuntimeManifest manifest)
    {
        var names = new List<RuntimeName>();
        foreach (var node in manifest.Nodes.Where(node => node.Kind == RuntimeNodeKind.Person))
        {
            if (RuntimeBoxLink.Of(node) is { } link)
            {
                names.Add(new RuntimeName(node.Alias, link));
            }
        }

        foreach (var frame in manifest.Frames ?? [])
        {
            if (RuntimeBoxLink.Of(frame) is { } link)
            {
                names.Add(new RuntimeName(frame.Alias, link));
            }
        }

        return names.Count == 0 ? null : names;
    }

    /// <summary>
    /// The deployables the diagram draws a node of: those a deployment's mark is placed on, also where the topology
    /// does not list them (the dashboard's static site, a node an application recorded for itself).
    /// </summary>
    public static IReadOnlyList<string> Deployables(RuntimeManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        return [.. manifest.Nodes.Where(Deploys).Select(node => node.Deployable!).Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>
    /// True for a node a deployment of its deployable changes. A dependency is none: it is what the deployable calls,
    /// and the system does not deploy it.
    /// </summary>
    private static bool Deploys(RuntimeNode node) =>
        node.Deployable is not null && node.Kind is not (RuntimeNodeKind.Person or RuntimeNodeKind.Dependency);

    /// <summary>
    /// The tile with the mark of what is being deployed to its node's deployable, and with the deployable's activity
    /// in words. Both are found by the deployable the manifest names for the node, not by what the monitor checks, so
    /// a node the topology does not have carries them too. The first mark (the one a person has to act on, then what
    /// is executing) gives the dot its shape and its link; the title has every one. The activity lines are the
    /// tile's last: a slot from before them (a diagram an older deployment rendered) has no row for them, and the
    /// script draws as many lines as a slot holds, so such a diagram loses them and nothing else.
    /// </summary>
    private static RuntimeTile Deploying(
        RuntimeTile tile,
        RuntimeNode node,
        IReadOnlyList<DeploymentMark>? deployments,
        Func<string, IReadOnlyList<ActivityLine>>? activity)
    {
        if (!Deploys(node))
        {
            return tile;
        }

        var marks = deployments?.Where(mark => string.Equals(mark.Deployable, node.Deployable, StringComparison.OrdinalIgnoreCase)).ToList() ?? [];
        if (marks.Count > 0)
        {
            var title = DeploymentText.Titles(marks)!;
            tile = tile with
            {
                Title = $"{tile.Title}\n{title}",
                Deployment = new RuntimeDeployment(
                    DeploymentText.Shape(marks[0].State),
                    title,
                    RuntimeLink.To(marks[0].Url, $"{title}\n{DeploymentText.TaskTitle}")),
            };
        }

        var lines = activity?.Invoke(node.Deployable!) ?? [];
        if (lines.Count == 0)
        {
            return tile;
        }

        // What is in flight is in the title already, with the marks; a freeze and the last deployment are not.
        var more = lines.Where(line => !ActivityKind.IsInFlight(line.Kind) || marks.Count == 0).Select(line => line.Title).ToList();
        return tile with
        {
            Title = more.Count == 0 ? tile.Title : $"{tile.Title}\n{string.Join('\n', more)}",
            Lines = [.. tile.Lines, .. lines.Select(ActivityLineOf)],
        };
    }

    /// <summary>
    /// An activity line as a line of the tile: its tone is its kind, and its words are a link to the task in Octopus
    /// Deploy where the file gives the address.
    /// </summary>
    private static RuntimeTileLine ActivityLineOf(ActivityLine line) =>
        RuntimeTileLine.Of(line.Kind, [new RuntimeTextPart(line.Text, RuntimeLink.To(line.Url, $"{line.Title}\n{DeploymentText.TaskTitle}"))]);

    /// <summary>The state word of a health state, as the payload carries it, one arm per state so a new state fails the build.</summary>
    public static string StateOf(HealthState state) => TileStateOf(state).Word();

    /// <summary>The tile state of a health state, one arm per state so a new state fails the build.</summary>
    public static TileState TileStateOf(HealthState state) => state switch
    {
        HealthState.Healthy => TileState.Healthy,
        HealthState.Unhealthy => TileState.Unhealthy,
        HealthState.Unreachable => TileState.Unreachable,
        HealthState.Pending => TileState.Checking,
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, null),
    };

    private static List<Entry> Index(EnvironmentStatus? environment)
    {
        var entries = new List<Entry>();
        if (environment is null)
        {
            return entries;
        }

        foreach (var deployable in environment.Deployables)
        {
            var assessment = deployable.AssessServing(out IReadOnlyList<TargetStatus> serving);
            entries.AddRange(deployable.Targets.Select(target => new Entry(deployable, target, assessment, serving.Contains(target))));
        }

        return entries;
    }

    /// <summary>The entry of the monitor target the node is (<see cref="TargetMatch"/>); null for a node that is none.</summary>
    private static Entry? Find(List<Entry> entries, RuntimeNode node) =>
        TargetMatch.Of(node) is { } match ? entries.FirstOrDefault(entry => match.Matches(entry.Target)) : null;

    /// <summary>Resource Health as the tiles take it: what it said of the resources a box stands for.</summary>
    private sealed record HealthSource(ResourceHealthReport? Report, DateTimeOffset? Now, TimeZoneInfo Zone)
    {
        /// <summary>
        /// The tile of a box from Resource Health, neutral, with why nothing else tells first in its tooltip; null for a
        /// box without ids (a manifest from before them).
        /// </summary>
        public RuntimeTile? Tile(RuntimeNode node, string why)
        {
            if (ResourceHealthText.Of(node.Ids, Report, Now, Zone) is not { } words)
            {
                return null;
            }

            var title = why.Length > 0 ? $"{node.Name}: {why}\n{words.Title}" : $"{node.Name}\n{words.Title}";
            return new RuntimeTile(node.Alias, TileState.Neutral.Word(), words.Label, null, [new RuntimeTileLine(words.Line, words.Tone)], null, title);
        }
    }

    /// <summary>
    /// The shared context every tile helper reads from: the viewer's time zone, the Resource Health source, the page's
    /// container app probes, the hourly health reports, the moment of the update, and the dashboard's own address.
    /// Replaces the individual zone/health/probes/hourly/now/page parameters that were threaded through every helper.
    /// </summary>
    private sealed record RuntimeTileContext(
        TimeZoneInfo Zone,
        HealthSource Health,
        Func<ContainerAppTarget, ContainerAppStatus?>? Probes,
        IReadOnlyList<ContainerAppReports>? Hourly,
        DateTimeOffset? Now,
        Uri? Page);

    private static RuntimeTile Tile(RuntimeTileContext ctx, RuntimeNode node, Entry? entry, EnvironmentStatus? environment)
    {
        // The site that serves this page says so, also where the topology lists it as a node: it answers, or nobody
        // would be reading this.
        if (node.Kind == RuntimeNodeKind.StaticSite && node.Url is not null && ctx.Page is not null && RuntimeEdgeMarks.SameSite(node.Url, ctx.Page))
        {
            return NeutralTile(
                node,
                ThisPage,
                "serves this dashboard",
                $"{node.Name} ({node.Url.Host}) serves the page you are looking at.");
        }

        if (entry is not null)
        {
            return node.Kind == RuntimeNodeKind.FrontDoor ? FrontDoorTile(ctx, node, entry) : WebAppTile(ctx, node, entry, environment!);
        }

        return node.Kind switch
        {
            RuntimeNodeKind.StaticSite => UncheckedStaticSiteTile(ctx, node),
            RuntimeNodeKind.FrontDoor when node.Url is null => UndeployedFrontDoorTile(node),
            RuntimeNodeKind.WebApp or RuntimeNodeKind.FrontDoor => NotInTopologyTile(node),
            RuntimeNodeKind.Other when node.Url is { } url => OtherNodeTile(node, url),
            _ => UnprobedNodeTile(ctx, node),
        };
    }

    /// <summary>
    /// The static site of the environment that is not this page: what Resource Health said of it, or not probed with
    /// its host (or why it has none). One reason, said in the same words on both sides, with the host in brackets
    /// where the node has one.
    /// </summary>
    private static RuntimeTile UncheckedStaticSiteTile(RuntimeTileContext ctx, RuntimeNode node)
    {
        var why = $"the dashboard of this environment{(node.Url is null ? string.Empty : $" ({node.Url.Host})")}. This page does not check it.";
        return UnprobedUnder(ctx, node, why, node.Url is null ? "its address is not in this deployment" : node.Url.Host);
    }

    /// <summary>A Front Door endpoint the deployment found no address for: not deployed yet.</summary>
    private static RuntimeTile UndeployedFrontDoorTile(RuntimeNode node) =>
        NeutralTile(
            node,
            NoAddress,
            "endpoint not deployed yet",
            $"{node.Name}: the deployment found no such endpoint in the Front Door profile. Deploy the dashboard again once the environment has it.");

    /// <summary>A web app or Front Door endpoint whose address the loaded topology does not have: not checked.</summary>
    private static RuntimeTile NotInTopologyTile(RuntimeNode node) =>
        NeutralTile(
            node,
            NotChecked,
            "not in topology.json",
            $"{node.Name}: the topology this page loaded has no such address, so it is not checked. Reload the topology, or deploy the dashboard again.");

    /// <summary>A kind this page does not know, with an address: drawn with it, never probed.</summary>
    private static RuntimeTile OtherNodeTile(RuntimeNode node, Uri url) =>
        NotProbedTile(node, url.Host, $"{node.Name} ({url.Host}): the dashboard does not check it.");

    /// <summary>The container app a node is, as the page probes it; null for another node, and for one without an address.</summary>
    public static ContainerAppTarget? ContainerTarget(RuntimeNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.Kind == RuntimeNodeKind.ContainerApp && node.Url is { } url
            ? new ContainerAppTarget(url, node.Deployable is null ? null : node.HealthPath)
            : null;
    }

    /// <summary>What the page probes and reads for a diagram: its container apps, and Resource Health where a box shows it.</summary>
    public static RuntimeWatch Watch(RuntimeManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        return new RuntimeWatch(
            [.. manifest.Nodes.Select(ContainerTarget).OfType<ContainerAppTarget>().Distinct()],
            // Also where only the list of what is in no environment shows it.
            manifest.Nodes.Any(node => node.Ids is { Count: > 0 })
            || (manifest.Unplaced?.Any(entry => entry.Ids is { Count: > 0 }) ?? false));
    }

    /// <summary>The state word of a container app's probe, one arm per state so a new state fails the build: the
    /// colours of the other states, none of its own.</summary>
    public static string StateOf(ContainerAppState state) => TileStateOf(state).Word();

    /// <summary>The tile state of a container app's probe, one arm per state so a new state fails the build.</summary>
    public static TileState TileStateOf(ContainerAppState state) => state switch
    {
        ContainerAppState.Probing => TileState.Checking,
        ContainerAppState.Waking => TileState.Checking,
        ContainerAppState.Healthy => TileState.Healthy,
        ContainerAppState.Responding => TileState.Healthy,
        ContainerAppState.Unhealthy => TileState.Unhealthy,
        ContainerAppState.NotResponding => TileState.Unreachable,
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, null),
    };

    /// <summary>
    /// A container app: the page's own probe (<see cref="ContainerAppProbe"/>), once a minute while the page shows it,
    /// is its state; "Waking" is drawn as a check in progress. Under its address, where the delivery facts say what the
    /// pipeline's hourly health report found for an app <c>system.json</c> declares (the report asks no other), the
    /// result of the last two hours and when, or that there is none, and the counts of 24 hours and 7 days, in neutral
    /// words. An app without an address the browser can ask says what Resource Health said of it.
    /// </summary>
    private static RuntimeTile ContainerAppTile(RuntimeTileContext ctx, RuntimeNode node)
    {
        if (ContainerTarget(node) is not { } target)
        {
            const string Why = "a container app without a public address this page knows: the browser cannot ask it.";
            return HealthOrNeutral(ctx, node, Why, NoAddress, "no public address known");
        }

        var status = ctx.Probes?.Invoke(target) ?? ContainerAppStatus.NotYet;
        var lines = new List<RuntimeTileLine> { new(target.Url.Host, RuntimeLineTone.Muted) };
        var title = ContainerAppText.Title(node.Name, target, status, ctx.Zone);
        if (node.Deployable is not null && ctx.Hourly is not null && ctx.Now is { } moment)
        {
            var reports = ctx.Hourly.FirstOrDefault(entry => string.Equals(entry.Name, node.Deployable, StringComparison.OrdinalIgnoreCase));
            lines.Add(new RuntimeTileLine(HourlyCheckText.Result(reports, moment), HourlyCheckText.RecentResult(reports, moment) is null ? RuntimeLineTone.Muted : RuntimeLineTone.Plain));
            if (HourlyCheckText.Counts(reports) is { } counts)
            {
                lines.Add(new RuntimeTileLine(counts, RuntimeLineTone.Muted));
            }

            title = $"{title}\n{HourlyCheckText.Title(reports, moment, ctx.Zone)}";
        }

        return new RuntimeTile(node.Alias, StateOf(status.State), ContainerAppText.Label(status.State), ContainerAppText.Facts(status), lines, null, title);
    }

    /// <summary>What the page's probes last saw of each container app, by the node's alias.</summary>
    private static Dictionary<string, ContainerAppStatus> Probes(RuntimeManifest manifest, Func<ContainerAppTarget, ContainerAppStatus?>? probes)
    {
        var seen = new Dictionary<string, ContainerAppStatus>(StringComparer.Ordinal);
        if (probes is null)
        {
            return seen;
        }

        foreach (var node in manifest.Nodes)
        {
            if (ContainerTarget(node) is { } target && probes(target) is { } status)
            {
                seen[node.Alias] = status;
            }
        }

        return seen;
    }

    /// <summary>A container app with a SQL relationship to the database, and the probe of it when the page has one.</summary>
    private readonly record struct ContainerSqlApp(RuntimeNode App, ContainerAppStatus? Status);

    /// <summary>The container apps with a SQL relationship to the database. A web app's relationship is not one of these.</summary>
    private static List<ContainerSqlApp> ContainerSqlApps(RuntimeDiagramIndex<Entry> index, RuntimeNode database, Dictionary<string, ContainerAppStatus> probed) =>
        [.. new RuntimeClients(index.Manifest, database, RuntimeEdgeKind.Sql)
            .Of(index.ContainerApp)
            .Select(app => new ContainerSqlApp(app, probed.GetValueOrDefault(app.Alias)))];

    /// <summary>The checked web apps with a relationship of that kind to the node (the database, a dependency).</summary>
    private static List<Entry> Clients(RuntimeDiagramIndex<Entry> index, RuntimeNode node, RuntimeEdgeKind kind) =>
        [.. new RuntimeClients(index.Manifest, node, kind).Of(index.Entry)];

    /// <summary>True when every client that reports was probed for liveness only, so none of them read what the node answers.</summary>
    private static bool OnlyProbesLiveness(List<Entry> clients) =>
        clients.All(entry => entry.Target.Last is { Probe: ProbeKind.Liveness });

    /// <summary>
    /// Why a node whose clients are all probed for liveness only is not probed: what the Liveness probe does not do
    /// (<paramref name="cannot"/>) and what choosing Health check would show (<paramref name="toSee"/>).
    /// </summary>
    private static string LivenessWhy(string cannot, string toSee) =>
        $"the probe is Liveness, which does not {cannot}. Choose Health check to see {toSee}.";

    /// <summary>
    /// A dependency from the detailed health checks of the web apps that use it: the entry the manifest names says its
    /// state. Reachable when that entry is healthy on a web app that passes its health check; degraded or unhealthy as
    /// the entry says; and neutral, with the reason in words, whenever no web app tells (no entry named, no detailed
    /// health check, the probe Liveness, which reads none).
    /// </summary>
    private static RuntimeTile DependencyTile(RuntimeTileContext ctx, RuntimeNode node, List<Entry> clients)
    {
        if (clients.Count == 0)
        {
            return NotProbedTile(node, "no web app that uses it is checked", $"{node.Name}: this page checks no web app that uses it.");
        }

        if (node.HealthCheck is not { } check)
        {
            return NotProbedTile(
                node,
                "no health check names it",
                $"{node.Name}: the system names no entry of the web apps' detailed health check for it (dependencies[].healthCheck in system.json), so this page cannot tell its state.");
        }

        if (OnlyProbesLiveness(clients))
        {
            return NotProbedTile(
                node,
                LivenessLine,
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
                return WaitingTile(node, WebApps);
            }

            return clients.Any(entry => entry.Target.HealthDetail is not null)
                ? NeutralTile(
                    node,
                    NotKnown,
                    $"no health check entry {HealthDetailText.Brief(check, CheckNameLength)}",
                    $"{node.Name}: the detailed health check of the web apps that use it has no entry named {check}, so this page cannot tell its state.")
                : NeutralTile(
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
            var names = Names(passed.Select(reading => reading.Target.Name));
            var reachable = DependencyReadTitle(node, "reachable, ", names, target.Last!.CheckedAt, ctx.Zone, entry);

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
        var title = DependencyReadTitle(node, string.Empty, worst.Target.Name, worst.Target.Last?.CheckedAt ?? worst.Target.HealthDetail!.ReadAt, ctx.Zone, worst.Check);
        return worst.Check.State switch
        {
            CheckState.Unhealthy or CheckState.Degraded => new RuntimeTile(node.Alias, TileState.Unhealthy.Word(), label, null, [new RuntimeTileLine(words, RuntimeLineTone.Warn)], null, title),
            CheckState.Unknown => NeutralTile(node, NotKnown, words, title),
            _ => NeutralTile(
                node,
                NotConfirmed,
                "no web app that reports it passes",
                $"{node.Name}: the entry {check} is healthy, but no web app that reports it passes its own health check, so this page does not call it reachable."),
        };
    }

    /// <summary>
    /// The title of a dependency read from the detailed health check of the web apps that use it, written once for its
    /// reachable exit (<paramref name="verdict"/> "reachable, ") and its other readings (no verdict): who read it, when,
    /// that the browser does not call it, and the entry's own words (#1753).
    /// <para>
    /// Its words differ from the database's (<see cref="DatabaseReachedTitle"/>) on purpose, so do not merge the two:
    /// the database's says its health checks <em>connected to it</em> and names its kind ("The database takes no call
    /// from a browser"), because a passing check is the database answering a connection; a dependency's is only what
    /// one entry of a web app's detailed health check reports, so it says whose check told it and quotes that entry.
    /// </para>
    /// </summary>
    private static string DependencyReadTitle(RuntimeNode node, string verdict, string names, DateTimeOffset at, TimeZoneInfo zone, HealthCheckEntry entry) =>
        $"{node.Name}: {verdict}by the health check of {names} (last {TimeText.Clock(at, zone)}). The browser does not call it. {HealthDetailText.Title(entry)}";

    /// <summary>
    /// A node reached through the health checks of the apps that use it: healthy, labelled <see cref="Reachable"/>,
    /// with one line. The database's exits and the dependency's reachable exits all build it (#1749, #1753).
    /// </summary>
    private static RuntimeTile ReachableTile(RuntimeNode node, RuntimeTileLine line, string? facts, string title) =>
        new(node.Alias, TileState.Healthy.Word(), Reachable, facts, [line], null, title);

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
    /// diagram is open. Where nothing tells, what Resource Health said of it.
    /// </summary>
    private static RuntimeTile DatabaseTile(RuntimeTileContext ctx, RuntimeNode node, List<Entry> clients, List<ContainerSqlApp> containerApps, LinkSet? links) =>
        DatabaseTile(ctx, node, clients, containerApps) with { NameLink = RuntimeLink.To(links?[LinkSet.Database], LinkText.For(LinkSet.Database, node.Name)) };

    private static RuntimeTile DatabaseTile(RuntimeTileContext ctx, RuntimeNode node, List<Entry> clients, List<ContainerSqlApp> containerApps)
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
                PassedLine(reached.Count, reached[0].Label, WebApps),
                queries.Count == 0 ? null : PerMinuteRate(queries.Sum(telemetry => telemetry.SqlOfTraffic), "queries"),
                queries);
        }

        if (OnlyProbesLiveness(clients))
        {
            return UnprobedUnder(ctx, node, LivenessWhy("connect to the database", "whether it answers"), LivenessLine);
        }

        if (clients.Any(entry => entry.Target.State == HealthState.Pending))
        {
            return WaitingTile(node, WebApps);
        }

        return DatabaseUnconfirmed(node, WebApp, WebApp);
    }

    private static RuntimeTile NeutralTile(RuntimeNode node, string label, string line, string title) =>
        new(node.Alias, TileState.Neutral.Word(), label, null, line.Length > 0 ? [new RuntimeTileLine(line, RuntimeLineTone.Muted)] : [], null, title);

    /// <summary>A node this page does not check: neutral, labelled <see cref="NotProbed"/>.</summary>
    private static RuntimeTile NotProbedTile(RuntimeNode node, string line, string title) =>
        NeutralTile(node, NotProbed, line, title);

    /// <summary>
    /// What Resource Health said of a node, or else a neutral tile under <paramref name="label"/> with
    /// <paramref name="line"/>, titled with the node's name and <paramref name="why"/> - the reason this page has just
    /// worked out for not checking it (#1709).
    /// </summary>
    private static RuntimeTile HealthOrNeutral(RuntimeTileContext ctx, RuntimeNode node, string why, string label, string line) =>
        ctx.Health.Tile(node, why) ?? NeutralTile(node, label, line, $"{node.Name}: {why}");

    /// <summary>What Resource Health said of a node, or else not probed under <paramref name="why"/> (#1709).</summary>
    private static RuntimeTile UnprobedUnder(RuntimeTileContext ctx, RuntimeNode node, string why, string line) =>
        HealthOrNeutral(ctx, node, why, NotProbed, line);

    /// <summary>
    /// A node with nothing of its own to say: what Resource Health said of it, or not probed under its name. The
    /// reason-free case of <see cref="UnprobedUnder"/>, kept apart because its title is the bare name, with no reason.
    /// </summary>
    private static RuntimeTile UnprobedNodeTile(RuntimeTileContext ctx, RuntimeNode node) =>
        ctx.Health.Tile(node, string.Empty) ?? NotProbedTile(node, string.Empty, node.Name);

    /// <summary>A tile still waiting for the health checks of the apps that use the node; <paramref name="users"/> names those apps (<see cref="WebApps"/>, <see cref="ContainerApps"/>).</summary>
    private static RuntimeTile WaitingTile(RuntimeNode node, string users)
    {
        // The label is the dashboard's pending badge word, owned by HealthClassifier; the lowercase state word
        // "checking" is a different word, at the JSON boundary, from TileState.Checking.Word().
        return new(node.Alias, TileState.Checking.Word(), HealthClassifier.CheckingWord, null, [new RuntimeTileLine("waiting for the health checks", RuntimeLineTone.Muted)], null, $"{node.Name}: waiting for the health checks of the {users} that use it.");
    }

    /// <summary>No app this page checks uses the database.</summary>
    private static RuntimeTile DatabaseUnprobed(RuntimeTileContext ctx, RuntimeNode node)
    {
        const string Why = "the database takes no call from a browser, and this page checks no web app that uses it.";
        return UnprobedUnder(ctx, node, Why, "not probed from the browser");
    }

    /// <summary>
    /// The database no passing health check confirms: a failed check may be the app, not the database, so it is not
    /// called down. <paramref name="user"/> names the apps that use it (<see cref="WebApp"/>, <see cref="ContainerApp"/>);
    /// <paramref name="cause"/> names the other possible cause of a failed check (<see cref="WebApp"/>, <see cref="App"/>).
    /// </summary>
    private static RuntimeTile DatabaseUnconfirmed(RuntimeNode node, string user, string cause) =>
        NeutralTile(
            node,
            NotConfirmed,
            "no health check of its apps passes",
            $"{node.Name}: no {user} that uses it passes its health check, so this page cannot tell whether it answers: the database or the {cause} may be the cause.");

    /// <summary>
    /// The title of a reachable database, naming the apps whose health checks connected to it. Both the web apps'
    /// exit and the container apps' exit say it (<see cref="DatabaseTile"/>, <see cref="DatabaseFromContainerApps"/>),
    /// so it is written once here. <paramref name="queries"/> holds the web apps' telemetry snapshots (none on the
    /// container apps' exit); when an app tells its requests' queries from its background ones, the optional
    /// sentence of the web apps' queries per minute is appended after the first sentence's period (#1733).
    /// Its words differ from a dependency's (<see cref="DependencyReadTitle"/>) on purpose, so do not merge the two:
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
            ? string.Create(CultureInfo.InvariantCulture, $" Queries per minute, counted by the web apps: {queries.Sum(telemetry => telemetry.SqlOfTraffic)} while handling requests, {queries.Sum(telemetry => telemetry.SqlBackground ?? 0)} {BackgroundSql}.")
            : string.Empty;

    /// <summary>
    /// The tile of a database a health check of its apps reached: healthy under the <see cref="Reachable"/> label, one
    /// ok line, and the title naming the apps (<see cref="DatabaseReachedTitle"/>). Written once over the readings of
    /// the apps that use it (#1752): the names the title speaks and the latest of their health checks are read off
    /// <paramref name="reached"/>, and the words each client source contributes stay with it - <paramref name="line"/>
    /// is the source's <see cref="PassedLine"/>, and only the web apps have <paramref name="facts"/> (their queries
    /// per minute, <paramref name="queries"/>).
    /// </summary>
    private static RuntimeTile DatabaseReachedTile(RuntimeTileContext ctx, RuntimeNode node, IReadOnlyList<Reached> reached, string line, string? facts, IReadOnlyList<TelemetrySnapshot> queries)
    {
        var names = Names(reached.Select(app => app.Name));
        var latest = reached.Max(app => app.CheckedAt);
        return ReachableTile(node, new RuntimeTileLine(line, RuntimeLineTone.Ok), facts, DatabaseReachedTitle(node, names, latest, ctx.Zone, queries));
    }

    /// <summary>
    /// The database from the container apps that use it. A healthy health-path probe connected to it. An app that has
    /// not been asked yet, or is still waking, leaves the database waiting. An answer that is not a health check
    /// (Liveness, or an app that refuses this page's origin) leaves it alone. A failed check does not call the
    /// database down: the app itself may be the cause.
    /// </summary>
    private static RuntimeTile DatabaseFromContainerApps(RuntimeTileContext ctx, RuntimeNode node, List<ContainerSqlApp> apps)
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
            return WaitingTile(node, ContainerApps);
        }

        if (apps.All(app => app.Status!.State == ContainerAppState.Responding))
        {
            var who = Plural.Noun(apps.Count, "the container app that uses it", "the container apps that use it");
            var why = $"{who} answered without a health check (the probe was Liveness, or the app does not allow this page's origin), so this page cannot tell whether the database answers.";
            return UnprobedUnder(ctx, node, why, "health check not read");
        }

        return DatabaseUnconfirmed(node, ContainerApp, App);
    }

    /// <summary>
    /// The line of a database a health check of its apps reached: one app is named, more than one are counted.
    /// </summary>
    private static string PassedLine(int count, string name, string apps) =>
        Plural.Noun(count, $"health check of {name} passed", string.Create(CultureInfo.InvariantCulture, $"health checks of {count} {apps} passed"));

    /// <summary>
    /// The list of app names that the reachable titles (<see cref="DependencyReadTitle"/>, <see cref="DatabaseReachedTitle"/>) speak,
    /// joined with <see cref="NameSeparator"/>.
    /// </summary>
    private static string Names(IEnumerable<string> names) => string.Join(NameSeparator, names);

    private static RuntimeTile WebAppTile(RuntimeTileContext ctx, RuntimeNode node, Entry entry, EnvironmentStatus environment)
    {
        var target = entry.Target;
        var lines = new List<RuntimeTileLine> { VersionLine(target, entry.Deployable) };
        if (PinnedLine(environment.AssessVersions(entry.Deployable), target) is { } pinned)
        {
            lines.Add(pinned);
        }

        if (target.Telemetry is { } telemetry)
        {
            lines.AddRange(TelemetryLines(node, target, telemetry));
        }

        lines.Add(entry.Assessment.OnlyNode is null ? RoleLine(target, entry.Serves) : SingleNodeLine(target, entry.Serves));

        // Last, so a diagram from before this line (a slot of seven lines) loses it and nothing else.
        if (target.HealthDetail is { } detail)
        {
            lines.Add(ChecksLine(detail));
        }

        return Checked(ctx, node, target, lines, HealthDetailText.Failed(target.HealthDetail)) with
        {
            Link = RuntimeTargetLink.To(target, LinkSet.LiveMetrics, node.Name),
            NameLink = RuntimeTargetLink.To(target, LinkSet.Portal, node.Name),
        };
    }

    /// <summary>
    /// What the node's health check found, as one line: a mark per entry (those that are not healthy first when there
    /// are more than the line holds) and the summary in words.
    /// </summary>
    private static RuntimeTileLine ChecksLine(HealthDetail detail)
    {
        var failing = detail.NotHealthy;
        var shown = detail.Entries.Count <= MostMarks
            ? detail.Entries
            : [.. failing.Concat(detail.Entries.Where(entry => entry.IsHealthy)).Take(MostMarks)];
        return new RuntimeTileLine(
            HealthDetailText.Summary(detail),
            failing.Count > 0 ? RuntimeLineTone.Warn : RuntimeLineTone.Plain,
            Marks: [.. shown.Select(entry => new RuntimeCheckMark(MarkOf(entry.State), HealthDetailText.Title(entry)))]);
    }

    /// <summary>The state word of a mark, as the payload carries it: <see cref="Healthy"/> and the check-mark words of <see cref="RuntimeStateWords"/> (<see cref="RuntimeStateWords.Degraded"/>, <see cref="RuntimeStateWords.Failed"/>, <see cref="RuntimeStateWords.Unknown"/>).</summary>
    public static string MarkOf(CheckState state) => state switch
    {
        CheckState.Healthy => Healthy,
        CheckState.Degraded => RuntimeStateWords.Degraded,
        CheckState.Unhealthy => RuntimeStateWords.Failed,
        _ => RuntimeStateWords.Unknown,
    };

    /// <summary>
    /// A node's role and whether the deployable's traffic goes through it. A node that names no role is not primary
    /// (<see cref="NodeRole.IsPrimary"/> of null is false), so it is said as the <see cref="NodeInfo.StandbyRole"/>.
    /// </summary>
    private static RuntimeTileLine RoleLine(TargetStatus target, bool serves)
    {
        var role = target.Role ?? NodeInfo.StandbyRole;
        return serves
            ? new RuntimeTileLine($"{role}: {ServesTraffic}", RuntimeLineTone.Serving)
            : target.State switch
            {
                HealthState.Healthy => new RuntimeTileLine($"{role}: ready, no traffic", RuntimeLineTone.Muted),
                HealthState.Pending => new RuntimeTileLine(role, RuntimeLineTone.Muted),
                _ => new RuntimeTileLine($"{role}: {NotServing}", RuntimeLineTone.Plain),
            };
    }

    /// <summary>
    /// The same line for the only node of a deployable without a Front Door endpoint: no role, since nothing stands by.
    /// </summary>
    private static RuntimeTileLine SingleNodeLine(TargetStatus target, bool serves) =>
        serves ? new RuntimeTileLine(ServesTraffic, RuntimeLineTone.Serving)
        : target.State == HealthState.Pending ? new RuntimeTileLine(Checking, RuntimeLineTone.Muted)
        : new RuntimeTileLine(NotServing, RuntimeLineTone.Plain);

    /// <summary>A count of the last minute with its noun and the <see cref="PerMinute" /> mark, as in "120 req" per minute.</summary>
    private static string PerMinuteRate(int count, string noun) =>
        string.Create(CultureInfo.InvariantCulture, $"{count} {noun}{PerMinute}");

    /// <summary>
    /// A web app's own numbers: its traffic of the last minute with the trend of the requests, what failed, and its
    /// process's vitals (an app that reports none gets the first two lines only).
    /// </summary>
    private static IEnumerable<RuntimeTileLine> TelemetryLines(RuntimeNode node, TargetStatus target, TelemetrySnapshot telemetry)
    {
        var requests = PerMinuteRate(telemetry.Requests, "req");
        var traffic = new List<RuntimeTextPart> { new(requests, RuntimeTargetLink.To(target, LinkSet.Performance, node.Name)) };
        if (telemetry.P95Ms is { } p95)
        {
            traffic.Add(new RuntimeTextPart(PartSeparator + HistoryText.Percentile95(p95)));
        }

        yield return RuntimeTileLine.Of(RuntimeLineTone.Plain, traffic, RuntimeTrend.Of(Trends.Requests(target)));

        var vitals = telemetry.Process;
        var failed = new List<RuntimeTextPart> { new(Errors(telemetry.Errors), RuntimeTargetLink.To(target, LinkSet.Failures, node.Name)) };
        if (vitals?.ExceptionsPerMinute is { } exceptions)
        {
            failed.Add(new RuntimeTextPart(PartSeparator + PerMinuteRate(exceptions, "exceptions")));
        }

        yield return RuntimeTileLine.Of(telemetry.Errors > 0 || vitals?.ExceptionsPerMinute > 0 ? RuntimeLineTone.Warn : RuntimeLineTone.Plain, failed);

        if (vitals is null)
        {
            yield break;
        }

        var process = new List<string>();
        if (vitals.CpuPercent is { } cpu)
        {
            process.Add($"CPU {VitalsText.Cpu(cpu)}");
        }

        if ((vitals.WorkingSetMb ?? vitals.GcHeapMb) is { } memory)
        {
            process.Add(VitalsText.Memory(memory));
        }

        if (vitals.InFlight is { } inFlight)
        {
            process.Add(string.Create(CultureInfo.InvariantCulture, $"{inFlight} in flight"));
        }

        if (process.Count > 0)
        {
            yield return new RuntimeTileLine(string.Join(PartSeparator, process), RuntimeLineTone.Plain, null, RuntimeTrend.Of(Trends.Cpu(target)));
        }

        if (vitals.UptimeSeconds is { } uptime)
        {
            // A process that started within the last minutes is worth a second look: a deployment, a crash, a scale-in.
            yield return new RuntimeTileLine(VitalsText.Uptime(uptime), vitals.RestartedRecently ? RuntimeLineTone.Warn : RuntimeLineTone.Muted);
        }
    }

    private static string Errors(int errors) => Plural.Of(errors, "error");

    private static RuntimeTile FrontDoorTile(RuntimeTileContext ctx, RuntimeNode node, Entry entry)
    {
        var assessment = entry.Assessment;
        var lines = new List<RuntimeTileLine> { VersionLine(entry.Target, null) };
        lines.Add(assessment.State switch
        {
            ServingState.Primary when assessment.Rotation is { } rotation => new RuntimeTileLine(
                assessment.Serving.Count == rotation.Count
                    ? string.Create(CultureInfo.InvariantCulture, $"rotates over {rotation.Count} regions")
                    : string.Create(CultureInfo.InvariantCulture, $"rotates over {assessment.Serving.Count} of {rotation.Count} regions"),
                RuntimeLineTone.Plain),
            ServingState.Primary => new RuntimeTileLine($"routes to {assessment.Expected!.Label} (priority 1)", RuntimeLineTone.Plain),
            ServingState.FailedOver => new RuntimeTileLine($"routes to {assessment.Expected!.Label} (failed over)", RuntimeLineTone.Serving),
            ServingState.Down => new RuntimeTileLine("no healthy origin", RuntimeLineTone.Plain),
            ServingState.NoNodes => new RuntimeTileLine("no origins in the topology", RuntimeLineTone.Muted),
            _ => new RuntimeTileLine("origins being checked", RuntimeLineTone.Muted),
        });
        lines.Add(assessment.FrontDoor switch
        {
            FrontDoorAgreement.Agrees => new RuntimeTileLine("agrees with the web apps", RuntimeLineTone.Ok),
            FrontDoorAgreement.Disagrees => new RuntimeTileLine("disagrees with the web apps", RuntimeLineTone.Warn),
            _ => new RuntimeTileLine("being compared with the web apps", RuntimeLineTone.Muted),
        });
        return Checked(ctx, node, entry.Target, lines, assessment.FrontDoorText) with
        {
            NameLink = RuntimeTargetLink.To(entry.Target, LinkSet.FrontDoor, entry.Deployable.Info.Name),
        };
    }

    private static RuntimeTile Checked(RuntimeTileContext ctx, RuntimeNode node, TargetStatus target, List<RuntimeTileLine> lines, string? note = null)
    {
        var last = target.Last;
        var facts = last switch
        {
            null => "not checked yet",
            { StatusCode: null } => ProbeDefaults.NoAnswer,
            _ => HistoryText.ResultFacts(last, PartSeparator),
        };
        var title = new List<string> { $"{node.Name}: {HealthClassifier.Label(target.State)}", target.Url.AbsoluteUri };
        if (last is not null)
        {
            title.Add($"Last check {TimeText.Clock(last.CheckedAt, ctx.Zone)}{(last.Detail is { } detail ? $": {detail}" : string.Empty)}");
        }

        title.Add(HistoryText.Describe(target.History));
        if (note is not null)
        {
            title.Add(note);
        }

        return new RuntimeTile(
            node.Alias,
            StateOf(target.State),
            HealthClassifier.Label(target.State),
            facts,
            lines,
            [.. target.History.Select(result => StateOf(result.State))],
            string.Join('\n', title));
    }

    /// <summary>
    /// The version a node runs. A web app's version leads to its release in Octopus Deploy, or else to the commit its
    /// build names for that version; a Front Door endpoint (no deployable given) answers with the version of whichever
    /// node served, so its version is no link.
    /// </summary>
    private static RuntimeTileLine VersionLine(TargetStatus target, DeployableStatus? deployable)
    {
        if (target.Version is not { } version)
        {
            return new RuntimeTileLine("version not known", RuntimeLineTone.Muted);
        }

        return RuntimeTileLine.Of(RuntimeLineTone.Strong, [new RuntimeTextPart("version "), new RuntimeTextPart(version, deployable is null ? null : VersionLink(deployable, version))]);
    }

    /// <summary>Where a version leads: the release in Octopus Deploy, or else the commit of the build with that version.</summary>
    public static RuntimeLink? VersionLink(DeployableStatus deployable, string version)
    {
        ArgumentNullException.ThrowIfNull(deployable);
        if (LinkText.Release(deployable.Info.ProjectUrl, version) is { } release)
        {
            return RuntimeLink.To(release, LinkText.ReleaseTitle(deployable.Info.Name, version));
        }

        return deployable.Build is { CommitUrl: { } commit, Commit: { } sha } build && string.Equals(build.Version, version, StringComparison.OrdinalIgnoreCase)
            ? RuntimeLink.To(commit, LinkText.CommitTitle(sha))
            : null;
    }

    /// <summary>This node's part of the comparison with the version pinned in Git; null when nothing is pinned for the environment.</summary>
    private static RuntimeTileLine? PinnedLine(VersionAssessment? versions, TargetStatus target)
    {
        if (versions is null)
        {
            return null;
        }

        var label = target.Label;
        bool Has(IReadOnlyList<NodeVersion> nodes) => nodes.Any(node => node.Label == label);
        return versions.State switch
        {
            VersionState.Pending => new RuntimeTileLine("reading the pinned version", RuntimeLineTone.Unknown),
            VersionState.NotDeployed => new RuntimeTileLine("no pinned version", RuntimeLineTone.Unknown),
            VersionState.PinnedUnknown => new RuntimeTileLine("pinned version not known", RuntimeLineTone.Unknown),
            _ when Has(versions.Differing) => new RuntimeTileLine($"differs from pinned {versions.Pinned}", RuntimeLineTone.Differs),
            _ when Has(versions.Matching) => new RuntimeTileLine($"pinned {versions.Pinned}: in sync", RuntimeLineTone.InSync),
            _ => new RuntimeTileLine($"pinned {versions.Pinned}: not compared", RuntimeLineTone.Unknown),
        };
    }

    /// <summary>
    /// The runtime view's update from the monitor's current state, as one value: the environment, the dashboard's
    /// own address and the viewer's time zone, the moment of the update, and the sources the monitor keeps
    /// (<see cref="Build(RuntimeManifest, RuntimeUpdate)"/>).
    /// </summary>
    /// <param name="Environment">The monitor's environment of the same name; null when the topology has none.</param>
    /// <param name="Page">The dashboard's own address: the static site that serves it is "this page".</param>
    /// <param name="Zone">The viewer's time zone, for the tooltips.</param>
    /// <param name="Deployments">What is marked as being deployed in the environment, with <see cref="Deployables"/> as the deployables a mark may belong to; null without the file.</param>
    /// <param name="Activity">The activity lines of a deployable in the environment (<see cref="DeploymentActivity.OfNode"/>) by its name; null without the file.</param>
    /// <param name="Delivery">The delivery facts, with what the hourly health reports found for each container app; null without the file.</param>
    /// <param name="Now">The moment of the update, for the age of a report; null leaves the reports out.</param>
    /// <param name="ContainerApps">What the page's probes saw of a container app; null before any probe.</param>
    /// <param name="Resources">What Resource Health said of the system's resources; null without it.</param>
    public sealed record RuntimeUpdate(
        EnvironmentStatus? Environment,
        Uri? Page,
        TimeZoneInfo Zone,
        IReadOnlyList<DeploymentMark>? Deployments = null,
        Func<string, IReadOnlyList<ActivityLine>>? Activity = null,
        DeliveryReport? Delivery = null,
        DateTimeOffset? Now = null,
        Func<ContainerAppTarget, ContainerAppStatus?>? ContainerApps = null,
        ResourceHealthReport? Resources = null);
}
