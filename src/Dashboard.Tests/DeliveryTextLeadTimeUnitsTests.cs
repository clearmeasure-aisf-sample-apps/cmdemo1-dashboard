using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// The unit boundaries and conversions of <see cref="DeliveryText.LeadTime" /> pinned at the edges the method
/// changes units on: minutes under an hour, hours under two days, days beyond that - and the one-hour boundary of
/// <see cref="DeploymentText.Age" />, where a minute under an hour and a minute at an hour each keep their own unit.
/// </summary>
public class DeliveryTextLeadTimeUnitsTests
{
    /// <summary>
    /// Under an hour the minutes are rounded to a whole minute: 0.5 h is 30 min, 0.999 h rounds to 60 min.
    /// </summary>
    [Theory]
    [InlineData(0.5, "30 min")]
    [InlineData(0.999, "60 min")]
    public void LeadTimeSaysMinutesUnderAnHour(double hours, string expected) =>
        Assert.Equal(expected, DeliveryText.LeadTime(hours));

    /// <summary>
    /// At and above one hour the lead time is said in hours to the tenth: 1.0 h keeps no decimal, 5.2 h keeps its
    /// tenth, and 47.9 h stays in hours just under the two-days boundary.
    /// </summary>
    [Theory]
    [InlineData(1.0, "1 h")]
    [InlineData(5.2, "5.2 h")]
    [InlineData(47.9, "47.9 h")]
    public void LeadTimeSaysHoursUpToTwoDays(double hours, string expected) =>
        Assert.Equal(expected, DeliveryText.LeadTime(hours));

    /// <summary>
    /// At and above two days the lead time is said in days to the tenth: 48 h is 2 d, 84 h is 3.5 d.
    /// </summary>
    [Theory]
    [InlineData(48.0, "2 d")]
    [InlineData(84.0, "3.5 d")]
    public void LeadTimeSaysDaysBeyondTwoDays(double hours, string expected) =>
        Assert.Equal(expected, DeliveryText.LeadTime(hours));

    /// <summary>
    /// The one-hour boundary of <see cref="DeploymentText.Age" />: 59 minutes stays in minutes, 60 minutes
    /// rolls to an hour.
    /// </summary>
    [Theory]
    [InlineData(59, "59 min")]
    [InlineData(60, "1 h")]
    public void AgeCrossesTheOneHourBoundary(int minutes, string expected) =>
        Assert.Equal(expected, DeploymentText.Age(TimeSpan.FromMinutes(minutes)));
}
