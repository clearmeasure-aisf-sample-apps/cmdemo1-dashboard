using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The one owners of the time-unit facts behind <see cref="TimeText.Span" />'s boundaries: the BCL's
/// <see cref="TimeSpan.SecondsPerMinute" />, <see cref="TimeSpan.MinutesPerHour" /> and
/// <see cref="TimeSpan.HoursPerDay" />. <c>TimeText</c> keeps its private names
/// <c>SecondsUntilMinutes</c> and <c>MinutesUntilHours</c> and its internal <c>HoursUntilDays</c>, but reads the
/// values from the BCL - one minute, then two of the next unit - the way <c>DeliveryText.LeadTime</c> reads
/// <see cref="TimeSpan.MinutesPerHour" /> and <see cref="TimeSpan.HoursPerDay" />, and
/// <c>DeploymentText.MinutesBeforeHours</c> reads <c>(int)TimeSpan.MinutesPerHour</c>. The app declares no
/// <c>InternalsVisibleTo</c>, so the private consts are pinned by reflection, and the source guard asserts no
/// hand-rolled <c>60</c>, <c>120</c> or <c>48</c> literal remains in a const declaration.
/// </summary>
public class TimeTextSpanBoundaryOwnerTests
{
    private static FieldInfo Field(string name) =>
        typeof(TimeText).GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!;

    // ---------------------------------------------------------------- the owner reads

    /// <summary>
    /// <c>SecondsUntilMinutes</c> is a compile-time const that reads the BCL's
    /// <see cref="TimeSpan.SecondsPerMinute" />: the value is the BCL's, not a hand-rolled literal.
    /// </summary>
    [Fact]
    public void TheSecondsUntilMinutesReadsTheBclOwner()
    {
        var field = Field("SecondsUntilMinutes");
        Assert.True(field.IsLiteral, "TimeText.SecondsUntilMinutes is a compile-time const.");
        Assert.Equal((double)TimeSpan.SecondsPerMinute, field.GetValue(null));
    }

    /// <summary>
    /// <c>MinutesUntilHours</c> is a compile-time const that reads two of the BCL's
    /// <see cref="TimeSpan.MinutesPerHour" />: the "until two of the next" rule, not a hand-rolled literal.
    /// </summary>
    [Fact]
    public void TheMinutesUntilHoursReadsTheBclOwner()
    {
        var field = Field("MinutesUntilHours");
        Assert.True(field.IsLiteral, "TimeText.MinutesUntilHours is a compile-time const.");
        Assert.Equal(2 * (double)TimeSpan.MinutesPerHour, field.GetValue(null));
    }

    /// <summary>
    /// <c>HoursUntilDays</c> stays an internal compile-time const that reads two of the BCL's
        /// <see cref="TimeSpan.HoursPerDay" />: the value is the BCL's, not a hand-rolled literal, and
    /// <c>DeploymentText</c> and <c>DeliveryText</c> keep reading it unchanged.
    /// </summary>
    [Fact]
    public void TheHoursUntilDaysReadsTheBclOwner()
    {
        var field = Field("HoursUntilDays");
        Assert.True(field.IsLiteral, "TimeText.HoursUntilDays is a compile-time const.");
        Assert.Equal(2 * (double)TimeSpan.HoursPerDay, field.GetValue(null));
    }

    // ---------------------------------------------------------------- source guard

    /// <summary>
    /// <c>TimeText.cs</c> names the three BCL owners and holds no hand-rolled <c>60</c>, <c>120</c> or
    /// <c>48</c> const declaration: the facts are read from the BCL, the way <c>DeliveryText</c> and
    /// <c>DeploymentText</c> do.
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

    // ---------------------------------------------------------------- behavior pins

    /// <summary>
    /// The roll-up edges of <see cref="TimeText.Span" /> are unchanged by reading the boundaries from the BCL:
    /// just under a minute stays seconds, a full minute rolls up, just under two hours stays minutes, and a full
    /// two hours rolls up to an hour.
    /// </summary>
    [Fact]
    public void TheSpanSaysTheUnitUntilTwoOfTheNext()
    {
        Assert.Equal("59 s", TimeText.Span(TimeSpan.FromSeconds(59.9)));
        Assert.Equal("1 min", TimeText.Span(TimeSpan.FromSeconds(60)));
        Assert.Equal("119 min", TimeText.Span(TimeSpan.FromMinutes(119)));
        Assert.Equal("2 h", TimeText.Span(TimeSpan.FromMinutes(120)));
    }
}
