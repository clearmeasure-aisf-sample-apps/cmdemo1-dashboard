namespace Dashboard.Tests;

/// <summary>
/// The middle period of a cost line is not retyped: it is <c>in </c> plus the week's window word, read from
/// <see cref="AvailabilityText.WeekWindow" /> - the one owner of the week's words, so the cost line and the
/// availability line can never drift apart on the same seven-day span. Pinned here: the middle
/// <see cref="CostPart.Period" /> of <see cref="CostText.Parts" /> equals <c>in </c> plus
/// <see cref="AvailabilityText.WeekWindow" />, whatever day the file names or the rendering stands on.
/// </summary>
public class CostTextWeekWindowOwnerTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void TheMiddlePeriodIsTheInLeadBesideTheAvailabilityWeekWindow()
    {
        var amounts = new CostAmounts(1.52, 9.80, 11.02);
        var middle = CostText.Parts(amounts, "USD", new DateOnly(2026, 11, 25), Now)[1];

        Assert.Equal($"in {AvailabilityText.WeekWindow}", middle.Period);
    }

    [Fact]
    public void TheMiddlePeriodIsTheInLeadBesideTheAvailabilityWeekWindowWhenTheFileNamesNoDay()
    {
        var amounts = new CostAmounts(1.52, 9.80, 11.02);
        var middle = CostText.Parts(amounts, "USD", null, Now)[1];

        Assert.Equal($"in {AvailabilityText.WeekWindow}", middle.Period);
    }
}
