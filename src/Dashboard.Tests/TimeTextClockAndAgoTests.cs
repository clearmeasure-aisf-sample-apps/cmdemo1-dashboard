namespace Dashboard.Tests;

/// <summary>
/// Pins <see cref="TimeText.ClockAndAgo" /> as the single owner of the "clock (age)" joining that
/// <see cref="ClusterText.AsOf" /> and <see cref="ClusterAssessment.Stale" /> read: the fixed moment, the fixed
/// "now" and the zone are the same shapes the neighboring <see cref="TimeTextFormatTests" /> and
/// <see cref="TimeTextEdgeCaseTests" /> stand on, so a viewer five hours west reads the joined moment the dashboard
/// says it and not the viewer's own.
/// </summary>
public class TimeTextClockAndAgoTests
{
    /// <summary>The fixed moment the joined words are asked for, in UTC.</summary>
    private static readonly DateTimeOffset Time = new(2026, 10, 6, 15, 10, 4, TimeSpan.Zero);

    /// <summary>The moment the age is counted to: five minutes after <see cref="Time"/>, the age the page prints.</summary>
    private static readonly DateTimeOffset Now = Time.AddMinutes(5);

    /// <summary>A zone five hours west of UTC, made by the test so no machine's time zone database decides a value.</summary>
    private static readonly TimeZoneInfo WestFive = TimeZoneInfo.CreateCustomTimeZone(
        "west-five-clock-and-ago", TimeSpan.FromHours(-5), "West Five", "West Five");

    /// <summary>
    /// The joined moment, in the zone it is given: the clock of <see cref="Time"/> in the viewer's zone, then its age
    /// in parentheses - <c>15:10:04 (5 min ago)</c> in UTC, <c>10:10:04 (5 min ago)</c> five hours west.
    /// </summary>
    [Fact]
    public void ClockAndAgoJoinsTheClockAndTheAgeInTheGivenZone()
    {
        Assert.Equal("15:10:04 (5 min ago)", TimeText.ClockAndAgo(Time, Now, TimeZoneInfo.Utc));
        Assert.Equal("10:10:04 (5 min ago)", TimeText.ClockAndAgo(Time, Now, WestFive));
    }

    /// <summary>
    /// The age of a moment under a minute is "just now" - including a moment ahead of the clock, whose negative length
    /// the page never says - and the clock is still the viewer's, in the zone given.
    /// </summary>
    [Fact]
    public void ClockAndAgoSaysJustNowWhenTheMomentIsUnderAMinuteOldAndForAMomentAheadOfTheClock()
    {
        Assert.Equal("15:10:04 (just now)", TimeText.ClockAndAgo(Time, Time.AddSeconds(30), TimeZoneInfo.Utc));
        Assert.Equal("15:10:34 (just now)", TimeText.ClockAndAgo(Time.AddSeconds(30), Time, TimeZoneInfo.Utc));
        Assert.Equal("10:11:03 (just now)", TimeText.ClockAndAgo(Time.AddSeconds(59), Time, WestFive));
    }

    /// <summary>
    /// <see cref="ClusterText.AsOf" /> reads the joined moment, not a retyped interpolation: it is the "as of" lead
    /// plus the one <see cref="TimeText.ClockAndAgo" /> the page says, so a format change here moves both at once.
    /// </summary>
    [Fact]
    public void ClusterTextAsOfIsTheLeadPlusTheOneClockAndAgo()
    {
        Assert.Equal("as of " + TimeText.ClockAndAgo(Time, Now, TimeZoneInfo.Utc), ClusterText.AsOf(Time, Now, TimeZoneInfo.Utc));
        Assert.Equal("as of " + TimeText.ClockAndAgo(Time, Now, WestFive), ClusterText.AsOf(Time, Now, WestFive));
    }

    /// <summary>
    /// The stale assessment's summary ends with the one joined moment: the collector sentence says the clock and the
    /// age as <see cref="TimeText.ClockAndAgo" /> says them, and nothing retypes the interpolation behind it.
    /// </summary>
    [Fact]
    public void TheStaleAssessmentSummaryEndsWithTheOneClockAndAgo()
    {
        var generated = Time;
        var assessment = ClusterAssessment.Live(
            new SourceReading<ClusterStatus>(SourceState.Read, new ClusterStatus(generated, 15, "v1.33.3", [], [])),
            null,
            Now,
            TimeZoneInfo.Utc);

        Assert.EndsWith(TimeText.ClockAndAgo(generated, Now, TimeZoneInfo.Utc), assessment.Headline);
        Assert.Equal("The collector in the cluster last wrote " + TimeText.ClockAndAgo(generated, Now, TimeZoneInfo.Utc), assessment.Headline);
    }
}
