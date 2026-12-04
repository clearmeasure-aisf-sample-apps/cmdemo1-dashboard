namespace Dashboard.Tests;

/// <summary>
/// <see cref="WorkCostText.MeteredSum" /> is the one owner of the work items' metered sum: the work page's cost line
/// (<see cref="WorkCostText.Cost" />) and the stats total of <see cref="WorkBotText.FromItems" /> both read it, so the
/// two cannot disagree.
/// </summary>
public class WorkCostTextMeteredSumTests
{
    private static WorkItem Item(int number, double? costUsd = null) =>
        new(new WorkItemIdentity(number, $"Item {number}", null, null, "Done"), [], null, null, [], [], null, WorkItemEnvironments.None, costUsd);

    [Fact]
    public void NoItemsSumToZero() => Assert.Equal(0, WorkCostText.MeteredSum([]));

    [Fact]
    public void ItemsWithoutAmountsSumToZero() => Assert.Equal(0, WorkCostText.MeteredSum([Item(1), Item(2)]));

    [Fact]
    public void MixedItemsSumOnlyTheMeteredAmounts() =>
        Assert.Equal(3.75, WorkCostText.MeteredSum([Item(1, 1.25), Item(2), Item(3, 2.5)]), 10);

    [Fact]
    public void NullItemsAreRefusedByTheNameOfTheArgument() =>
        Assert.Equal("items", Assert.Throws<ArgumentNullException>(() => WorkCostText.MeteredSum(null!)).ParamName);

    [Fact]
    public void StatsFromMeteredItemsTotalTheMeteredSum()
    {
        IReadOnlyList<WorkItem> items = [Item(1, 4.0), Item(2), Item(3, 0.5)];

        var cost = WorkBotText.FromItems(items).Cost;

        Assert.NotNull(cost);
        Assert.Equal(WorkCostText.MeteredSum(items), cost.TotalUsd);
        Assert.Null(cost.Note);
    }

    [Fact]
    public void StatsFromUnmeteredItemsHaveNoCost() =>
        Assert.Null(WorkBotText.FromItems([Item(1), Item(2)]).Cost);

    [Fact]
    public void CostLineTotalsTheMeteredSumWhenNothingIsPublished()
    {
        IReadOnlyList<WorkItem> items = [Item(1, 3.0), Item(2), Item(3, 3.0)];

        Assert.Equal(6.0, WorkCostText.MeteredSum(items), 10);
        Assert.Equal("$2.00 per item · $6.00 total", WorkCostText.Cost(null, items));
    }
}
