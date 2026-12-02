using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="TimeText.MinuteClockFormat" /> is the one owner of the time-of-day format <c>"HH:mm"</c>: the clock, the
/// date-and-time, the ISO string, and every one of <see cref="DeploymentActivity.When" />'s three arms all read it, so
/// none of them can drift apart. Pinned here are the owner's value, its compile-time constness, the exact words the
/// public methods still produce, and a source scan that the literal lives in exactly one const in <c>src/Dashboard</c>.
/// </summary>
public class MinuteClockFormatOwnershipTests
{
    // ---------------------------------------------------------------- the owner's value

    /// <summary><see cref="TimeText.MinuteClockFormat" /> is the 24-hour time of day to the minute.</summary>
    [Fact]
    public void MinuteClockFormatIsHHmm() =>
        Assert.Equal("HH:mm", TimeText.MinuteClockFormat);

    /// <summary>
    /// <see cref="TimeText.MinuteClockFormat" /> is a compile-time const, so the three TimeText formats and the three
    /// DeploymentActivity arms built from it via constant interpolation are also compile-time consts with values that
    /// do not change.
    /// </summary>
    [Fact]
    public void MinuteClockFormatIsACompileTimeConst()
    {
        var field = typeof(TimeText).GetField("MinuteClockFormat", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, "TimeText.MinuteClockFormat is a compile-time const.");
        Assert.Equal("HH:mm", field.GetValue(null));
    }

    // ---------------------------------------------------------------- the public output

    /// <summary><see cref="TimeText.Clock" /> still produces the exact string it always has.</summary>
    [Fact]
    public void TimeTextClockKeepsItsExactWords()
    {
        var time = new DateTimeOffset(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);
        var utc = TimeZoneInfo.FindSystemTimeZoneById("UTC");

        Assert.Equal("22:00:00", TimeText.Clock(time, utc));
    }

    /// <summary>
    /// <see cref="DeploymentActivity.When" /> still says the time of day on the same day, the day of the week within a
    /// week, and the date beyond it — all through the owner, in a fixed zone.
    /// </summary>
    [Fact]
    public void DeploymentActivityWhenKeepsItsExactWords()
    {
        var utc = TimeZoneInfo.FindSystemTimeZoneById("UTC");
        var now = new DateTimeOffset(2026, 10, 5, 12, 0, 0, TimeSpan.Zero); // a Monday, in UTC.

        // Same day: time of day alone.
        Assert.Equal("19:00", DeploymentActivity.When(new DateTimeOffset(2026, 10, 5, 19, 0, 0, TimeSpan.Zero), now, utc));

        // Within the week: day of the week and the time.
        Assert.Equal("Sun 19:00", DeploymentActivity.When(new DateTimeOffset(2026, 10, 11, 19, 0, 0, TimeSpan.Zero), now, utc));

        // Beyond the week: the date and the time.
        Assert.Equal("12 Oct 19:00", DeploymentActivity.When(new DateTimeOffset(2026, 10, 12, 19, 0, 0, TimeSpan.Zero), now, utc));
    }

    // ---------------------------------------------------------------- the source guard

    /// <summary>
    /// The literal <c>"HH:mm"</c> appears in exactly one file under <c>src/Dashboard</c>:
    /// <see cref="TimeText.MinuteClockFormat" />. The reader files name the owner and hold no second copy.
    /// </summary>
    [Fact]
    public void TheTimeOfDayLiteralStaysInOneConst()
    {
        var files = TestPaths.FilesSaying("HH:mm", null, "cs");

        Assert.Equal(["TimeText.cs"], files);
    }
}
