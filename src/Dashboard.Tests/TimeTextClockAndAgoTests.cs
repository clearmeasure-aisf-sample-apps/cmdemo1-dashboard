namespace Dashboard.Tests;

/// <summary>
/// <see cref="TimeText.ClockAndAgo" />: the one owner of the moment the cluster view says as a clock time followed
/// by its age in parentheses - <c>15:10:04 (5 min ago)</c>. The <see cref="TimeText.Clock" /> and
/// <see cref="TimeText.Ago" /> it pairs are pinned in <see cref="TimeTextFormatTests" />,
/// <see cref="TimeTextEdgeCaseTests" /> and <see cref="ClusterTextEdgeCaseTests" />; this file pins the pairing
/// itself, and the two readers of it: <see cref="ClusterText.AsOf" /> and the stale headline of
/// <see cref="ClusterAssessment.Live" />.
/// </summary>
public class TimeTextClockAndAgoTests
{
    /// <summary>The moment every clock below is asked for, in UTC.</summary>
    private static readonly DateTimeOffset Moment = new(2026, 10, 4, 15, 10, 4, TimeSpan.Zero);

    /// <summary>The moment the age below is counted to: five minutes after <see cref="Moment"/>.</summary>
    private static readonly DateTimeOffset Now = Moment.AddMinutes(5);

    /// <summary>A zone five hours west of UTC, made by the test so no machine's time zone database decides a value.</summary>
    private static readonly TimeZoneInfo WestFive = TimeZoneInfo.CreateCustomTimeZone(
        "west-five-clock-and-ago", TimeSpan.FromHours(-5), "West Five", "West Five");

    /// <summary>
    /// The moment is said as its clock time in the zone it is given, then its age in parentheses:
    /// <c>15:10:04 (5 min ago)</c> for the fixed UTC zone.
    /// </summary>
    [Fact]
    public void TheClockAndItsAgeArePairedWithASpaceAndParentheses() =>
        Assert.Equal("15:10:04 (5 min ago)", TimeText.ClockAndAgo(Moment, Now, TimeZoneInfo.Utc));

    /// <summary>
    /// The age inside the parentheses is <see cref="TimeText.Ago"/>'s: <c>just now</c> while the moment is under a
    /// minute old, and <c>just now</c> still when it stands ahead of the clock.
    /// </summary>
    [Fact]
    public void TheAgeIsJustNowUnderAMinuteAndForAMomentAheadOfTheClock()
    {
        Assert.Equal("15:10:04 (just now)", TimeText.ClockAndAgo(Moment, Moment.AddSeconds(30), TimeZoneInfo.Utc));
        Assert.Equal("15:10:34 (just now)", TimeText.ClockAndAgo(Moment.AddSeconds(30), Moment, TimeZoneInfo.Utc));
    }

    /// <summary>
    /// The clock is converted to the zone it is given, the way <see cref="TimeText.Clock" /> does: the same moment
    /// that is 15:10:04 in UTC is 10:10:04 five hours west.
    /// </summary>
    [Fact]
    public void TheClockIsConvertedToTheZoneItIsGiven()
    {
        Assert.Equal("10:10:04 (5 min ago)", TimeText.ClockAndAgo(Moment, Now, WestFive));

        // A moment written in an offset of its own is shown in the viewer's zone, not the one it came in.
        var arrived = new DateTimeOffset(2026, 10, 5, 3, 10, 4, TimeSpan.FromHours(2));

        Assert.Equal("20:10:04 (5 min ago)", TimeText.ClockAndAgo(arrived, arrived.AddMinutes(5), WestFive));
    }

    /// <summary>
    /// <see cref="ClusterText.AsOf" /> is the word <c>as of</c> before the pairing: the same moment, the same words,
    /// so the two can never drift apart.
    /// </summary>
    [Fact]
    public void TheAsOfOfTheClusterTextIsAsOfBeforeTheClockAndAgo()
    {
        Assert.Equal("as of " + TimeText.ClockAndAgo(Moment, Now, TimeZoneInfo.Utc), ClusterText.AsOf(Moment, Now, TimeZoneInfo.Utc));
        Assert.Equal("as of " + TimeText.ClockAndAgo(Moment, Now, WestFive), ClusterText.AsOf(Moment, Now, WestFive));
        Assert.Equal("as of 15:10:04 (5 min ago)", ClusterText.AsOf(Moment, Now, TimeZoneInfo.Utc));
    }

    /// <summary>
    /// The stale assessment says when the collector last wrote as the pairing: the headline ends with
    /// <see cref="TimeText.ClockAndAgo" /> of the moment the status file was written, and nowhere else in the
    /// headline is the clock retyped.
    /// </summary>
    [Fact]
    public void TheStaleHeadlineEndsWithTheClockAndAgoOfTheMomentWritten()
    {
        var generated = ClusterFixture.Generated;
        var now = generated.AddMinutes(12).AddSeconds(4);

        var assessment = ClusterAssessment.Live(ClusterFixture.Read(ClusterFixture.SampleStatus), null, now, TimeZoneInfo.Utc);

        Assert.Equal(ClusterState.Unreachable, assessment.State);
        Assert.Equal("The collector in the cluster last wrote " + TimeText.ClockAndAgo(generated, now, TimeZoneInfo.Utc), assessment.Headline);
        Assert.EndsWith(TimeText.ClockAndAgo(generated, now, TimeZoneInfo.Utc), assessment.Headline);
        Assert.Equal("The collector in the cluster last wrote 20:15:30 (12 min ago)", assessment.Headline);
    }
}
