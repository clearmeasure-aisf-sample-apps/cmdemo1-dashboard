using Dashboard.Cluster;
using Dashboard.Work;

namespace Dashboard.Health;

/// <summary>The state of every endpoint of a topology, and the action that checks them all.</summary>
public sealed class DashboardMonitor
{
    /// <summary>
    /// The cadence of the round: how often the delivery facts are read, and the work items, the cost and Resource
    /// Health beside them - the files sit beside the delivery file, they change with a deployment, and GitHub caches
    /// the file for minutes.
    /// </summary>
    public static readonly TimeSpan DeliveryInterval = TimeSpan.FromMinutes(5);

    /// <summary>
    /// How often the deployments in flight are read: the file is small, and GitHub may serve it a few minutes old, so
    /// more often gains nothing.
    /// </summary>
    public static readonly TimeSpan DeploymentsInterval = TimeSpan.FromSeconds(60);

    /// <summary>How long the page waits before it asks again for its own build facts, while the file does not answer.</summary>
    public static readonly TimeSpan DashboardBuildRetry = DeliveryInterval;

    private readonly NodeProber _prober;
    private readonly PinnedVersionsReader _versions;
    private readonly TimeProvider _time;
    private readonly Uri _pageAddress;
    private readonly List<TargetEntry> _targets;
    private readonly Dictionary<ContainerAppTarget, ContainerAppProbe> _containerApps = [];
    private readonly IntervalRead<DeliveryReport> _delivery = new(DeliveryInterval);
    private readonly IntervalRead<WorkItemsReport> _workItems = new(DeliveryInterval);
    private readonly IntervalRead<CostReport> _cost = new(DeliveryInterval);
    private readonly IntervalRead<DeploymentsReport> _deployments = new(DeploymentsInterval);
    private readonly IntervalRead<BuildInfo> _dashboardBuild = new(DashboardBuildRetry);
    private readonly IntervalRead<ResourceHealthReport> _resourceHealth = new(DeliveryInterval);
    private IReadOnlyList<ContainerAppProbe> _watched = [];
    private readonly ResourceHealthAsk _resourceHealthAsk;
    private HealthSummary? _summaryCache;

    /// <param name="events">
    /// Where the monitor writes what it observes; the page keeps one log across reloads of the topology. A log of its
    /// own without one.
    /// </param>
    /// <param name="cluster">
    /// What reads the cluster's files, for a topology with <c>cluster</c>; without it, or without a cluster in the
    /// topology, the monitor has no cluster and reads nothing for one.
    /// </param>
    /// <param name="pageAddress">
    /// The address the page is served from: the dashboard's own build file is read from its site
    /// (<see cref="NodeProber.ReadOwnBuildAsync"/>), whatever the prober's client is set up to.
    /// </param>
    public DashboardMonitor(
        Topology topology,
        NodeProber prober,
        PinnedVersionsReader versions,
        TimeProvider time,
        Uri pageAddress,
        EventLog? events = null,
        ClusterReader? cluster = null)
    {
        ArgumentNullException.ThrowIfNull(topology);
        ArgumentNullException.ThrowIfNull(pageAddress);
        Topology = topology;
        _prober = prober;
        _versions = versions;
        _time = time;
        _pageAddress = pageAddress;
        Events = events ?? new EventLog();
        Environments = [.. topology.Environments.Select(environment => new EnvironmentStatus(environment))];
        _resourceHealthAsk = new(_resourceHealth);
        _targets =
        [
            .. from environment in Environments
               from deployable in environment.Deployables
               from target in deployable.Targets
               select new TargetEntry(environment, deployable, target),
        ];
        if (topology.Cluster is { } info && cluster is not null)
        {
            Cluster = new ClusterMonitor(info, topology.Environments, cluster, time, Events);
            Cluster.Changed += RaiseChanged;
        }
    }

    /// <summary>Raised whenever an endpoint's state changed and when a round of checks ended.</summary>
    public event Action? Changed;

    public Topology Topology { get; }

    public IReadOnlyList<EnvironmentStatus> Environments { get; }

    public IEnumerable<TargetStatus> Targets => _targets.Select(entry => entry.Target);

    public HealthSummary Summary => _summaryCache ??= HealthSummary.Of(Targets.Select(target => target.State));

