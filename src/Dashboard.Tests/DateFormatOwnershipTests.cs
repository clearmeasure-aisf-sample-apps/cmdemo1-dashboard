using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="TimeText.DateFormat" /> is the one owner of the calendar-date format <c>"yyyy-MM-dd"</c>: the cost day,
/// the work chart's week label, and the date part of the two TimeText formats all read it, so none of them can drift
/// apart. Pinned here are the owner's value, the two reader aliases, the week label through the chart's public
/// output, and a source scan that the literal lives in exactly one const in <c>src/Dashboard</c>.
/// </summary>
public class DateFormatOwnershipTests
{
    // ---------------------------------------------------------------- the owner's value

    /// <summary><see cref="TimeText.DateFormat" /> is the ISO calendar date.</summary>
    [Fact]
    public void TimeTextDateFormatIsTheIsoCalendarDate() =>
        Assert.Equal("yyyy-MM-dd", TimeText.DateFormat);

    /// <summary>
    /// <see cref="TimeText.DateFormat" /> is a compile-time const, so the two derived formats
    /// (<c>DateAndTimeFormat</c>, <c>IsoFormat</c>) built from it via constant interpolation are also compile-time
    /// consts with values that do not change.
    /// </summary>
    [Fact]
    public void TimeTextDateFormatIsACompileTimeConst()
    {
        var field = typeof(TimeText).GetField("DateFormat", BindingFlags.Public | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, "TimeText.DateFormat is a compile-time const.");
        Assert.Equal("yyyy-MM-dd", field.GetValue(null));
    }

    // ---------------------------------------------------------------- the derived formats

    /// <summary>
    /// <see cref="TimeText.DateAndTime" /> still produces the exact string it always has: the date part is
    /// <c>yyyy-MM-dd</c>, followed by the time and zone parts.
    /// </summary>
    [Fact]
    public void TimeTextDateAndTimeKeepsItsExactWords()
    {
        var time = new DateTimeOffset(2026, 10, 4, 17, 0, 0, TimeSpan.FromHours(-5));
        var utc = TimeZoneInfo.FindSystemTimeZoneById("UTC");

        // In UTC the instant is 2026-10-04 22:00 +00:00.
        Assert.Equal("2026-10-04 22:00 +00:00", TimeText.DateAndTime(time, utc));
    }

    /// <summary><see cref="TimeText.Iso" /> still writes <c>yyyy-MM-dd'T'HH:mm:ss'Z'</c>.</summary>
    [Fact]
    public void TimeTextIsoKeepsItsExactWords()
    {
        var time = new DateTimeOffset(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);

        Assert.Equal("2026-10-04T22:00:00Z", TimeText.Iso(time));
    }

    // ---------------------------------------------------------------- the readers

    /// <summary>
    /// <see cref="CostText.DayFormat" /> reads <see cref="TimeText.DateFormat" />: the two are equal, and the source
    /// of <c>CostReport.cs</c> names the owner.
    /// </summary>
    [Fact]
    public void CostTextDayFormatReadsTimeTextDateFormat()
    {
        Assert.Equal(TimeText.DateFormat, CostText.DayFormat);

        var source = File.ReadAllText(MarkupGuards.SourcePath("Health/CostReport.cs"));

        Assert.Contains("TimeText.DateFormat", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// <see cref="WorkWeekCharts" />'s private <c>WeekStartFormat</c> reads <see cref="TimeText.DateFormat" />:
    /// pinned by reflection (the app declares <c>InternalsVisibleTo</c> for <c>Dashboard.Tests</c>) and through the
    /// chart's public output.
    /// </summary>
    [Fact]
    public void WorkWeekChartsWeekStartFormatReadsTimeTextDateFormat()
    {
        var field = typeof(WorkWeekCharts).GetField("WeekStartFormat", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, "WorkWeekCharts.WeekStartFormat is a compile-time const.");
        Assert.Equal(TimeText.DateFormat, field.GetValue(null));
    }

    /// <summary>
    /// A week starting <c>2026-10-05T00:00Z</c> gives a bar label containing <c>Week of 2026-10-05</c>: the week
    /// label's date part is exactly <see cref="TimeText.DateFormat" />.
    /// </summary>
    [Fact]
    public void AWeekStartWrittenInDateFormatGivesTheExpectedLabel()
    {
        var weekStart = new DateTimeOffset(2026, 10, 5, 0, 0, 0, TimeSpan.Zero);
        var chart = WorkItemsText.Chart([new WorkWeek(weekStart, 3, 1)])!;

        Assert.Equal("Week of 2026-10-05", chart.Bars[0].Label);
        Assert.Contains("Week of 2026-10-05", chart.Bars[0].Title, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- the source guard

    /// <summary>
    /// The literal <c>"yyyy-MM-dd"</c> appears in exactly one <c>const</c> declaration in <c>src/Dashboard</c>:
    /// <see cref="TimeText.DateFormat" />. The two reader files name the owner and hold no second copy.
    /// </summary>
    [Fact]
    public void TheIsoDateLiteralStaysInOneConst()
    {
        var files = TestPaths.FilesSaying("\"yyyy-MM-dd\"", null, "cs");

        Assert.Equal(["TimeText.cs"], files);
    }
}
