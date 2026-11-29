using System.Net;

namespace Dashboard.Tests;

/// <summary>
/// The one rule that turns a probe's waited time into whole milliseconds, pinned on both paths that write a
/// latency: <see cref="NodeProber.ProbeAsync" /> and <see cref="NodeProber.ProbeContainerAppAsync" />. Both go
/// through the prober's one private rounding, so an advance of the same amount must land on the same number on
/// either path, and the half-step lands where <see cref="Math.Round(double)" />'s default half-to-even rounding
/// puts it today - not where <see cref="Dashboard.Health.JsonRead" />'s away-from-zero rounding would.
/// </summary>
public class NodeProberLatencyTests
{
    private static readonly Uri Node = new("https://app-demo-tdd-ui.azurewebsites.net");
    private static readonly Uri App = new("https://ca-demo-tdd-ui.graybush-1.southcentralus.azurecontainerapps.io");
    private static readonly ContainerAppTarget AppTarget = new(App, "/_healthcheck");
    private readonly SignallingTimeProvider _time = new();

    private NodeProber Prober(StubHandler handler) => new(new HttpClient(handler), _time);

    [Theory]
    [InlineData(42.4, 42)]
    [InlineData(42.6, 43)]
    [InlineData(42.5, 42)]
    public async Task ProbeAsyncRoundsTheWaitToWholeMillisecondsTheWayMathRoundDoes(double advanceMs, int latencyMs)
    {
        var handler = new StubHandler((request, _) =>
        {
            _time.Advance(TimeSpan.FromMilliseconds(advanceMs));
            return Task.FromResult(StubHandler.Answer(HttpStatusCode.OK));
        });

        var result = await Prober(handler).ProbeAsync(Node, "/_healthcheck", null, CancellationToken.None);

        Assert.Equal(latencyMs, result.LatencyMs);
    }

    [Theory]
    [InlineData(42.4, 42)]
    [InlineData(42.6, 43)]
    [InlineData(42.5, 42)]
    public async Task ProbeContainerAppAsyncRoundsTheWaitToWholeMillisecondsTheWayMathRoundDoes(double advanceMs, int latencyMs)
    {
        var handler = new StubHandler((request, _) =>
        {
            _time.Advance(TimeSpan.FromMilliseconds(advanceMs));
            return Task.FromResult(StubHandler.Answer(HttpStatusCode.OK, "Healthy"));
        });

        var answer = await Prober(handler).ProbeContainerAppAsync(AppTarget, ProbeKind.Health, ContainerAppAskMode.Readable, CancellationToken.None);

        Assert.Equal(latencyMs, answer.LatencyMs);
    }

    /// <summary>
    /// The opaque path pins the same rounding: <c>corsRefused</c> true asks once without reading, and the latency it
    /// reports is still only the wait of that one opaque answer - the same advance lands on the same number as the
    /// readable path pins, through the one rounding <see cref="NodeProber.Elapsed(long)" /> holds.
    /// </summary>
    [Theory]
    [InlineData(42.4, 42)]
    [InlineData(42.6, 43)]
    [InlineData(42.5, 42)]
    public async Task TheOpaqueRoundsTheOneAskToWholeMillisecondsTheWayMathRoundDoes(double advanceMs, int latencyMs)
    {
        var handler = new StubHandler((request, _) =>
        {
            _time.Advance(TimeSpan.FromMilliseconds(advanceMs));
            return Task.FromResult(StubHandler.Answer(HttpStatusCode.OK));
        });

        var answer = await Prober(handler).ProbeContainerAppAsync(AppTarget, ProbeKind.Health, ContainerAppAskMode.Opaque, CancellationToken.None);

        Assert.Single(handler.Requests);
        Assert.True(answer.Opaque);
        Assert.Equal(latencyMs, answer.LatencyMs);
    }

    /// <summary>
    /// A container app that times out on the opaque path (<c>corsRefused</c> true) answers with no status, no latency
    /// and the exact timeout sentence: the wait that ends with nothing is read where the one opaque ask ended.
    /// </summary>
    [Fact]
    public async Task ATimeoutOnTheOpaquePathCarriesTheExactTimeoutSentence()
    {
        var handler = new StubHandler((_, cancellationToken) => StubHandler.NeverAsync(cancellationToken));

        var probe = Prober(handler).ProbeContainerAppAsync(AppTarget, ProbeKind.Health, ContainerAppAskMode.Opaque, CancellationToken.None);
        await _time.TimerCreatedAsync();
        _time.Advance(NodeProber.DefaultTimeout);
        var answer = await probe.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Single(handler.Requests);
        Assert.Null(answer.StatusCode);
        Assert.Null(answer.LatencyMs);
        Assert.Equal("No answer within 10 s.", answer.Detail);
    }

    /// <summary>
    /// A container app whose browser could not read an answer on the opaque path (<c>corsRefused</c> true) answers with
    /// no status, no latency and the exact <c>NothingAnswers</c> sentence: the browser that still could not read one
    /// means nothing answers at the address.
    /// </summary>
    [Fact]
    public async Task ANotReadableOnTheOpaquePathCarriesTheExactNothingAnswersSentence()
    {
        var handler = new StubHandler(_ => throw new HttpRequestException("TypeError: Failed to fetch"));

        var answer = await Prober(handler).ProbeContainerAppAsync(AppTarget, ProbeKind.Health, ContainerAppAskMode.Opaque, CancellationToken.None);

        Assert.Single(handler.Requests);
        Assert.Null(answer.StatusCode);
        Assert.Null(answer.LatencyMs);
        Assert.Equal("The browser got no answer: the network failed, or nothing answers at the address.", answer.Detail);
    }
}
