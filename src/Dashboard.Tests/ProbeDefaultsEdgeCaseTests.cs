using System.Net;
using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// The shared probe default: the ten seconds that <see cref="NodeProber" />, <see cref="PinnedVersionsReader" /> and
/// <see cref="ClusterReader" /> all wait by default. <c>ProbeDefaults</c> is internal, but the app declares
/// <c>InternalsVisibleTo</c> for the test assembly, so the tests reference <see cref="ProbeDefaults" /> directly.
/// </summary>
public class ProbeDefaultsEdgeCaseTests
{
    [Fact]
    public void TheSharedDefaultIsTenSeconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(10), ProbeDefaults.DefaultTimeout);
    }

    [Fact]
    public void TheNodeProberAndBothReadersDefaultToTheSharedValue()
    {
        var shared = ProbeDefaults.DefaultTimeout;
        var time = new SignallingTimeProvider();
        using var http = new HttpClient(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.NotFound)));

        Assert.Equal(shared, NodeProber.DefaultTimeout);
        Assert.Equal(shared, new NodeProber(http, time).Timeout);
        Assert.Equal(shared, new PinnedVersionsReader(http, time).Timeout);
        Assert.Equal(shared, new ClusterReader(http, time).Timeout);
    }

    /// <summary>The sentence form of the timeout clause is the clause itself, capitalised and full-stopped, so a tile
    /// that says the silence as a sentence never transforms the shared words itself.</summary>
    [Theory]
    [InlineData(10, "No answer within 10 s.")]
    [InlineData(2.5, "No answer within 3 s.")]
    [InlineData(0, "No answer within 0 s.")]
    public void TheNoAnswerSentenceIsTheClauseCapitalisedAndFullStopped(double seconds, string expected)
    {
        var timeout = TimeSpan.FromSeconds(seconds);
        var sentence = ProbeDefaults.NoAnswerSentence(timeout);

        Assert.Equal(expected, sentence);
    }

    /// <summary>The timeout clause reads the timeout in whole seconds, rounded: ten says ten, two and a half says
    /// the three it rounds to, and zero says zero.</summary>
    [Theory]
    [InlineData(10, "no answer within 10 s")]
    [InlineData(2.5, "no answer within 3 s")]
    [InlineData(0, "no answer within 0 s")]
    public void TheTimeoutClauseReadsWholeSeconds(double seconds, string expected)
    {
        Assert.Equal(expected, ProbeDefaults.NoAnswerWithin(TimeSpan.FromSeconds(seconds)));
    }

    /// <summary>A reader of another culture reads the same clause: the seconds are formatted in the invariant culture.</summary>
    [Theory]
    [InlineData("fi-FI")]
    [InlineData("ru-RU")]
    public void TheTimeoutClauseIsTheSameInEveryCulture(string cultureName)
    {
        var invariant = CultureScope.Says(System.Globalization.CultureInfo.InvariantCulture, () => ProbeDefaults.NoAnswerWithin(TimeSpan.FromSeconds(2.5)));

        Assert.Equal(invariant, CultureScope.Says(cultureName, () => ProbeDefaults.NoAnswerWithin(TimeSpan.FromSeconds(2.5))));
        Assert.Equal("no answer within 3 s", invariant);
    }

    /// <summary>The node check and both readers say the one clause when the same timeout passes with no answer.</summary>
    [Fact]
    public async Task TheNodeProberAndBothReadersSayTheSharedTimeoutClause()
    {
        var timeout = TimeSpan.FromSeconds(2.5);
        var clause = ProbeDefaults.NoAnswerWithin(timeout);
        using var http = new HttpClient(new StubHandler((_, cancellation) => StubHandler.NeverAsync(cancellation)));

        // Each reader keeps its own clock; the helper creates it, starts the read, lets the timer register, then
        // lets the shared timeout pass, and hands back the read task to await.
        async Task<Task<TResult>> LetTheTimeoutPass<TResult>(Func<SignallingTimeProvider, Task<TResult>> start)
        {
            var time = new SignallingTimeProvider();
            var read = start(time);
            await time.TimerCreatedAsync();
            time.Advance(timeout);
            return read;
        }

        var node = await LetTheTimeoutPass(time => new NodeProber(http, time) { Timeout = timeout }
            .ProbeAsync(new ProbeTarget(new Uri("https://node.example/"), "/_healthcheck", null), CancellationToken.None));

        var pinned = await LetTheTimeoutPass(time => new PinnedVersionsReader(http, time) { Timeout = timeout }
            .ReadAsync(new Uri("https://pins.example/versions.json"), CancellationToken.None));

        var cluster = await LetTheTimeoutPass(time => new ClusterReader(http, time) { Timeout = timeout }
            .ReadStatusAsync(new Uri("https://cluster.example/status.json"), CancellationToken.None));

        Assert.Equal(ProbeDefaults.NoAnswerSentence(timeout), (await node).Detail);
        Assert.Equal(clause, (await pinned).Detail);
        Assert.Equal(clause, (await cluster).Detail);
    }
}
