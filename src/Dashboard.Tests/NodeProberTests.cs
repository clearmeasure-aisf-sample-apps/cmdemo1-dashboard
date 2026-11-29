using System.Net;

namespace Dashboard.Tests;

public class NodeProberTests
{
    private readonly SignallingTimeProvider _time = NodeProberMother.Time();

    private static bool IsVersion(HttpRequestMessage request) => request.RequestUri!.AbsolutePath == "/_version";

    // ---------------------------------------------------------------- ProbeTarget value object

    [Fact]
    public void ProbeTargetEqualityIsByBaseAddressProbePathAndVersionPath()
    {
        var left = new ProbeTarget(NodeProberMother.Node, "/_healthcheck", "/_version");
        var right = new ProbeTarget(NodeProberMother.Node, "/_healthcheck", "/_version");

        Assert.Equal(left, right);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("/_version")]
    public void ProbeTargetEqualityChangesWithAnyOfItsThreeParts(string? versionPath)
    {
        var target = new ProbeTarget(NodeProberMother.Node, "/_healthcheck", versionPath);

        Assert.NotEqual(target, target with { BaseAddress = new Uri("https://elsewhere.example") });
        Assert.NotEqual(target, target with { ProbePath = "/alive" });
        Assert.NotEqual(target, target with { VersionPath = versionPath is null ? "/_version" : null });
    }

    [Fact]
    public void ProbeTargetVersionPathDefaultsToNull()
    {
        var target = NodeProberMother.ProbeWithoutVersion;

        Assert.Null(target.VersionPath);
        Assert.Null(target.VersionAddress);
    }

