using System.Net;

namespace Dashboard.Tests;

/// <summary>
/// The behavior a node probe must keep, whatever wraps the shared send it makes: the probe goes out on the
/// node's own wait held on the time provider, the version read starts beside it on the probe's linked wait -
/// one timeout at most - and the two failure kinds come back in the same words the existing
/// <see cref="NodeProberTests" /> and <see cref="NodeProberNoAnswerTests" /> pin: the no-answer sentence where
/// the wait ended first, and the not-readable sentence where the browser could not read an answer.
/// </summary>
public class NodeProberSendWrapperTests
{
    private readonly SignallingTimeProvider _time = NodeProberMother.Time();

    /// <summary>True for the version endpoint of the probe.</summary>
    private static bool IsVersion(HttpRequestMessage request) => request.RequestUri!.AbsolutePath == "/_version";

    /// <summary>
    /// A node that answers 200 and reads its version: the same outcome words the existing tests pin - the healthy
    /// state, the status, the read version and no word for why.
    /// </summary>
    [Fact]
    public async Task TheProbeStillSaysTheOutcomeWordsItAlwaysSaid()
    {
        var handler = new StubHandler(request => IsVersion(request)
            ? StubHandler.Answer(HttpStatusCode.OK, """{"version":"2.4.21+0a1b2c3"}""")
            : StubHandler.Answer(HttpStatusCode.OK));

        var result = await NodeProberMother.Prober(handler, _time).ProbeAsync(NodeProberMother.Node, "/_healthcheck", "/_version", CancellationToken.None);

        Assert.Equal(HealthState.Healthy, result.State);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(result.LatencyMs);
        Assert.Equal("2.4.21", result.Version);
        Assert.Null(result.Detail);
    }

    /// <summary>
    /// Neither the probe nor the version read ever answers: the version read stands on the probe's own wait -
    /// linked to it, not beside it on a second wait of its own - so the probe is not complete before the wait,
    /// is complete the moment the one wait ends, says the no-answer sentence and carries no version. The version
    /// endpoint was asked at all (the version read started beside the probe, on the probe's linked wait), so a
    /// version read with a wait of its own - or none at all - would not land where this test lands.
    /// </summary>
    [Fact]
    public async Task TheVersionReadStandsOnTheProbeOwnWaitAndNotASecondOne()
    {
        var handler = new StubHandler((_, cancellationToken) => StubHandler.NeverAsync(cancellationToken));

        var probe = NodeProberMother.Prober(handler, _time).ProbeAsync(NodeProberMother.Node, "/_healthcheck", "/_version", CancellationToken.None);
        await _time.TimerCreatedAsync();
        _time.Advance(TimeSpan.FromSeconds(9));
        Assert.False(probe.IsCompleted);
        _time.Advance(TimeSpan.FromSeconds(1));
        var result = await probe;

        Assert.Equal(HealthState.Unreachable, result.State);
        Assert.Null(result.StatusCode);
        Assert.Null(result.LatencyMs);
        Assert.Null(result.Version);
        Assert.Equal(ProbeDefaults.NoAnswerSentence(NodeProber.DefaultTimeout), result.Detail);
        Assert.Equal("No answer within 10 s.", result.Detail);
        Assert.Equal(
            ["https://app-demo-tdd-ui.azurewebsites.net/_healthcheck", "https://app-demo-tdd-ui.azurewebsites.net/_version"],
            handler.RequestedUrls.Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// A browser that could not read an answer says the not-readable sentence, not the no-answer one: the
    /// classification the probe makes of the two failure kinds - the wait ended first, or the browser could not
    /// read an answer - stands where the existing tests pin it.
    /// </summary>
    [Fact]
    public async Task ABrowserThatCannotReadAnAnswerIsSaidWithTheNotReadableSentenceAndNotTheNoAnswerOne()
    {
        var handler = new StubHandler(_ => throw new HttpRequestException("TypeError: Failed to fetch"));

        var result = await NodeProberMother.Prober(handler, _time).ProbeAsync(NodeProberMother.Node, "/_healthcheck", "/_version", CancellationToken.None);

        Assert.Equal(HealthState.Unreachable, result.State);
        Assert.Null(result.StatusCode);
        Assert.Equal(ProbeDefaults.NodeNotReadable, result.Detail);
        Assert.NotEqual(ProbeDefaults.NoAnswerSentence(NodeProber.DefaultTimeout), result.Detail);
    }
}