    /// <summary>Invalidates the cached summary and raises <see cref="Changed" />.</summary>
    private void RaiseChanged()
    {
        _summaryCache = null;
        Changed?.Invoke();
    }

    /// <summary>In how many environments a node runs another version than the one pinned in Git.</summary>
    public VersionSummary VersionSummary => new(Environments.Count(environment => environment.VersionsDiffer));

    /// <summary>When the last round of checks ended; null before the first one.</summary>
    public DateTimeOffset? LastRefresh { get; private set; }

    /// <summary>What the page observed: state changes, restarts, deployments, failovers, pins.</summary>
    public EventLog Events { get; }

    private DeploymentsReport? _deploymentsReport;

    /// <summary>
    /// The identity the deployments of the system in the environment named <paramref name="name"/> are read for: the
    /// system's slug and the environment, the one place <see cref="DeploymentSubject"/> is built in the monitor. The
    /// environment is the topology's <see cref="EnvironmentStatus"/> of that name, matched case-insensitively as the
    /// page matches its addresses; the bare name when the topology has none of it, so a name the topology leaves out
    /// (the runtime view's diagram and manifest names) is read for as it is named.
    /// </summary>
    private DeploymentSubject Subject(string name)
    {
        var environment = Environments.FirstOrDefault(status => status.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        return new DeploymentSubject(Topology.System.Slug, environment?.Name ?? name);
    }

    /// <summary>
    /// What is marked as being deployed in an environment at <paramref name="now"/> (<see cref="DeploymentsReport.Marks"/>);
    /// nothing without the file.
    /// </summary>
    /// <param name="deployables">The deployables a mark may belong to.</param>
    public IReadOnlyList<DeploymentMark> DeploymentMarks(string environment, IEnumerable<string> deployables, DateTimeOffset now) =>
        _deploymentsReport?.Marks(Subject(environment), deployables, now) ?? [];

    /// <summary>
    /// What the deployments file says in words about one deployable in an environment (<see cref="DeploymentActivity.OfNode"/>);
    /// empty without the file.
    /// </summary>
    public IReadOnlyList<ActivityLine> NodeActivity(string environment, string deployable, DateTimeOffset now, TimeZoneInfo zone) =>
        _deploymentsReport is { } report ? DeploymentActivity.OfNode(report, Subject(environment), deployable, now, zone) : [];

    /// <summary>
    /// What follows the marks under an environment's name (<see cref="DeploymentActivity.OfEnvironment"/>): a
    /// deployment freeze and the last deployment that ended; empty without the file.
    /// </summary>
    public IReadOnlyList<ActivityLine> EnvironmentActivity(string environment, IReadOnlyList<DeploymentMark> marks, DateTimeOffset now, TimeZoneInfo zone) =>
        _deploymentsReport is { } report ? DeploymentActivity.OfEnvironment(report, Subject(environment), marks, now, zone) : [];

    /// <summary>
    /// The cluster the system runs in, read with every round of checks; null when the topology names none, and the
    /// page then has no cluster view.
    /// </summary>
    public ClusterMonitor? Cluster { get; }

    /// <summary>The environment the others are compared with: the first of the topology.</summary>
    public string? FirstEnvironment => Topology.Environments.Count > 0 ? Topology.Environments[0].Name : null;

    /// <summary>
    /// The six last system-file reads in one object: delivery, work items, cost, deployments, build, resource health.
    /// Each field is null until the file is read; a reading that fails keeps the last good one (deployments
    /// replaces, so a deployment executing in a file the page can no longer read does not stay marked).
    /// </summary>
    public SystemReads Reads => new(
        _delivery.Last,
        new WorkItemsRead(HasAddress: Topology.System.WorkItemsUrl is not null, Asked: _workItems.Asked, Report: _workItems.Last),
        _cost.Last,
        _deploymentsReport,
        _dashboardBuild.Last,
        _resourceHealth.Last);

    /// <summary>
    /// The container apps and resources the runtime view shows: from the next round on, the page probes those apps
    /// (each every <see cref="ContainerAppProbe.Interval"/>) and reads Resource Health while a box asks for it. An app
    /// it showed before keeps what was seen of it. <see cref="RuntimeWatch.None"/> stops both.
    /// </summary>
    /// <returns>
    /// True when this call made something due at once: it shows an app never probed, or asks for Resource Health never
    /// read. The same watch again is false, so a caller that checks on true asks once.
    /// </returns>
    public bool Watch(RuntimeWatch watch)
    {
        ArgumentNullException.ThrowIfNull(watch);
        var watched = new List<ContainerAppProbe>();
        foreach (var target in watch.Apps)
        {
            if (!_containerApps.TryGetValue(target, out var probe))
            {
                probe = new ContainerAppProbe(target);
                _containerApps[target] = probe;
            }

            watched.Add(probe);
        }

        var newApps = !watched.SequenceEqual(_watched) && watched.Any(probe => probe.IsNew);
        var newHealth = watch.ResourceHealth && !_resourceHealthAsk.Wanted && Topology.System.ContainersUrl is not null && _resourceHealthAsk.NeverAsked;
        _watched = watched;
        _resourceHealthAsk.Wanted = watch.ResourceHealth;
        return newApps || newHealth;
    }

    /// <summary>What the page saw of a container app; null for one it never showed.</summary>
    public ContainerAppStatus? ContainerAppStatusOf(ContainerAppTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return _containerApps.GetValueOrDefault(target)?.Status;
    }

    /// <summary>
    /// Checks every endpoint at the same time. Each result is recorded as it arrives, so a node that hangs until its
    /// timeout delays neither the others nor their display. The pinned versions are read at the same time, once per
    /// environment, and once per deployable that has a pin of its own (<c>pinUrl</c>); with the probe Health check, a
    /// node whose deployable names a <c>healthDetailPath</c> is also asked for the entries of its health check. A file that cannot be read is a
    /// result like any other and fails no check. So are the delivery facts, the work items, the cost and Resource Health, every <see cref="DeliveryInterval"/>,
    /// the deployments in flight, every <see cref="DeploymentsInterval"/>, the
    /// dashboard's own build facts, once, and the two files of the cluster view, every round, where the topology names
    /// a cluster. The container apps the runtime view shows are probed when their interval is due, and Resource Health
    /// is read every <see cref="DeliveryInterval"/> while a box shows it (<see cref="Watch"/>).
    /// </summary>
    public async Task CheckAllAsync(ProbeKind probe, CancellationToken cancellationToken)
    {
        var checks = EndpointChecks(probe, cancellationToken);
        var pinReads = PinReads(cancellationToken);
        var containerApps = ContainerAppProbes(cancellationToken);
        var systemFileReads = SystemFileReads(cancellationToken);
        await Task.WhenAll(checks.Concat(pinReads).Concat(containerApps).Concat(systemFileReads)
            .Append(Cluster?.CheckAsync(cancellationToken) ?? Task.CompletedTask));
        var now = _time.GetUtcNow();
        AssessServingRound(now);

        LastRefresh = now;
        RaiseChanged();
    }

    /// <summary>Every endpoint check: one <see cref="CheckAsync" /> per target, with this round's probe.</summary>
    private IEnumerable<Task> EndpointChecks(ProbeKind probe, CancellationToken cancellationToken) =>
        _targets.Select(entry => CheckAsync(entry.Environment, entry.Deployable, entry.Target, probe, cancellationToken));

    /// <summary>The pinned-version reads: once per environment, and once per deployable that has a pin of its own (<c>pinUrl</c>).</summary>
    private IEnumerable<Task> PinReads(CancellationToken cancellationToken) =>
        Environments.Select(environment => ReadPinAsync(environment, null, cancellationToken))
        .Concat(
            from environment in Environments
            from deployable in environment.Deployables
            where deployable.Info.PinUrl is not null
            select ReadPinAsync(environment, deployable, cancellationToken));

    /// <summary>The container app probes due this round: the apps the runtime view shows whose interval is due.</summary>
    private List<Task> ContainerAppProbes(CancellationToken cancellationToken)
    {
        var started = _time.GetUtcNow();
        return _watched.Where(app => app.IsDue(started)).Select(app => ProbeContainerAppAsync(app, started, cancellationToken)).ToList();
    }

    /// <summary>
    /// Assesses and records the serving decision of every deployable. It runs once per round, when every node has
    /// its result: in the middle of a round it would mix this round's answers with the last one's, so each
    /// deployable's decision is compared with <see cref="DeployableStatus.LastServing"/> exactly here and nowhere
    /// else.
    /// </summary>
    /// <param name="now">When the round ended: the time every serving decision is stamped and compared at.</param>
    private void AssessServingRound(DateTimeOffset now)
    {
        foreach (var environment in Environments)
        {
            foreach (var deployable in environment.Deployables)
            {
                var assessment = deployable.Assess();
                Events.AddRange(EventDetector.ServingChanges(deployable.LastServing, assessment, environment.Name, deployable.Info.Name, now));

                deployable.RecordServing(assessment);
            }
        }
    }

    /// <summary>Reads the pin of a deployable that has one of its own.</summary>
    private async Task ReadPinAsync(EnvironmentStatus environment, DeployableStatus? deployable, CancellationToken cancellationToken)
    {
        if (deployable is null)
        {
            await ReadPinnedVersionsAsync(environment, cancellationToken);
            return;
        }

        if (deployable.Info.PinUrl is not { } address)
        {
            return;
        }

        await ReadPinForAsync(
            deployable,
            environment,
            deployable,
            token => _versions.ReadKustomizationAsync(address, deployable.Info.Name, token),
            cancellationToken);
    }

    /// <summary>
    /// Reads the environment's pinned versions (<c>versions.json</c>), records the result, and compares a good reading
    /// with the last good one, handing the event to the callback that adds <see cref="EventDetector.Pinned" /> results
    /// for every deployable of the environment without a pin of its own; a reading that failed replaces what is shown
    /// but not what is compared with, and each reading raises the changed once.
    /// </summary>
    private async Task ReadPinnedVersionsAsync(EnvironmentStatus environment, CancellationToken cancellationToken)
    {
        if (environment.Info.VersionsUrl is not { } address)
        {
            return;
        }

        await ReadPinForAsync(environment, environment, null, token => _versions.ReadAsync(address, token), cancellationToken);
    }

    /// <summary>
    /// Reads one pin through <paramref name="ask" />, adds every <see cref="EventDetector.Pinned" /> result to
    /// <see cref="Events" />, and raises the changed once: the shared body of both pin holders' reads.
    /// </summary>
    private async Task ReadPinForAsync(
        IPinMemory pinMemory,
        EnvironmentStatus environment,
        DeployableStatus? deployable,
        Func<CancellationToken, Task<PinnedVersions>> ask,
        CancellationToken cancellationToken)
    {
        Action<DashboardEvent?> onPinned = evt => { if (evt is not null) Events.Add(evt); };
        await ReadPinReadingAsync(pinMemory, ask, environment, deployable, onPinned, cancellationToken);

        RaiseChanged();
    }

    /// <summary>
    /// Reads the pinned versions of one pin, records the result on the pin's memory, and compares a good reading
    /// with the last good one it remembers, handing the event to the callback: the two holders of a pin - an
    /// <see cref="EnvironmentStatus" /> and a <see cref="DeployableStatus" /> that names one of its own - are treated
    /// alike through <see cref="IPinMemory" />.
    /// </summary>
    private async Task ReadPinReadingAsync(
        IPinMemory pinMemory,
        Func<CancellationToken, Task<PinnedVersions>> read,
        EnvironmentStatus environment,
        DeployableStatus? deployable,
        Action<DashboardEvent?> onPinned,
        CancellationToken cancellationToken)
    {
        var reading = await read(cancellationToken);
        pinMemory.Show(reading);
        if (reading.State != PinnedVersionsState.Read)
        {
            return;
        }

        // Compared with the last good reading: a reading that failed in between hides no change.
        var known = pinMemory.LastGood ?? pinMemory.Pinned ?? PinnedVersions.Pending;
        var now = _time.GetUtcNow();

        // Every environment deployable without its own pin, or the single named deployable.
        var candidates = deployable is null
            ? environment.Deployables.Where(pin => pin.Info.PinUrl is null).Select(pin => pin.Info.Name)
            : [deployable.Info.Name];

        foreach (var name in candidates)
        {
            if (EventDetector.Pinned(known, reading, environment.Name, name, now) is { } change)
            {
                onPinned(change);
            }
        }

        pinMemory.Remember(reading);
    }

    /// <summary>The keep rule of one system-file read: what a reading leaves standing, and when it raises the changed.</summary>
    private enum KeepRule
    {
        /// <summary>A reading that fails keeps the last good one; the changed is raised only where the read answers.</summary>
        KeepLastGood,

        /// <summary>The reading replaces the last one as it is, kept or not; the changed is raised where the report changed.</summary>
        ReplaceOnFail,

        /// <summary>Asked once, until the read answers; the changed is raised only where the read answers.</summary>
        OnceUntilAnswered,
    }

    /// <summary>
    /// One system-file read as a value: the ask (already bound to its address and its <see cref="KeepRule"/>), and the
    /// guard predicate that holds the read back while it is false (nothing where no guard is named).
    /// </summary>
    private sealed record SystemFileRead(Func<CancellationToken, Task> Read, Func<bool>? Guard)
    {
        /// <summary>Runs the read, held back while its guard predicate is false.</summary>
        public async Task Round(CancellationToken cancellationToken)
        {
            if (Guard is { } guard && !guard())
            {
                return;
            }

            await Read(cancellationToken);
        }
    }

    /// <summary>
    /// The six system-file readings, fanned out in one order-independent set from the table: delivery facts, work
    /// items, cost, deployments, the dashboard's own build and Resource Health, each under its keep rule, held back
    /// where its address is not named - and, for Resource Health, while no box of the runtime view asks for it.
    /// </summary>
    private IEnumerable<Task> SystemFileReads(CancellationToken cancellationToken) =>
        SystemFileReadTable.Select(entry => entry.Round(cancellationToken));

    /// <summary>
    /// The six system-file reads in one table: delivery facts, work items, cost: their address is named, and a
    /// failed read keeps the last good one; deployments: a failed read replaces the last one; the dashboard's own
    /// build: once, until it answers; resource health: read only while a box of the runtime view asks for it.
    /// </summary>
    private IReadOnlyList<SystemFileRead> SystemFileReadTable =>
    [
        DeliveryFileRead(),
        WorkItemsFileRead(),
        CostFileRead(),
        DeploymentsFileRead(),
        DashboardBuildFileRead(),
        ResourceHealthFileRead(),
    ];

    /// <summary>The delivery-facts read: its address is named, and a failed read keeps the last good one.</summary>
    private SystemFileRead DeliveryFileRead() =>
        new(token => ReadSystemFileAsync(
            _delivery, Topology.System.DeliveryUrl, t => _prober.ReadDeliveryAsync(Topology.System.DeliveryUrl!, t), KeepRule.KeepLastGood, token), null);

    /// <summary>The work-items read: its address is named, and a failed read keeps the last good one.</summary>
    private SystemFileRead WorkItemsFileRead() =>
        new(token => ReadSystemFileAsync(
            _workItems, Topology.System.WorkItemsUrl, t => _prober.ReadWorkItemsAsync(Topology.System.WorkItemsUrl!, t), KeepRule.KeepLastGood, token), null);

    /// <summary>The cost read: its address is named, and a failed read keeps the last good one.</summary>
    private SystemFileRead CostFileRead() =>
        new(token => ReadSystemFileAsync(
            _cost, Topology.System.CostUrl, t => _prober.ReadCostAsync(Topology.System.CostUrl!, t), KeepRule.KeepLastGood, token), null);

    /// <summary>The deployments read: a failed read replaces the last one.</summary>
    private SystemFileRead DeploymentsFileRead() =>
        new(token => ReadSystemFileAsync(
            _deployments, Topology.System.DeploymentsUrl, t => _prober.ReadDeploymentsAsync(Topology.System.DeploymentsUrl!, t), KeepRule.ReplaceOnFail, token), null);

    /// <summary>The dashboard's own build read: from its build path beside the page, once, until it answers.</summary>
    private SystemFileRead DashboardBuildFileRead()
    {
        var buildPath = Topology.System.Dashboard?.BuildPath;
        var address = buildPath is { } path ? new Uri(_pageAddress, path) : null;
        return new SystemFileRead(
            token => ReadSystemFileAsync(
                _dashboardBuild, address, t => buildPath is { } ownPath ? _prober.ReadOwnBuildAsync(_pageAddress, new NodePath(ownPath), t) : Task.FromResult<BuildInfo?>(null), KeepRule.OnceUntilAnswered, token), null);
    }

    /// <summary>The resource-health read: its address is named, a failed read keeps the last good one, and it runs only while a box asks for it.</summary>
    private SystemFileRead ResourceHealthFileRead() =>
        new(token => ReadSystemFileAsync(
            _resourceHealth, Topology.System.ContainersUrl, t => _prober.ReadResourceHealthAsync(Topology.System.ContainersUrl!, t), KeepRule.KeepLastGood, token),
            () => _resourceHealthAsk.Wanted);

    /// <summary>
    /// The read of one system file under its keep rule, as the round's ask: the address is named by the caller and
    /// the guard predicate holds the read back while it is false; keep-last-good and once-until-answered go through
    /// <see cref="IntervalRead{T}.ReadIfDueAsync" /> - the once-until-answered read standing back once it has answered -
    /// and replace-on-fail through <see cref="IntervalRead{T}.AskIfDueAsync" />, the deployments report replaced as it
    /// is, kept or not; the changed is raised where the rule says the read changed what is shown.
    /// </summary>
    private async Task ReadSystemFileAsync<T>(IntervalRead<T> read, Uri? address, Func<CancellationToken, Task<T?>> ask, KeepRule keep, CancellationToken cancellationToken) where T : class
    {
        if (address is null)
        {
            return;
        }

        switch (keep)
        {
            // A failed read keeps the last good one; the changed is raised only where the read answered.
            case KeepRule.KeepLastGood:
                if (await read.ReadIfDueAsync(_time.GetUtcNow(), ask, cancellationToken) is not null)
                {
                    RaiseChanged();
                }

                break;

            // The reading replaces the deployments report as it is, kept or not; a deployment that leaves a file the
            // page can no longer read does not stay marked.
            case KeepRule.ReplaceOnFail:
                var before = _deploymentsReport;
                _deploymentsReport = await read.AskIfDueAsync(_time.GetUtcNow(), ask, cancellationToken) as DeploymentsReport;
                if (before is not null || _deploymentsReport is not null)
                {
                    RaiseChanged();
                }

                break;

            // Asked once, until the read answers; the changed is raised only where the read answered.
            default:
                if (read.Last is not null)
                {
                    return;
                }

                if (await read.ReadIfDueAsync(_time.GetUtcNow(), ask, cancellationToken) is not null)
                {
                    RaiseChanged();
                }

                break;
        }
    }

    /// <summary>A single target entry of the monitor: the environment, its deployable, and the target.</summary>
    private sealed record TargetEntry(EnvironmentStatus Environment, DeployableStatus Deployable, TargetStatus Target);

    /// <summary>
    /// The three pending asks of one target check: the telemetry, the health detail, and the probe itself, started in
    /// that order, the probe awaited before the other two are recorded.
    /// </summary>
    private sealed record TargetProbeTasks(Task<TelemetrySnapshot?> Telemetry, Task<HealthDetail?> Detail, Task<ProbeResult> Probe);

    /// <summary>Starts the three asks of one target check in their fixed order: telemetry, health detail, probe.</summary>
    private TargetProbeTasks StartProbeTasks(TargetKindBehavior kind, ProbeKind probe, TargetStatus target, DeployableInfo deployable, CancellationToken cancellationToken) =>
        new(
            AskTelemetryAsync(kind, target, deployable, cancellationToken),
            AskHealthDetailAsync(kind, probe, target, deployable, cancellationToken),
            _prober.ProbeAsync(new ProbeTarget(target.Url, new NodePath(deployable.PathFor(probe)), new NodePath(deployable.VersionPath)), cancellationToken));

    /// <summary>
    /// The resource-health ask/answer state in one named value: whether the runtime view wants it
    /// (<see cref="Wanted"/>), and whether it was ever asked (<see cref="NeverAsked"/>; the live
    /// <see cref="IntervalRead{T}.LastAsked" /> is null half of the monitor's resource-health read).
    /// </summary>
    private sealed class ResourceHealthAsk
    {
        private readonly IntervalRead<ResourceHealthReport> _read;

        /// <param name="read">The monitor's resource-health read, whose <see cref="IntervalRead{T}.LastAsked" /> is the ask half.</param>
        public ResourceHealthAsk(IntervalRead<ResourceHealthReport> read) => _read = read;

        /// <summary>Whether the runtime view wants resource health.</summary>
        public bool Wanted;

        /// <summary>Whether resource health was never asked; the <see cref="IntervalRead{T}.LastAsked" /> is null half.</summary>
        public bool NeverAsked => _read.LastAsked is null;
    }

    /// <summary>One probe of a container app the runtime view shows; its result is shown as it arrives.</summary>
    private async Task ProbeContainerAppAsync(ContainerAppProbe app, DateTimeOffset now, CancellationToken cancellationToken)
    {
        app.Start(now);
        app.Record(await _prober.ProbeContainerAppAsync(app.Target, app.AskMode, cancellationToken));
        RaiseChanged();
    }

    private async Task CheckAsync(EnvironmentStatus environment, DeployableStatus status, TargetStatus target, ProbeKind probe, CancellationToken cancellationToken)
    {
        var (result, before) = await ObserveAsync(status, target, probe, cancellationToken);
        await RecordAsync(environment, status, target, result, before, cancellationToken);
    }

    /// <summary>
    /// The observation half of one target check: probes the endpoint, asks for its telemetry and its health detail,
    /// and records all three on the target. The target is observed as it stands before anything of this round is
    /// recorded, so the observation of it is the input of the comparison that follows.
    /// </summary>
    private async Task<(ProbeResult Result, NodeObservation Before)> ObserveAsync(DeployableStatus status, TargetStatus target, ProbeKind probe, CancellationToken cancellationToken)
    {
        var deployable = status.Info;
        var kind = target.Behavior;

        var tasks = StartProbeTasks(kind, probe, target, deployable, cancellationToken);
        var result = await tasks.Probe;
        var before = target.ComparableObservation;
        target.Record(result with { Probe = probe });
        target.RecordTelemetry(await tasks.Telemetry);
        target.RecordHealthDetail(await tasks.Detail);
        return (result, before);
    }

    /// <summary>
    /// The recording half of one target check: compares the target with the observation it had before this round was
    /// recorded, appends the events the detector found, raises the changed, and then reads the build facts.
    /// </summary>
    private async Task RecordAsync(EnvironmentStatus environment, DeployableStatus status, TargetStatus target, ProbeResult result, NodeObservation before, CancellationToken cancellationToken)
    {
        var deployable = status.Info;
        var kind = target.Behavior;

        Events.AddRange(EventDetector.Node(
            before,
            NodeObservation.Of(target),
            environment.Name,
            deployable.Name,
            target.Label,
            kind.IsNode,
            _time.GetUtcNow()));
        RaiseChanged();

        await ReadBuildFactsAsync(status, target, result, cancellationToken);
    }

    /// <summary>
    /// A regional node also reports its calls; a Front Door address would only answer for the node behind it.
    /// </summary>
    private Task<TelemetrySnapshot?> AskTelemetryAsync(TargetKindBehavior kind, TargetStatus target, DeployableInfo deployable, CancellationToken cancellationToken)
    {
        if (kind.ReadsTelemetry && deployable.TelemetryPath is { } path)
        {
            return _prober.ReadTelemetryAsync(new ProbeTarget(target.Url, new NodePath(path)), cancellationToken);
        }

        return Task.FromResult<TelemetrySnapshot?>(null);
    }

    /// <summary>
    /// And what its health check found, entry by entry: only with the probe Health check, because the detailed
    /// check connects to the database like the health check itself, and Liveness is there to leave it alone.
    /// </summary>
    private Task<HealthDetail?> AskHealthDetailAsync(TargetKindBehavior kind, ProbeKind probe, TargetStatus target, DeployableInfo deployable, CancellationToken cancellationToken)
    {
        if (kind.ReadsHealthDetail && probe == ProbeKind.Health && deployable.HealthDetailPath is { } detailPath)
        {
            return _prober.ReadHealthDetailAsync(new ProbeTarget(target.Url, new NodePath(detailPath)), cancellationToken);
        }

        return Task.FromResult<HealthDetail?>(null);
    }

    /// <summary>
    /// Reads the build facts of the deployable, when the probed node is its build source, the node answered,
    /// and the node reports a version the build facts were not read for yet: the build facts change only with a
    /// deployment, so they are asked once, and again when the node reports another version.
    /// </summary>
    private async Task ReadBuildFactsAsync(DeployableStatus status, TargetStatus target, ProbeResult result, CancellationToken cancellationToken)
    {
        if (target != status.BuildSource || status.Info.BuildPath is not { } buildPath
            || result.State == HealthState.Unreachable || !status.BuildIsDue(target.Version))
        {
            return;
        }

        var version = target.Version;
        status.RecordBuild(await _prober.ReadBuildAsync(new ProbeTarget(target.Url, new NodePath(buildPath)), cancellationToken), version);
        RaiseChanged();
    }
}