    [Fact]
    public async Task ProbeAsyncProbesBaseAddressPlusProbePathAndReadsVersionFromBaseAddressPlusVersionPath()
    {
        var handler = new StubHandler(request =>
            IsVersion(request) ? StubHandler.Answer(HttpStatusCode.OK, """{"version":"2.4.21+sha"}""")
                               : StubHandler.Answer(HttpStatusCode.OK));

        var result = await NodeProberMother.Prober(handler, _time)
            .ProbeAsync(new ProbeTarget(NodeProberMother.Node, "/alive", "/_version"), CancellationToken.None);

        Assert.Equal(HealthState.Healthy, result.State);
        Assert.Equal("2.4.21", result.Version);
        Assert.Equal(
            ["https://app-demo-tdd-ui.azurewebsites.net/_version", "https://app-demo-tdd-ui.azurewebsites.net/alive"],
            handler.RequestedUrls.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Status200IsHealthyWithStatusLatencyAndTime()
    {
        var handler = new StubHandler(request =>
        {
            if (!IsVersion(request))
            {
                _time.Advance(TimeSpan.FromMilliseconds(42));
            }

            return StubHandler.Answer(HttpStatusCode.OK, """{"version":"2.4.21+0a1b2c3"}""");
        });
        var started = _time.GetUtcNow();

        var result = await NodeProberMother.Prober(handler, _time).ProbeAsync(NodeProberMother.Probe, CancellationToken.None);

        Assert.Equal(HealthState.Healthy, result.State);
        Assert.Equal(200, result.StatusCode);
        Assert.Equal(42, result.LatencyMs);
        Assert.Equal(started, result.CheckedAt);
        Assert.Equal("2.4.21", result.Version);
        Assert.Null(result.Detail);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NoContent)]
    public async Task AnyOtherStatusIsUnhealthy(HttpStatusCode status)
    {
        var handler = new StubHandler(_ => StubHandler.Answer(status));

        var result = await NodeProberMother.Prober(handler, _time).ProbeAsync(NodeProberMother.ProbeWithoutVersion, CancellationToken.None);

        Assert.Equal(HealthState.Unhealthy, result.State);
        Assert.Equal((int)status, result.StatusCode);
        Assert.NotNull(result.LatencyMs);
    }

    [Fact]
    public async Task ANetworkOrCorsFailureIsUnreachable()
    {
        var handler = new StubHandler(_ => throw new HttpRequestException("TypeError: Failed to fetch"));

        var result = await NodeProberMother.Prober(handler, _time).ProbeAsync(NodeProberMother.Probe, CancellationToken.None);

        Assert.Equal(HealthState.Unreachable, result.State);
        Assert.Null(result.StatusCode);
        Assert.Null(result.LatencyMs);
        Assert.Null(result.Version);
        Assert.Contains("CORS", result.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NoAnswerWithinTheTimeoutIsUnreachable()
    {
        var handler = new StubHandler((_, cancellationToken) => StubHandler.NeverAsync(cancellationToken));

        var probe = NodeProberMother.Prober(handler, _time).ProbeAsync(NodeProberMother.Probe, CancellationToken.None);
        _time.Advance(TimeSpan.FromSeconds(9));
        Assert.False(probe.IsCompleted);
        _time.Advance(TimeSpan.FromSeconds(1));
        var result = await probe;

        Assert.Equal(TimeSpan.FromSeconds(10), NodeProber.DefaultTimeout);
        Assert.Equal(HealthState.Unreachable, result.State);
        Assert.Null(result.StatusCode);
        Assert.Equal("No answer within 10 s.", result.Detail);
    }

    /// <summary>The node's default wait, said through the shared wait: <see cref="NodeProber.DefaultTimeout" /> and
    /// the timeout of a prober made without a named timeout stand at <see cref="ProbeWait.SharedWait" />, the one
    /// value the node, both readers and the app's other probes hold, beside the literal the test above still pins.</summary>
    [Fact]
    public void TheDefaultTimeoutStandsAtTheSharedProbeWait()
    {
        Assert.Equal(ProbeWait.SharedWait(), NodeProber.DefaultTimeout);
        Assert.Equal(ProbeWait.SharedWait(), NodeProberMother.Prober(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.NotFound)), _time).Timeout);
    }

    [Fact]
    public async Task TheTimeoutCanBeSet()
    {
        var handler = new StubHandler((_, cancellationToken) => StubHandler.NeverAsync(cancellationToken));
        var prober = new NodeProber(new HttpClient(handler), _time) { Timeout = TimeSpan.FromSeconds(2) };

        var probe = prober.ProbeAsync(NodeProberMother.ProbeWithoutVersion, CancellationToken.None);
        _time.Advance(TimeSpan.FromSeconds(2));

        Assert.Equal("No answer within 2 s.", (await probe).Detail);
    }

    [Fact]
    public async Task TheCallersCancellationIsNotAResult()
    {
        var handler = new StubHandler((_, cancellationToken) => StubHandler.NeverAsync(cancellationToken));
        using var cancellation = new CancellationTokenSource();

        var probe = NodeProberMother.Prober(handler, _time).ProbeAsync(NodeProberMother.Probe, cancellation.Token);
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => probe);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, """{"version":"9.9.9"}""")]
    [InlineData(HttpStatusCode.OK, "not json")]
    [InlineData(HttpStatusCode.OK, "")]
    public async Task AnUnreadableVersionDoesNotChangeTheHealth(HttpStatusCode versionStatus, string versionBody)
    {
        var handler = new StubHandler(request =>
            IsVersion(request) ? StubHandler.Answer(versionStatus, versionBody) : StubHandler.Answer(HttpStatusCode.OK));

        var result = await NodeProberMother.Prober(handler, _time).ProbeAsync(NodeProberMother.Probe, CancellationToken.None);

        Assert.Equal(HealthState.Healthy, result.State);
        Assert.Null(result.Version);
    }

    [Fact]
    public async Task AFailingVersionEndpointDoesNotChangeTheHealth()
    {
        var handler = new StubHandler(request =>
            IsVersion(request) ? throw new HttpRequestException("blocked") : StubHandler.Answer(HttpStatusCode.OK));

        var result = await NodeProberMother.Prober(handler, _time).ProbeAsync(NodeProberMother.Probe, CancellationToken.None);

        Assert.Equal(HealthState.Healthy, result.State);
        Assert.Null(result.Version);
    }

    [Fact]
    public async Task AnUnhealthyNodeStillReportsItsVersion()
    {
        var handler = new StubHandler(request => IsVersion(request)
            ? StubHandler.Answer(HttpStatusCode.OK, """{"version":"2.4.21+sha"}""")
            : StubHandler.Answer(HttpStatusCode.ServiceUnavailable));

        var result = await NodeProberMother.Prober(handler, _time).ProbeAsync(NodeProberMother.Probe, CancellationToken.None);

        Assert.Equal(HealthState.Unhealthy, result.State);
        Assert.Equal("2.4.21", result.Version);
    }

    [Fact]
    public async Task TheProbePathAndTheVersionPathAreCalledWithoutTheBrowserCache()
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK));

        await NodeProberMother.Prober(handler, _time).ProbeAsync(NodeProberMother.Probe with { ProbePath = "/alive" }, CancellationToken.None);

        Assert.Equal(
            ["https://app-demo-tdd-ui.azurewebsites.net/_version", "https://app-demo-tdd-ui.azurewebsites.net/alive"],
            handler.RequestedUrls.Order(StringComparer.Ordinal));
        Assert.All(handler.Requests, request =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("no-store", FetchOption(request, "cache"));
        });
    }

    [Fact]
    public async Task WithoutVersionPathOnlyTheProbeIsCalled()
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK));

        var result = await NodeProberMother.Prober(handler, _time).ProbeAsync(NodeProberMother.ProbeWithoutVersion, CancellationToken.None);

        Assert.Equal("https://app-demo-tdd-ui.azurewebsites.net/_healthcheck", Assert.Single(handler.RequestedUrls));
        Assert.Null(result.Version);
    }

    /// <summary>The option Blazor's browser HTTP handler passes to <c>fetch</c>.</summary>
    internal static object? FetchOption(HttpRequestMessage request, string name) =>
        request.Options.TryGetValue(new HttpRequestOptionsKey<IDictionary<string, object>>("WebAssemblyFetchOptions"), out var options)
        && options.TryGetValue(name, out var value)
            ? value
            : null;

    // ---------------------------------------------------------------- the report reads: health detail whatever the status, telemetry on 2xx only

    private const string HealthDetailJson = """
        {
            "entries": [
                { "name": "DataAccess", "status": "Unhealthy", "description": "Login failed", "durationMs": 42.1 },
                { "name": "LlmGateway", "status": "Healthy" }
            ]
        }
        """;

    private const string TelemetryJson = """
        {
            "requests": { "perMinute": 12, "frontDoor": 9, "direct": 3, "errors": 1, "p95Ms": 88 },
            "probes": { "perMinute": 4, "frontDoor": 2 },
            "sql": { "perMinute": 30 },
            "http": { "perMinute": 5 }
        }
        """;

    [Fact]
    public async Task TheHealthDetailIsReadWhateverTheHttpStatus()
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.ServiceUnavailable, HealthDetailJson));

        var detail = await NodeProberMother.Prober(handler, _time).ReadHealthDetailAsync(NodeProberMother.Node, "/_healthcheck/detailed", CancellationToken.None);

        Assert.NotNull(detail);
        Assert.Equal(2, detail.Entries.Count);
        Assert.Equal(CheckState.Unhealthy, detail.Entries[0].State);
        Assert.Equal("DataAccess", detail.Entries[0].Name);
        Assert.Equal(CheckState.Healthy, detail.Entries[1].State);
    }

    [Fact]
    public async Task TheTelemetryIsNotReadOnANonSuccessStatus()
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.ServiceUnavailable, TelemetryJson));

        Assert.Null(await NodeProberMother.Prober(handler, _time).ReadTelemetryAsync(NodeProberMother.Node, "/_telemetry", CancellationToken.None));
    }

    // ---------------------------------------------------------------- #1142: the dashboard's own build file, read from its own address

    /// <summary>What the page's Build writes beside <c>index.html</c>.</summary>
    private const string OwnFacts = """{ "version": "1.0.57", "commit": "5c0ffee5c0ffee5c0ffee", "builtAt": "2026-10-04T20:00:00Z" }""";

    /// <summary>The path the page's own build file was asked for, or nothing when nothing was asked.</summary>
    private static string? Asked(StubHandler handler) => handler.RequestedUrls.SingleOrDefault();

    [Theory]
    [InlineData("/build-facts.json")]
    [InlineData("build-facts.json")]
    [InlineData("///build-facts.json")]
    public async Task TheOwnBuildIsReadFromThePageAddressWhateverItsFrontSlashes(string buildPath)
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, OwnFacts));

        var build = await NodeProberMother.Prober(handler, _time).ReadOwnBuildAsync(new Uri(Optics.Page), buildPath, CancellationToken.None);

        Assert.Equal("https://dashboard.example.net/build-facts.json", Asked(handler));
        Assert.NotNull(build);
        Assert.Equal("1.0.57", build.Version);
        Assert.Equal("5c0ffee5c0ffee5c0ffee", build.Commit);
    }

    [Theory]
    [InlineData("/build-facts.json")]
    [InlineData("build-facts.json")]
    public async Task TheOwnBuildIsReadFromTheRootOfTheSiteThePageIsServedUnder(string buildPath)
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, OwnFacts));

        var build = await NodeProberMother.Prober(handler, _time).ReadOwnBuildAsync(new Uri("https://dashboard.example.net/dash/"), buildPath, CancellationToken.None);

        Assert.Equal("https://dashboard.example.net/dash/build-facts.json", Asked(handler));
        Assert.NotNull(build);
    }

    [Theory]
    [InlineData("https://elsewhere.example/build-facts.json")]
    [InlineData("HTTP://elsewhere.example/build-facts.json")]
    [InlineData("ftp://elsewhere.example/build-facts.json")]
    [InlineData("mailto:build-facts.json")]
    public async Task APathThatNamesAnotherSiteOrCarriesASchemeIsNoOwnBuildAndAsksNothing(string buildPath)
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, OwnFacts));

        var build = await NodeProberMother.Prober(handler, _time).ReadOwnBuildAsync(new Uri(Optics.Page), buildPath, CancellationToken.None);

        Assert.Null(build);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task TheOwnBuildPathIsRefusedByTheNameBuildPath()
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, OwnFacts));

        var refused = await Assert.ThrowsAsync<ArgumentNullException>(
            () => NodeProberMother.Prober(handler, _time).ReadOwnBuildAsync(new Uri(Optics.Page), null!, CancellationToken.None));

        Assert.Equal("buildPath", refused.ParamName);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task TheOwnBuildPageAddressIsRefusedByTheNamePageAddress()
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, OwnFacts));

        var refused = await Assert.ThrowsAsync<ArgumentNullException>(
            () => NodeProberMother.Prober(handler, _time).ReadOwnBuildAsync(null!, "/build-facts.json", CancellationToken.None));

        Assert.Equal("pageAddress", refused.ParamName);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task TheOwnBuildIsAskedWithoutTheBrowserCache()
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, OwnFacts));

        await NodeProberMother.Prober(handler, _time).ReadOwnBuildAsync(new Uri(Optics.Page), "/build-facts.json", CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("no-store", FetchOption(request, "cache"));
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, OwnFacts)]
    [InlineData(HttpStatusCode.OK, "not json")]
    [InlineData(HttpStatusCode.OK, "")]
    public async Task AnOwnBuildFileThatIsNotThereOrNotItsJSONIsNoBuildFacts(HttpStatusCode status, string body)
    {
        var handler = new StubHandler(_ => StubHandler.Answer(status, body));

        Assert.Null(await NodeProberMother.Prober(handler, _time).ReadOwnBuildAsync(new Uri(Optics.Page), "/build-facts.json", CancellationToken.None));
    }

    [Fact]
    public async Task AnOwnBuildPathOfAPageWithNoAddressOfItsOwnIsRefusedByTheAddress()
    {
        // The app always gives the monitor the page's own address, absolute; a page with no address of its own (a
        // relative one, without a scheme) cannot resolve the path, and the address refuses it in the framework's
        // own words, before anything is asked of the client (#1142).
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, OwnFacts));

        var refused = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => NodeProberMother.Prober(handler, _time).ReadOwnBuildAsync(new Uri("/dash/", UriKind.Relative), "/build-facts.json", CancellationToken.None));

        Assert.Equal("baseUri", refused.ParamName);
        Assert.Empty(handler.Requests);
    }
}
