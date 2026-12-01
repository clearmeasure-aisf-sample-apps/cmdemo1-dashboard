using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="TimeText.MinuteClockFormat" /> is the one owner of the time-of-day format <c>"HH:mm"</c>: the clock,
/// the date-and-time and ISO formats in <see cref="TimeText" />, and the three formats in
/// <see cref="DeploymentActivity" /> all read it, so none of them can drift apart. Pinned here are the owner's
/// value, its compile-time const-ness, the three <see cref="DeploymentActivity" /> reader consts through
/// reflection, the public output of <see cref="TimeText.Clock" /> and <see cref="DeploymentActivity.When" />,
/// and a source scan that the literal lives in exactly one file under <c>src/Dashboard</c>.
/// </summary>
public class MinuteClockFormatOwnershipTests
{
    // ---------------------------------------------------------------- the owner's value

    /// <summary><see cref="TimeText.MinuteClockFormat" /> is the 24-hour hour-and-minute format.</summary>
    [Fact]
    public void TimeTextMinuteClockFormatIsHHmm()
    {
        var field = typeof(TimeText).GetField("MinuteClockFormat", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.Equal("HH:mm", field.GetValue(null));
    }

    /// <summary>
    /// <see cref="TimeText.MinuteClockFormat" /> is a compile-time const, so every format built from it via constant
    /// interpolation is also a compile-time const with a value that does not change.
    /// </summary>
    [Fact]
    public void TimeTextMinuteClockFormatIsACompileTimeConst()
    {
        var field = typeof(TimeText).GetField("MinuteClockFormat", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, "TimeText.MinuteClockFormat is a compile-time const.");
        Assert.Equal("HH:mm", field.GetValue(null));
    }

    // ---------------------------------------------------------------- the TimeText formats

    /// <summary><see cref="TimeText.Clock" /> gives <c>22:00:00</c> for a fixed moment in UTC.</summary>
    [Fact]
    public void TimeTextClockGivesHHmmss()
    {
        var time = new DateTimeOffset(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);
        var utc = TimeZoneInfo.FindSystemTimeZoneById("UTC");

        Assert.Equal("22:00:00", TimeText.Clock(time, utc));
    }

    // ---------------------------------------------------------------- the DeploymentActivity readers

    /// <summary>
    /// <see cref="DeploymentActivity" />'s private <c>TimeOfDayFormat</c> reads <see cref="TimeText.MinuteClockFormat" />:
    /// pinned by reflection (the app declares <c>InternalsVisibleTo</c> for <c>Dashboard.Tests</c>).
    /// </summary>
    [Fact]
    public void DeploymentActivityTimeOfDayFormatReadsMinuteClockFormat()
    {
        var field = typeof(DeploymentActivity).GetField("TimeOfDayFormat", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, "DeploymentActivity.TimeOfDayFormat is a compile-time const.");
        Assert.Equal("HH:mm", field.GetValue(null));
    }

    /// <summary>
    /// <see cref="DeploymentActivity" />'s private <c>WeekdayFormat</c> reads <see cref="TimeText.MinuteClockFormat" />:
    /// <c>ddd HH:mm</c>.
    /// </summary>
    [Fact]
    public void DeploymentActivityWeekdayFormatReadsMinuteClockFormat()
    {
        var field = typeof(DeploymentActivity).GetField("WeekdayFormat", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, "DeploymentActivity.WeekdayFormat is a compile-time const.");
        Assert.Equal("ddd HH:mm", field.GetValue(null));
    }

    /// <summary>
    /// <see cref="DeploymentActivity" />'s private <c>DateFormat</c> reads <see cref="TimeText.MinuteClockFormat" />:
    /// <c>d MMM HH:mm</c>.
    /// </summary>
    [Fact]
    public void DeploymentActivityDateFormatReadsMinuteClockFormat()
    {
        var field = typeof(DeploymentActivity).GetField("DateFormat", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, "DeploymentActivity.DateFormat is a compile-time const.");
        Assert.Equal("d MMM HH:mm", field.GetValue(null));
    }

    // ---------------------------------------------------------------- DeploymentActivity.When output

    /// <summary>
    /// <see cref="DeploymentActivity.When" /> gives <c>19:00</c> for a moment on the same day, <c>Sun 19:00</c>
    /// within the week, and <c>12 Oct 19:00</c> beyond it, in a fixed zone.
    /// </summary>
    [Fact]
    public void DeploymentActivityWhenGivesTheExpectedWords()
    {
        var utc = TimeZoneInfo.FindSystemTimeZoneById("UTC");
        var now = new DateTimeOffset(2026, 10, 3, 12, 0, 0, TimeSpan.Zero); // Saturday

        // Same day: time of day only.
        var sameDay = new DateTimeOffset(2026, 10, 3, 19, 0, 0, TimeSpan.Zero);
        Assert.Equal("19:00", DeploymentActivity.When(sameDay, now, utc));

        // Within the week: day of the week and time.
        var withinWeek = new DateTimeOffset(2026, 10, 4, 19, 0, 0, TimeSpan.Zero); // Sunday
        Assert.Equal("Sun 19:00", DeploymentActivity.When(withinWeek, now, utc));

        // Beyond the week: date and time.
        var beyondWeek = new DateTimeOffset(2026, 10, 12, 19, 0, 0, TimeSpan.Zero);
        Assert.Equal("12 Oct 19:00", DeploymentActivity.When(beyondWeek, now, utc));
    }

    // ---------------------------------------------------------------- the source guard

    /// <summary>
    /// The literal <c>"HH:mm</c> appears in exactly one file under <c>src/Dashboard</c>: <see cref="TimeText" />.
    /// <see cref="DeploymentActivity" /> names the owner and holds no second copy.
    /// </summary>
    [Fact]
    public void TheHHmmLiteralStaysInOneFile()
    {
        var files = TestPaths.FilesSaying("\"HH:mm", null, "cs", "razor");

        Assert.Equal(["TimeText.cs"], files);
    }
}
