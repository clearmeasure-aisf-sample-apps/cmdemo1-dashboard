namespace Dashboard.Tests;

/// <summary>
/// The middle period word of a cost line — <c>in 7 days</c> — reads the week's window from
/// <see cref="AvailabilityText.WeekWindow" />, so the cost line and the availability line are pinned to one owner
/// and cannot drift apart (#3058).
/// </summary>
public class CostTextWeekWindowOwnerTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 7, 1, 30, 0, TimeSpan.Zero);

    /// <summary>
    /// The middle <see cref="CostPart.Period"/> is exactly <c>"in " + AvailabilityText.WeekWindow</c>, so a rename
    /// of the window word in its owner changes both lines at once.
    /// </summary>
    [Fact]
    public void TheMiddlePeriodIsTheInLeadPlusTheWeekWindow()
    {
        var amounts = new CostAmounts(1.52, 9.80, 11.02);
        var parts = CostText.Parts(amounts, "USD", new DateOnly(2026, 10, 6), Now);

        Assert.Equal(3, parts.Count);
        Assert.Equal("in " + AvailabilityText.WeekWindow, parts[1].Period);
    }

    /// <summary>
    /// The rendered line still says <c>in 7 days</c> byte-for-byte, unchanged from before the refactor.
    /// </summary>
    [Fact]
    public void TheLineStillRendersInSevenDays()
    {
        var amounts = new CostAmounts(1.52, 9.80, 11.02);
        var report = new CostReport(
            new DateTimeOffset(2026, 10, 6, 23, 0, 0, TimeSpan.Zero),
            "USD",
            new DateOnly(2026, 10, 6),
            null,
            [new CostEntry("uat", amounts, [])]);

        var line = CostText.Line(amounts, report, Now);
        Assert.Contains("in 7 days", line, StringComparison.Ordinal);
    }
}
