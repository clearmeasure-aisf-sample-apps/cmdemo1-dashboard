using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="TimeText.MinuteClockFormat" /> is the one owner of the time-of-day format <c>"HH:mm"</c>: the three
/// TimeText formats and the three DeploymentActivity formats all read it, so none of them can drift apart. Pinned
/// here are the owner's value, its compile-time const nature, the TimeText and DeploymentActivity words that depend
/// on it, and a source scan that the quoted literal lives in exactly one const in <c>src/Dashboard</c>.
/// </summary>
public class MinuteClockFormatOwnershipTests
{
    // ---------------------------------------------------------------- the owner's value

    /// <summary><see cref="TimeText.MinuteClockFormat" /> is the time of day to the minute.</summary>
    [Fact]
    public void TimeTextMinuteClockFormatIsTheHourAndMinute() =>
        Assert.Equal("HH:mm", TimeText.MinuteClockFormat);

    /// <summary>
    /// <see cref="TimeText.MinuteClockFormat" /> is a compile-time const: internal, so pinned by reflection through the
    /// app's <c>InternalsVisibleTo</c>, and the three TimeText formats built from it stay compile-time consts.
    /// </summary>
    [Fact]
    public void TimeTextMinuteClockFormatIsACompileTimeConst()
    {
        var field = typeof(TimeText).GetField("MinuteClockFormat", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, "TimeText.MinuteClockFormat is a compile-time const.");
        Assert.Equal("HH:mm", field.GetValue(null));
    }

    // ---------------------------------------------------------------- the derived words

    /// <summary><see cref="TimeText.Clock" /> still writes <c>HH:mm:ss</c>: <c>22:00:00</c> in a fixed zone.</summary>
    [Fact]
    public void TimeTextClockKeepsItsExactWords()
    {
        var time = new DateTimeOffset(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);
        var utc = TimeZoneInfo.FindSystemTimeZoneById("UTC");

        Assert.Equal("22:00:00", TimeText.Clock(time, utc));
    }

    /// <summary>
    /// <see cref="DeploymentActivity.When" /> says the time of day to the minute: <c>19:00</c> on the same day,
    /// <c>Sun 19:00</c> within the week, <c>12 Oct 19:00</c> beyond it, in a fixed zone.
    /// </summary>
    [Fact]
    public void DeploymentActivityWhenKeepsItsExactWords()
    {
        var utc = TimeZoneInfo.FindSystemTimeZoneById("UTC");
        var now = new DateTimeOffset(2026, 10, 1, 12, 0, 0, TimeSpan.Zero);
        var sameDay = new DateTimeOffset(2026, 10, 1, 19, 0, 0, TimeSpan.Zero);
        var withinWeek = new DateTimeOffset(2026, 10, 4, 19, 0, 0, TimeSpan.Zero);
        var beyondWeek = new DateTimeOffset(2026, 10, 12, 19, 0, 0, TimeSpan.Zero);

        Assert.Equal("19:00", DeploymentActivity.When(sameDay, now, utc));
        Assert.Equal("Sun 19:00", DeploymentActivity.When(withinWeek, now, utc));
        Assert.Equal("12 Oct 19:00", DeploymentActivity.When(beyondWeek, now, utc));
    }

    // ---------------------------------------------------------------- the source guard

    /// <summary>
    /// The quoted literal <c>"HH:mm"</c> appears in exactly one file under <c>src/Dashboard</c>:
    /// <see cref="TimeText.MinuteClockFormat" />. The three TimeText formats and the three DeploymentActivity formats
    /// read the owner and hold no second copy.
    /// </summary>
    [Fact]
    public void TheHourAndMinuteLiteralStaysInOneConst()
    {
        var files = TestPaths.FilesSaying("\"HH:mm\"", null, "cs");

        Assert.Equal(["TimeText.cs"], files);
    }
}
