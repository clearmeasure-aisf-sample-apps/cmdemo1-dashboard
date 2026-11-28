using System.Reflection;
using static Dashboard.Tests.NodeObservations;

namespace Dashboard.Tests;

/// <summary>
/// #2391: the settled-process phrase has one home, <see cref="VitalsText" />'s internal <c>Up</c>: the tile says
/// <c>up 2 h</c> and the restart event says its uptime clause, <c>, up 12 s</c>, the one phrase both. The app
/// declares no <c>InternalsVisibleTo</c> (as <c>Dashboard.Tests.csproj</c> notes of <c>JsonRead</c>), so the
/// internal sayer is reached by reflection the way the other internal words are pinned, and the tile's
/// <see cref="VitalsText.Uptime" /> is pinned against it on the settled side of
/// <see cref="ProcessVitals.RecentRestart" />, while the restarted side keeps its own words.
/// </summary>
public class VitalsTextUpPhraseTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);

    /// <summary>The internal sayer of the settled phrase, reached the way the app's other internal words are
    /// pinned: by name under <see cref="VitalsText" />, which the tests cannot name the member of directly.</summary>
    private static string Up(long seconds) =>
        (string)typeof(VitalsText).GetMethod("Up", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [seconds])!;

    /// <summary>The phrase itself, at the words the span is said in: the second, the minute, the hour and the day
    /// the tile says, each with the settled lead in front of it and nothing of the restart's words in it.</summary>
    [Theory]
    [InlineData(0L, "up 0 s")]
    [InlineData(12L, "up 12 s")]
    [InlineData(299L, "up 4 min")]
    [InlineData(300L, "up 5 min")]
    [InlineData(301L, "up 5 min")]
    [InlineData(5321L, "up 88 min")]
    [InlineData(7200L, "up 2 h")]
    [InlineData(172800L, "up 2 d")]
    public void TheSettledPhraseIsTheLeadInFrontOfTheSpan(long seconds, string expected)
    {
        Assert.Equal(expected, Up(seconds));
        Assert.False(Up(seconds).StartsWith("restarted ", StringComparison.Ordinal));
    }

    /// <summary>What a negative uptime says, the span it has: the phrase stands on the settled lead and the span
    /// of nothing, the same way the tile says it - the restart's words are the tile's, not the phrase's.</summary>
    [Theory]
    [InlineData(-1L)]
    [InlineData(-3600L)]
    public void ANegativeUptimeIsSaidAsTheSpanOfNothing(long seconds) =>
        Assert.Equal("up 0 s", Up(seconds));

    /// <summary>The sayer is internal: no public member of the name exists on <see cref="VitalsText" />, the
    /// reflection that reaches it asks for the non-public members, and the one it finds is the static sayer of the
    /// class - the words the tile and the restart event share are kept by the app, not opened to every reader.</summary>
    [Fact]
    public void TheSettledPhraseIsSaidByAnInternalSayerOfTheClass()
    {
        var method = typeof(VitalsText).GetMethod("Up", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(method);
        Assert.True(method!.IsStatic);
        Assert.False(method.IsPublic);
        Assert.Null(typeof(VitalsText).GetMethod("Up", BindingFlags.Public | BindingFlags.Static));
        Assert.Equal(typeof(string), method.ReturnType);
        Assert.Equal([typeof(long)], [.. method.GetParameters().Select(parameter => parameter.ParameterType)]);
    }

    /// <summary>On the settled side of <see cref="ProcessVitals.RecentRestart" /> the tile and the phrase say one
    /// word: from the first settled second on, over the minute, the hour and the day, <see cref="VitalsText.Uptime"
    /// /> says exactly what the shared sayer says - the boundary second included, where the words turn from the
    /// restart's to the settled ones.</summary>
    [Theory]
    [InlineData(300L)]
    [InlineData(301L)]
    [InlineData(3600L)]
    [InlineData(5321L)]
    [InlineData(7200L)]
    [InlineData(922337203685L)]
    public void TheTileSaysTheSharedPhraseForEverySettledUptime(long seconds) =>
        Assert.Equal(Up(seconds), VitalsText.Uptime(seconds));

    /// <summary>At the boundary the words turn: the last second under the line says the restart's words and the
    /// first second on it says the settled phrase the tile and the event share.</summary>
    [Fact]
    public void TheWordsTurnFromTheRestartToThePhraseAtTheBoundary()
    {
        Assert.Equal("restarted 4 min ago", VitalsText.Uptime(299));
        Assert.Equal("up 5 min", VitalsText.Uptime(300));
        Assert.Equal("up 5 min", Up(300));
    }

    /// <summary>The restart event's words, as the event builds them: the deployable, the word that names it, and
    /// the uptime clause the tile's own sayer says - the event reads the phrase from <see cref="VitalsText" />, so
    /// the two cannot drift. The same event with no uptime says the word alone.</summary>
    [Fact]
    public void TheRestartEventSaysTheSharedPhraseInItsUptimeClause()
    {
        var restart = Assert.Single(EventCalls.Node(Seen(HealthState.Healthy, uptime: 86400), Seen(HealthState.Healthy, uptime: 12), at: Now));

        Assert.Equal($"ui restarted, {Up(12)}", restart.Text);
        Assert.Equal("ui restarted, up 12 s", restart.Text);

        var withoutUptime = Assert.Single(EventCalls.Node(
            Seen(HealthState.Healthy, startedAt: Now.AddHours(-2)),
            Seen(HealthState.Healthy, startedAt: Now.AddSeconds(-30)),
            at: Now));

        Assert.Equal("ui restarted", withoutUptime.Text);
    }

    /// <summary>The event says the phrase at the ends the tile says it at: the just-started second, the hour and
    /// the day - the same sayer the tile reads, so the event's clause and the tile's word cannot part.</summary>
    [Theory]
    [InlineData(0L, "up 0 s")]
    [InlineData(7200L, "up 2 h")]
    [InlineData(172800L, "up 2 d")]
    public void TheRestartEventSaysThePhraseAtTheEndsOfItsUnits(long uptime, string phrase)
    {
        var restart = Assert.Single(EventCalls.Node(Seen(HealthState.Healthy, uptime: uptime + 1), Seen(HealthState.Healthy, uptime: uptime), at: Now));

        Assert.Equal($"ui restarted, {Up(uptime)}", restart.Text);
        Assert.Equal($"ui restarted, {phrase}", restart.Text);
    }
}
