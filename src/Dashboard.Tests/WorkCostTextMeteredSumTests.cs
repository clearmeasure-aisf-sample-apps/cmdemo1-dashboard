namespace Dashboard.Tests;

/// <summary>
/// The one owner of the work items' metered cost: <see cref="WorkCostText.MeteredSum" /> beside
/// <see cref="WorkCostText.HasMeteredCost" />. The work page's cost line and the stats total
/// <see cref="WorkBotText.FromItems" /> builds both read these two, so they cannot drift apart.
/// </summary>
public sealed class WorkCostTextMeteredSumTests
{
    [Fact]
    public void AnEmptyListSumsToZero()
    {
        Assert.Equal(0, WorkCostText.MeteredSum([]));
    }

    [Fact]
    public void ItemsWithoutAmountsSumToZero()
    {
        WorkItem[] items = [WorkRecords.Item(number: 1, cost: null), WorkRecords.Item(number: 2, cost: null)];

        Assert.Equal(0, WorkCostText.MeteredSum(items));
        Assert.False(WorkCostText.HasMeteredCost(items));
    }

    [Fact]
    public void MixedItemsSumOnlyTheMeteredAmounts()
    {
        WorkItem[] items =
        [
            WorkRecords.Item(number: 1, cost: 2.25),
            WorkRecords.Item(number: 2, cost: null),
            WorkRecords.Item(number: 3, cost: 4.5)
        ];

        Assert.Equal(6.75, WorkCostText.MeteredSum(items));
        Assert.True(WorkCostText.HasMeteredCost(items));
    }

    [Fact]
    public void ANullListThrows()
    {
        Assert.Throws<ArgumentNullException>(() => WorkCostText.MeteredSum(null!));
    }

    [Fact]
    public void FromItemsTotalsTheMeteredSumWhenAnItemIsMetered()
    {
        WorkItem[] items = [WorkRecords.Item(number: 1, cost: 3.0), WorkRecords.Item(number: 2, cost: null)];

        var cost = WorkBotText.FromItems(items).Cost;

        Assert.NotNull(cost);
        Assert.Equal(WorkCostText.MeteredSum(items), cost.TotalUsd);
        Assert.Null(cost.Note);
    }

    [Fact]
    public void FromItemsHasNoCostWhenNoItemIsMetered()
    {
        WorkItem[] items = [WorkRecords.Item(number: 1, cost: null), WorkRecords.Item(number: 2, cost: null)];

        Assert.Null(WorkBotText.FromItems(items).Cost);
    }
}
