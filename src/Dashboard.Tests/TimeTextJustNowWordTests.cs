using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The phrase <c>TimeText.Ago</c> says for a moment within a minute of the clock (or ahead of it) is named once,
/// beside <c>AgoSuffix</c>, as the private const <c>JustNowWord</c>; the threshold beside it, <c>JustNow</c>, is
/// already named. The const is private and the app declares no <c>InternalsVisibleTo</c>, so its text is pinned
/// by reflection under its own name (as <see cref="DeploymentStateWordsTests" /> does for the deployment state
/// words), and <see cref="Dashboard.Health.TimeText.Ago" /> is pinned through its public behavior at the
/// threshold's three edges: under a minute, at the clock, and ahead of the clock - and just past it, where the
/// phrase must stop.
/// </summary>
public class TimeTextJustNowWordTests
{
    /// <summary>The text of the private const <c>JustNowWord</c> on <see cref="Dashboard.Health.TimeText" />, reached by reflection under its own name.</summary>
    private static string JustNowWord()
    {
        var field = typeof(TimeText).GetField("JustNowWord", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, "JustNowWord is a const.");
        Assert.True(field.IsPrivate, "JustNowWord is private, so Ago is the only reader.");
        Assert.Null(typeof(TimeText).GetField("JustNowWord", BindingFlags.Public | BindingFlags.Static));
        return (string)field.GetRawConstantValue()!;
    }

    /// <summary>
    /// The const is a literal const, and its value is the phrase the page shows for a moment within a minute.
    /// </summary>
    [Fact]
    public void TheConstIsTheJustNowPhrase()
    {
        Assert.Equal("just now", JustNowWord());
    }

    /// <summary>
    /// <see cref="Dashboard.Health.TimeText.Ago" /> says the const's phrase for a moment thirty seconds behind the
    /// clock, for the clock itself, and for a moment five seconds ahead of it.
    /// </summary>
    [Theory]
    [InlineData(-30)]
    [InlineData(0)]
    [InlineData(5)]
    public void AgoSaysTheConstWithinAMinuteOfTheClock(int secondsFromNow)
    {
        var now = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
        Assert.Equal(JustNowWord(), TimeText.Ago(now.AddSeconds(secondsFromNow), now));
    }

    /// <summary>
    /// A moment exactly one minute behind the clock is no longer "just now": the threshold is strictly under a
    /// minute, so <see cref="Dashboard.Health.TimeText.Ago" /> says a span instead of the const.
    /// </summary>
    [Fact]
    public void AgoStopsSayingTheConstAtOneMinute()
    {
        var now = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
        Assert.NotEqual(JustNowWord(), TimeText.Ago(now.AddMinutes(-1), now));
    }
}
