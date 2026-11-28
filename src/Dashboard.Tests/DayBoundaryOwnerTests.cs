using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// #2401: the "hours until two days, then days" boundary has one home, <see cref="TimeText" />'s internal
/// <c>HoursUntilDays</c>, which <see cref="DeploymentText.Age" /> and <see cref="DeliveryText.LeadTime" /> alias. The
/// app declares no <c>InternalsVisibleTo</c>, so the constant is reached by reflection, and the three sayers are
/// pinned to turn from hours to days at the same length.
/// </summary>
public class DayBoundaryOwnerTests
{
    private static readonly TimeSpan TwoDays = TimeSpan.FromHours(48);

    private static readonly TimeSpan JustUnderTwoDays = TwoDays - TimeSpan.FromTicks(1);

    [Fact]
    public void TheBoundaryIsAnInternalConstOfTimeText()
    {
        var field = typeof(TimeText).GetField("HoursUntilDays", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field!.IsLiteral);
        Assert.False(field.IsPublic);
        Assert.Null(typeof(TimeText).GetField("HoursUntilDays", BindingFlags.Public | BindingFlags.Static));
        Assert.Equal(typeof(double), field.FieldType);
        Assert.Equal(48d, (double)field.GetRawConstantValue()!);
    }

    [Fact]
    public void TimeTextSpanTurnsToDaysAtTwoDays()
    {
        Assert.Equal("47 h", TimeText.Span(JustUnderTwoDays));
        Assert.Equal("2 d", TimeText.Span(TwoDays));
    }

    [Fact]
    public void DeploymentAgeTurnsToDaysAtTwoDays()
    {
        Assert.Equal("47 h", DeploymentText.Age(JustUnderTwoDays));
        Assert.Equal("2 d", DeploymentText.Age(TwoDays));
    }

    [Fact]
    public void DeliveryLeadTimeTurnsToDaysAtTwoDays()
    {
        Assert.Equal("47.9 h", DeliveryText.LeadTime(47.9));
        Assert.Equal("2 d", DeliveryText.LeadTime(48));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(60)]
    public void TheThreeSayersAgreeOnTheUnitAroundTheBoundary(int minutesFromBoundary)
    {
        var before = TwoDays - TimeSpan.FromMinutes(minutesFromBoundary);
        var after = TwoDays + TimeSpan.FromMinutes(minutesFromBoundary);

        Assert.EndsWith(" h", TimeText.Span(before));
        Assert.EndsWith(" h", DeploymentText.Age(before));
        Assert.EndsWith(" h", DeliveryText.LeadTime(before.TotalHours));
        Assert.EndsWith(" d", TimeText.Span(after));
        Assert.EndsWith(" d", DeploymentText.Age(after));
        Assert.EndsWith(" d", DeliveryText.LeadTime(after.TotalHours));
    }
}
