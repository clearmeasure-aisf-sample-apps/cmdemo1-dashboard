using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The three roll-up boundaries of <see cref="TimeText.Span" /> read their time facts from the BCL's
/// <see cref="TimeSpan" /> owners: <see cref="TimeSpan.SecondsPerMinute" /> for the second-to-minute boundary,
/// <see cref="TimeSpan.MinutesPerHour" /> times <see cref="TimeText.UnitsBeforeRollUp" /> for the minute-to-hour
/// boundary, and <see cref="TimeSpan.HoursPerDay" /> times <see cref="TimeText.UnitsBeforeRollUp" /> for the
/// hour-to-day boundary. The app declares no <c>InternalsVisibleTo</c>, so the two private consts are reached by
/// reflection, and the source guard asserts the BCL names are present and the hand-rolled <c>60</c>, <c>120</c>
/// and <c>48</c> literals are gone. The values stay exactly 60, 120 and 48, so <c>Span</c> says the same strings
/// it always did.
/// </summary>
public class TimeTextSpanBoundaryOwnerTests
{
    // ---------------------------------------------------------------- the owner reads

    /// <summary>
    /// The seconds-to-minutes boundary is a compile-time const that reads the BCL's <see cref="TimeSpan.SecondsPerMinute" />:
    /// the value is the BCL's, not a hand-rolled literal.
    /// </summary>
    [Fact]
    public void SecondsUntilMinutesReadsTheBclOwner()
    {
        var field = typeof(TimeText).GetField("SecondsUntilMinutes", BindingFlags.NonPublic | BindingFlags.Static)!;

        Assert.True(field.IsLiteral, "TimeText.SecondsUntilMinutes is a compile-time const.");
        Assert.False(field.IsPublic);
        Assert.Equal(typeof(double), field.FieldType);
        Assert.Equal(TimeSpan.SecondsPerMinute, (double)field.GetValue(null)!);
    }

    /// <summary>
    /// The minutes-to-hours boundary is a compile-time const that reads the BCL's <see cref="TimeSpan.MinutesPerHour" />
    /// times the two-unit rule: two hours, not a hand-rolled 120.
    /// </summary>
    [Fact]
    public void MinutesUntilHoursReadsTheBclOwner()
    {
        var field = typeof(TimeText).GetField("MinutesUntilHours", BindingFlags.NonPublic | BindingFlags.Static)!;

        Assert.True(field.IsLiteral, "TimeText.MinutesUntilHours is a compile-time const.");
        Assert.False(field.IsPublic);
        Assert.Equal(typeof(double), field.FieldType);
        Assert.Equal(2 * (double)TimeSpan.MinutesPerHour, (double)field.GetValue(null)!);
    }

    /// <summary>
    /// The hours-to-days boundary is a compile-time const that reads the BCL's <see cref="TimeSpan.HoursPerDay" />
    /// times the two-unit rule: two days, not a hand-rolled 48. It stays an internal const, so the day boundary's
    /// <see cref="DayBoundaryOwnerTests" /> pins are unchanged.
    /// </summary>
    [Fact]
    public void HoursUntilDaysReadsTheBclOwner()
    {
        var field = typeof(TimeText).GetField("HoursUntilDays", BindingFlags.NonPublic | BindingFlags.Static)!;

        Assert.True(field.IsLiteral, "TimeText.HoursUntilDays is a compile-time const.");
        Assert.False(field.IsPublic);
        Assert.Equal(typeof(double), field.FieldType);
        Assert.Equal(2 * (double)TimeSpan.HoursPerDay, (double)field.GetValue(null)!);
    }

    /// <summary>
    /// The named rule itself is a compile-time const with value two: the "two of the next unit" boundary rule
    /// <see cref="TimeText.Span" /> documents.
    /// </summary>
    [Fact]
    public void UnitsBeforeRollUpIsTwo()
    {
        var field = typeof(TimeText).GetField("UnitsBeforeRollUp", BindingFlags.NonPublic | BindingFlags.Static)!;

        Assert.True(field.IsLiteral, "TimeText.UnitsBeforeRollUp is a compile-time const.");
        Assert.Equal(typeof(double), field.FieldType);
        Assert.Equal(2d, (double)field.GetValue(null)!);
    }

    // ---------------------------------------------------------------- source guard

    /// <summary>
    /// <c>TimeText.cs</c> names the BCL owners and holds no hand-rolled boundary literal: the seconds boundary reads
    /// <c>TimeSpan.SecondsPerMinute</c>, the minutes boundary reads <c>TimeSpan.MinutesPerHour</c> and the days
    /// boundary reads <c>TimeSpan.HoursPerDay</c>.
    /// </summary>
    [Fact]
    public void TimeTextNamesTheBclOwnersAndHoldsNoHandRolledLiteral()
    {
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Health", "TimeText.cs"));

        Assert.Contains("TimeSpan.SecondsPerMinute", source, StringComparison.Ordinal);
        Assert.Contains("TimeSpan.MinutesPerHour", source, StringComparison.Ordinal);
        Assert.Contains("TimeSpan.HoursPerDay", source, StringComparison.Ordinal);
        Assert.DoesNotContain("SecondsUntilMinutes = 60", source, StringComparison.Ordinal);
        Assert.DoesNotContain("MinutesUntilHours = 120", source, StringComparison.Ordinal);
        Assert.DoesNotContain("HoursUntilDays = 48", source, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- behaviour pins

    /// <summary>
    /// Reading the factors from the BCL changes nothing that <see cref="TimeText.Span" /> says at each edge:
    /// one tick short of a minute is still <c>59 s</c>, a whole minute is <c>1 min</c>; two hours short a minute is
    /// still <c>119 min</c>, two hours is <c>2 h</c>. The boundary the unit rolls over is unchanged.
    /// </summary>
    [Fact]
    public void SpanKeepsItsEdgesWhenTheFactorsAreReadFromTheBcl()
    {
        Assert.Equal("59 s", TimeText.Span(TimeSpan.FromSeconds(59.9)));
        Assert.Equal("1 min", TimeText.Span(TimeSpan.FromSeconds(60)));
        Assert.Equal("119 min", TimeText.Span(TimeSpan.FromMinutes(119)));
        Assert.Equal("2 h", TimeText.Span(TimeSpan.FromMinutes(120)));
    }
}
