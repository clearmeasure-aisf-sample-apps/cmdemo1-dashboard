namespace Dashboard.Tests;

/// <summary>
/// The work items' metered cost has one owner, <see cref="WorkCostText.MeteredSum"/>, beside
/// <see cref="WorkCostText.HasMeteredCost"/>; the stats total <see cref="WorkBotText.FromItems"/> builds reads both.
/// </summary>
public class WorkCostTextMeteredSumTests
{
    private static WorkItem Item(int number, double? cost = null) =>
        new(new WorkItemIdentity(number, $"Item {number}", null, null, null), [], null, null, [], [], null, WorkItemEnvironments.None, cost);

    [Fact]
    public void NoItemsSumToNothing() => Assert.Equal(0, WorkCostText.MeteredSum([]));

    [Fact]
    public void ItemsWithoutAmountsSumToNothing() => Assert.Equal(0, WorkCostText.MeteredSum([Item(1), Item(2)]));

    [Fact]
    public void OnlyTheMeteredAmountsAreSummed() =>
        Assert.Equal(3.75, WorkCostText.MeteredSum([Item(1, 1.25), Item(2), Item(3, 2.5)]), 10);

    [Fact]
    public void NoListOfItemsIsRefused() => Assert.Throws<ArgumentNullException>(() => WorkCostText.MeteredSum(null!));

    [Fact]
    public void TheStatsTotalIsTheMeteredSumWhenAnyItemIsMetered()
    {
        IReadOnlyList<WorkItem> items = [Item(1, 1.25), Item(2), Item(3, 2.5)];

        var cost = WorkBotText.FromItems(items).Cost;

        Assert.NotNull(cost);
        Assert.Equal(WorkCostText.MeteredSum(items), cost.TotalUsd);
        Assert.Null(cost.Note);
    }

    [Fact]
    public void TheStatsHaveNoCostWhenNoItemIsMetered()
    {
        IReadOnlyList<WorkItem> items = [Item(1), Item(2)];

        Assert.False(WorkCostText.HasMeteredCost(items));
        Assert.Null(WorkBotText.FromItems(items).Cost);
    }
}
