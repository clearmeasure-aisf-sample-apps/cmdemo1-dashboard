using System.Net;
using System.Text.RegularExpressions;

namespace Dashboard.Tests;

public partial class DashboardMonitorTests
{
    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceCollapse { get; }

    private const string TwoEnvironments = """
        {
          "system": { "slug": "demo", "name": "Demo" },
          "environments": [
            { "name": "tdd", "deployables": [ {
                "name": "ui", "frontDoor": "https://fd-tdd.example.net",
                "healthPath": "/_healthcheck", "alivePath": "/alive", "versionPath": "/_version",
                "nodes": [ { "name": "tdd-west", "region": "westus3", "role": "primary", "url": "https://tdd-west.example.net" } ] } ] },
            { "name": "uat", "deployables": [ {
                "name": "ui", "frontDoor": "https://fd-uat.example.net",
                "healthPath": "/_healthcheck", "alivePath": "/alive", "versionPath": "/_version",
                "nodes": [
                  { "name": "uat-west", "region": "westus3", "role": "primary", "url": "https://uat-west.example.net" },
                  { "name": "uat-east", "region": "eastus2", "role": "standby", "url": "https://uat-east.example.net" } ] } ] }
          ]
        }
        """;

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);
    private readonly SignallingTimeProvider _time = new();

    private DashboardMonitor Monitor(StubHandler handler)
    {
        var http = new HttpClient(handler);
        return new DashboardMonitor(
            TopologyParser.Parse(TwoEnvironments).Topology!,
            new NodeProber(http, _time),
            new PinnedVersionsReader(http, _time),
            _time,
            pageAddress: new Uri(Optics.Page));
    }

    private DashboardMonitor Monitor(StubHandler handler, string topology)
    {
        var http = new HttpClient(handler);
        return new DashboardMonitor(
            TopologyParser.Parse(topology).Topology!,
            new NodeProber(http, _time),
            new PinnedVersionsReader(http, _time),
            _time,
            pageAddress: new Uri(Optics.Page));
    }

    private static HttpResponseMessage Healthy(HttpRequestMessage request) =>
        StubHandler.Answer(HttpStatusCode.OK, request.RequestUri!.AbsolutePath == "/_version" ? """{"version":"2.4.21+sha"}""" : "Healthy");

    [Fact]
    public void EveryFrontDoorAndEveryNodeIsATarget()
    {
        var monitor = Monitor(new StubHandler(Healthy));

        Assert.Equal(["Front Door", "tdd-west", "Front Door", "uat-west", "uat-east"], monitor.Targets.Select(target => target.Name));
        Assert.Equal(["tdd", "uat"], monitor.Environments.Select(environment => environment.Name));
        Assert.Equal("Checking 5 nodes", monitor.Summary.Text);
        Assert.Null(monitor.LastRefresh);
    }

    [Fact]
    public async Task ARoundChecksEveryTargetAndStampsTheRefresh()
    {
        var monitor = Monitor(new StubHandler(Healthy));
        _time.Advance(TimeSpan.FromMinutes(3));

        await monitor.CheckAllAsync(ProbeKind.Health, CancellationToken.None);

        Assert.All(monitor.Targets, target =>
        {
            Assert.Equal(HealthState.Healthy, target.State);
            Assert.Equal("2.4.21", target.Version);
            Assert.Single(target.History);
        });
        Assert.Equal("All 5 nodes healthy", monitor.Summary.Text);
        Assert.Equal(_time.GetUtcNow(), monitor.LastRefresh);
    }

    [Theory]
    [InlineData(ProbeKind.Health, "/_healthcheck")]
    [InlineData(ProbeKind.Liveness, "/alive")]
    public async Task TheProbeDecidesWhichPathIsCalled(ProbeKind probe, string path)
    {
        var handler = new StubHandler(Healthy);

        await Monitor(handler).CheckAllAsync(probe, CancellationToken.None);

        var probed = handler.Requests.Select(request => request.RequestUri!).Where(address => address.AbsolutePath != "/_version").ToList();
        Assert.Equal(5, probed.Count);
        Assert.All(probed, address => Assert.Equal(path, address.AbsolutePath));
        Assert.Equal(5, handler.Requests.Count(request => request.RequestUri!.AbsolutePath == "/_version"));
    }

    [Fact]
    public async Task EachStateIsCountedInTheSummary()
    {
        var handler = new StubHandler(request => request.RequestUri!.Host switch
        {
            "uat-west.example.net" => throw new HttpRequestException("Failed to fetch"),
            "fd-tdd.example.net" => StubHandler.Answer(HttpStatusCode.ServiceUnavailable),
            _ => Healthy(request),
        });
        var monitor = Monitor(handler);

        await monitor.CheckAllAsync(ProbeKind.Health, CancellationToken.None);

        Assert.Equal(
            [HealthState.Unhealthy, HealthState.Healthy, HealthState.Healthy, HealthState.Unreachable, HealthState.Healthy],
            monitor.Targets.Select(target => target.State));
        Assert.Equal("2 of 5 nodes not healthy", monitor.Summary.Text);

        var uat = monitor.Environments[1].Deployables[0].Assess(out var expected);
        Assert.Equal("Failed over to eastus2", uat.Headline);
        Assert.Equal(FrontDoorAgreement.Agrees, uat.FrontDoor);
        Assert.Equal("uat-east", expected?.Name);
    }

    /// <summary>
    /// Repeated reads of <see cref="DashboardMonitor.Summary" /> between changes return the same instance:
    /// the summary is computed once per change, not once per access, so the four reads the page makes per
    /// render (the class, the text, the state and the page title) all share one immutable record.
    /// </summary>
    [Fact]
    public async Task RepeatedReadsOfSummaryBetweenChangesReturnTheSameInstance()
    {
        var monitor = Monitor(new StubHandler(Healthy));

        // Before any round: five pending nodes.
        var first = monitor.Summary;
        Assert.Equal("Checking 5 nodes", first.Text);

        // Repeated reads without a change return the same instance.
        Assert.Same(first, monitor.Summary);
        Assert.Same(first, monitor.Summary);
        Assert.Same(first, monitor.Summary);

        // A round changes the states; the next read is a different instance with the new counts.
        await monitor.CheckAllAsync(ProbeKind.Health, CancellationToken.None);
        var afterRound = monitor.Summary;
        Assert.NotSame(first, afterRound);
        Assert.Equal("All 5 nodes healthy", afterRound.Text);

        // And repeated reads after the round share that new instance.
        Assert.Same(afterRound, monitor.Summary);
        Assert.Same(afterRound, monitor.Summary);
    }

    [Fact]
    public async Task ANodeThatHangsDoesNotBlockTheOthers()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new StubHandler(async (request, _) =>
        {
            if (request.RequestUri!.Host == "uat-west.example.net")
            {
                await release.Task;
            }

            return Healthy(request);
        });
        var monitor = Monitor(handler);
        var othersAnswered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        monitor.Changed += () =>
        {
            if (monitor.Targets.Count(target => target.State == HealthState.Healthy) == 4)
            {
                othersAnswered.TrySetResult();
            }
        };

        var round = monitor.CheckAllAsync(ProbeKind.Health, CancellationToken.None);
        await othersAnswered.Task.WaitAsync(Patience);

        // The four other targets are shown although the round has not ended.
        Assert.False(round.IsCompleted);
        Assert.Equal(HealthState.Pending, monitor.Targets.Single(target => target.Name == "uat-west").State);
        Assert.Equal("4 of 5 nodes healthy, 1 being checked", monitor.Summary.Text);
        Assert.Null(monitor.LastRefresh);

        release.SetResult();
        await round.WaitAsync(Patience);

        Assert.Equal("All 5 nodes healthy", monitor.Summary.Text);
        Assert.NotNull(monitor.LastRefresh);
    }

    [Fact]
    public async Task ANodeThatTimesOutIsUnreachableAndTheOthersKeepTheirResult()
    {
        var handler = new StubHandler((request, cancellationToken) => request.RequestUri!.Host == "uat-east.example.net"
            ? StubHandler.NeverAsync(cancellationToken)
            : Task.FromResult(Healthy(request)));
        var monitor = Monitor(handler);

        var round = monitor.CheckAllAsync(ProbeKind.Health, CancellationToken.None);
        _time.Advance(NodeProber.DefaultTimeout);
        await round.WaitAsync(Patience);

        Assert.Equal(HealthState.Unreachable, monitor.Targets.Single(target => target.Name == "uat-east").State);
        Assert.Equal("1 of 5 nodes not healthy", monitor.Summary.Text);
    }

    [Fact]
    public async Task ChangedIsRaisedForEveryTargetAndForTheEndOfTheRound()
    {
        var monitor = Monitor(new StubHandler(Healthy));
        var changes = 0;
        monitor.Changed += () => Interlocked.Increment(ref changes);

        await monitor.CheckAllAsync(ProbeKind.Liveness, CancellationToken.None);

        Assert.Equal(6, changes);
    }

    [Fact]
    public async Task ATopologyWithoutPinnedVersionsAsksOnlyTheNodes()
    {
        var handler = new StubHandler(Healthy);
        var monitor = Monitor(handler);

        await monitor.CheckAllAsync(ProbeKind.Health, CancellationToken.None);

        // Five endpoints, each with its probe and its version: nothing else is requested.
        Assert.Equal(10, handler.Requests.Count);
        Assert.All(monitor.Environments, environment =>
        {
            Assert.Equal(PinnedVersionsState.NotTracked, environment.Pinned.State);
            Assert.False(environment.VersionsDiffer);
            Assert.All(environment.Deployables, deployable => Assert.Null(environment.AssessVersions(deployable)));
        });
        Assert.Null(monitor.VersionSummary.Text);
    }

    [Fact]
    public async Task EveryRoundAddsToTheHistory()
    {
        var healthy = true;
        var monitor = Monitor(new StubHandler(request => healthy ? Healthy(request) : StubHandler.Answer(HttpStatusCode.InternalServerError)));

        await monitor.CheckAllAsync(ProbeKind.Health, CancellationToken.None);
        healthy = false;
        await monitor.CheckAllAsync(ProbeKind.Health, CancellationToken.None);

        Assert.All(monitor.Targets, target =>
            Assert.Equal([HealthState.Healthy, HealthState.Unhealthy], target.History.Select(result => result.State)));
        Assert.Equal("5 of 5 nodes not healthy", monitor.Summary.Text);
    }

    /// <summary>
    /// The serving decision of every deployable is assessed once per round, at the end of it: before a round ends the
    /// deployable has no serving decision of its own yet, and after it does - and it is compared with the last round's
    /// decision exactly once. A failover seen in the first round is not repeated by the second, because the second is
    /// compared with the first's recorded decision, not with nothing.
    /// </summary>
    [Fact]
    public async Task TheServingDecisionIsAssessedOncePerRoundAndComparedWithTheLast()
    {
        // uat-west is the primary; make it unreachable so the standby uat-east serves. uat-east stays healthy.
        var handler = new StubHandler(request => request.RequestUri!.Host == "uat-west.example.net"
            ? StubHandler.Answer(HttpStatusCode.InternalServerError)
            : Healthy(request));
        var monitor = Monitor(handler);
        var uat = monitor.Environments.Single(environment => environment.Name == "uat").Deployables[0];

        // Before any round the serving decision stands null.
        Assert.Null(uat.LastServing);

        var round = monitor.CheckAllAsync(ProbeKind.Health, CancellationToken.None);
        await round.WaitAsync(Patience);

        // After the round the decision is recorded, and it failed over to the standby.
        Assert.Equal(ServingState.FailedOver, uat.LastServing!.State);
        Assert.Equal("uat-east", uat.LastServing.Expected?.Name);
        var afterFirst = monitor.Events.Newest.Count(entry => entry.Kind == EventKind.Serving);
        Assert.Equal(1, afterFirst);

        // The second round sees the same states: the decision is compared with the recorded one, not with nothing, so
        // no new serving event is added.
        await monitor.CheckAllAsync(ProbeKind.Health, CancellationToken.None);

        Assert.Equal(ServingState.FailedOver, uat.LastServing!.State);
        Assert.Equal("uat-east", uat.LastServing.Expected?.Name);
        Assert.Equal(1, monitor.Events.Newest.Count(entry => entry.Kind == EventKind.Serving));
    }

    /// <summary>
    /// The monitor's named read of its six system files: the delivery facts, the work items that stand beside them,
    /// the cost, the deployments in flight, the dashboard's own build facts and the Resource Health readings - each
    /// by the very name the monitor's own property gives it, null before the first round and, after a round, the
    /// very report the monitor holds, with the work items' ask and read as the monitor says them.
    /// </summary>
    [Fact]
    public async Task ReadsNamesTheSixSystemFileReads()
    {
        // The two environments with the system's files named: the delivery facts (which name the work items beside
        // them), the cost, the deployments in flight, the Resource Health readings and the dashboard's own build.
        var systemFiles = TwoEnvironments.Replace(
            "\"slug\": \"demo\", \"name\": \"Demo\"",
            "\"slug\": \"demo\", \"name\": \"Demo\","
                + " \"deliveryUrl\": \"https://raw.example.net/org/demo-system/status/delivery.json\","
                + " \"costUrl\": \"https://raw.example.net/org/demo-system/status/cost.json\","
                + " \"deploymentsUrl\": \"https://raw.example.net/org/demo-system/deployments/deployments.json\","
                + " \"dashboard\": { \"buildPath\": \"/build-facts.json\" }",
            StringComparison.Ordinal);
        const string workItems = """{ }""";
        const string deployments = """{ "deployments": [ ] }""";
        const string containers = """
            { "resources": { "nonprod": [ { "id": "/s/kv", "health": { "status": "available", "source": "resourceHealth", "checkedAt": "2026-10-04T21:20:00Z" } } ] } }
            """;
        var handler = new StubHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/org/demo-system/status/delivery.json" => StubHandler.Answer(HttpStatusCode.OK, Optics.Delivery),
            "/org/demo-system/status/cost.json" => StubHandler.Answer(HttpStatusCode.OK, Optics.Cost),
            "/org/demo-system/status/workitems.json" => StubHandler.Answer(HttpStatusCode.OK, workItems),
            "/org/demo-system/status/containers.json" => StubHandler.Answer(HttpStatusCode.OK, containers),
            "/org/demo-system/deployments/deployments.json" => StubHandler.Answer(HttpStatusCode.OK, deployments),
            "/build-facts.json" => StubHandler.Answer(HttpStatusCode.OK, Optics.Build),
            _ => Healthy(request),
        });
        var monitor = Monitor(handler, systemFiles);

        // Before any round: the named reads stand null, and the work items were never asked.
        Assert.NotNull(monitor.Reads);
        Assert.Null(monitor.Reads.Delivery);
        Assert.Null(monitor.Reads.WorkItemsRead.Report);
        Assert.False(monitor.Reads.WorkItemsRead.Asked);
        Assert.Null(monitor.Reads.Cost);
        Assert.Null(monitor.Reads.Deployments);
        Assert.Null(monitor.Reads.DashboardBuild);
        Assert.Null(monitor.Reads.ResourceHealth);

        // A box of the runtime view asks for the Resource Health readings, so the round reads that file too.
        Assert.True(monitor.Watch(new RuntimeWatch([], true)));
        await monitor.CheckAllAsync(ProbeKind.Health, CancellationToken.None);

        // Each named read holds the very report the monitor read - not null, and the work items carry the ask.
        Assert.NotNull(monitor.Reads.Delivery);
        Assert.NotNull(monitor.Reads.WorkItemsRead.Report);
        Assert.True(monitor.Reads.WorkItemsRead.Asked);
        Assert.NotNull(monitor.Reads.Cost);
        Assert.NotNull(monitor.Reads.Deployments);
        Assert.NotNull(monitor.Reads.DashboardBuild);
        Assert.NotNull(monitor.Reads.ResourceHealth);
        Assert.True(monitor.Reads.WorkItemsRead.HasAddress);
    }

    /// <summary>
    /// The monitor's file reads are on the one owner the database view's live-file read is on (#1804): each read
    /// keeps the stamp of its last asking in an <c>IntervalRead</c>, not in a private <c>DateTimeOffset?</c>
    /// field, so the stamp-when-due rule and the keep of the last good answer stand in one place on the page's
    /// half and the monitor's half of the dashboard alike. The scan compares the declarations with their
    /// whitespace collapsed to a single space, so a pure reformat of the six field declarations (extra spaces,
    /// tabs, line breaks) does not fail the test; only a change of what a field is declared to be does.
    /// </summary>
    [Fact]
    public void TheFilesReadsKeepTheirStampsOnTheSharedOwner()
    {
        // Collapse every run of whitespace to a single space so the scan is immune to a pure reformat of the
        // six field declarations; the tokens are compared, not their spacing.
        var text = WhitespaceCollapse.Replace(File.ReadAllText(MarkupGuards.SourcePath("Health/DashboardMonitor.cs")), " ");

        Assert.Contains("private readonly IntervalRead<DeliveryReport> _delivery = new(DeliveryInterval);", text, StringComparison.Ordinal);
        Assert.Contains("private readonly IntervalRead<WorkItemsReport> _workItems = new(DeliveryInterval);", text, StringComparison.Ordinal);
        Assert.Contains("private readonly IntervalRead<CostReport> _cost = new(DeliveryInterval);", text, StringComparison.Ordinal);
        Assert.Contains("private readonly IntervalRead<DeploymentsReport> _deployments = new(DeploymentsInterval);", text, StringComparison.Ordinal);
        Assert.Contains("private readonly IntervalRead<BuildInfo> _dashboardBuild = new(DashboardBuildRetry);", text, StringComparison.Ordinal);
        Assert.Contains("private readonly IntervalRead<ResourceHealthReport> _resourceHealth = new(DeliveryInterval);", text, StringComparison.Ordinal);

        foreach (var stamp in new[] { "_deliveryReadAt", "_workItemsReadAt", "_costReadAt", "_deploymentsReadAt", "_dashboardBuildAskedAt", "_resourceHealthReadAt" })
        {
            Assert.DoesNotContain($"DateTimeOffset? {stamp}", text, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// Resource Health is asked only while the runtime view wants it: a round that no box asks for reads no file,
    /// and the file is read by the rounds that follow the one watch that turned the want on - the same watch again
    /// asks nothing new, and the next round past the interval reads the file again.
    /// </summary>
    [Fact]
    public async Task ResourceHealthIsAskedOnlyWhileTheRuntimeViewWantsIt()
    {
        const string containers = """
            { "resources": { "nonprod": [ ] } }
            """;
        const string slugAndName = "\"slug\": \"demo\", \"name\": \"Demo\"";
        const string slugNameDelivery = "\"slug\": \"demo\", \"name\": \"Demo\", \"deliveryUrl\": \"https://raw.example.net/org/demo-system/status/delivery.json\"";
        var systemFiles = TwoEnvironments.Replace(slugAndName, slugNameDelivery, StringComparison.Ordinal);
        var handler = new StubHandler(request => request.RequestUri!.AbsolutePath == "/org/demo-system/status/containers.json"
            ? StubHandler.Answer(HttpStatusCode.OK, containers)
            : Healthy(request));
        var monitor = Monitor(handler, systemFiles);
        int ContainersRequests() => handler.Requests.Count(request => request.RequestUri!.AbsolutePath == "/org/demo-system/status/containers.json");

        // Before a box asks: a round reads the nodes, but never the containers file, and the read stands null.
        await monitor.CheckAllAsync(ProbeKind.Health, CancellationToken.None);
        Assert.Equal(0, ContainersRequests());
        Assert.Null(monitor.Reads.ResourceHealth);

        // A box of the runtime view asks for the readings: the watch says it made something due at once.
        Assert.True(monitor.Watch(new RuntimeWatch([], true)));

        // The next round reads the file, and the read holds the report.
        await monitor.CheckAllAsync(ProbeKind.Health, CancellationToken.None);
        Assert.Equal(1, ContainersRequests());
        Assert.NotNull(monitor.Reads.ResourceHealth);

        // The same watch again asks nothing new.
        Assert.False(monitor.Watch(new RuntimeWatch([], true)));

        // Past the interval, the next round reads the file again while the want still stands.
        _time.Advance(DashboardMonitor.DeliveryInterval);
        await monitor.CheckAllAsync(ProbeKind.Health, CancellationToken.None);
        Assert.Equal(2, ContainersRequests());
    }
}
