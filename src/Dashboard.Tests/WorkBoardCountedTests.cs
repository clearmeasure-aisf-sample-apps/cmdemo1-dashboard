namespace Dashboard.Tests;

/// <summary>
/// <see cref="WorkBoard.Counted"/>, the one item-counted work-in-progress tally: the board's strip and the bot-derived
/// <see cref="WorkItemsStats.WipByColumn"/> both read it, so they cannot disagree.
/// </summary>
public class WorkBoardCountedTests
{
    private static WorkItem Item(int? number, string? column = null) =>
        new(new WorkItemIdentity(number, $"Item {number}", null, null, column), [], null, null, [], [], null, WorkItemEnvironments.None, null);

    private static readonly IReadOnlyList<WorkItem> Mixed =
    [
        Item(1, "Todo"), Item(2, "todo"), Item(3, "IN PROGRESS"), Item(4, "Review"),
        Item(5, ""), Item(6, null), Item(7, "Blocked"), Item(8, "Done"), Item(9, "done"),
    ];

    [Fact]
    public void EveryActiveColumnGetsARowInBoardOrderEvenWhenNothingIsInIt()
    {
        var rows = WorkBoard.Counted([Item(1, "Review"), Item(2, "Done")]);

        Assert.Equal(WorkColumns.Active, rows.Select(row => row.Column));
        Assert.Equal([0, 0, 1, 0, 0, 0], rows.Select(row => row.Count));
    }

    [Fact]
    public void NoItemsGiveZeroRowsForTheActiveColumnsAndNoUnplacedRow()
    {
        var rows = WorkBoard.Counted([]);

        Assert.Equal(WorkColumns.Active, rows.Select(row => row.Column));
        Assert.All(rows, row => Assert.Equal(0, row.Count));
        Assert.DoesNotContain(rows, row => row.Column == WorkColumns.Unplaced);
    }

    [Fact]
    public void UnplacedIsAddedLastOnlyWhenAnItemIsOutsideTheBoardsColumns()
    {
        var rows = WorkBoard.Counted(Mixed);

        Assert.Equal([.. WorkColumns.Active, WorkColumns.Unplaced], rows.Select(row => row.Column));
        Assert.Equal([2, 1, 1, 0, 0, 0, 3], rows.Select(row => row.Count));
        Assert.DoesNotContain(rows, row => row.Column == WorkColumns.Done);
    }

    [Fact]
    public void FromItemsWipByColumnHoldsTheSamePairsAsTheBoardsTally()
    {
        var expected = WorkBoard.Counted(Mixed);

        var wip = WorkBotText.FromItems(Mixed).WipByColumn;

        Assert.Equal(expected.Select(row => (row.Column, row.Count)), wip.Select(pair => (pair.Key, pair.Value)));
        Assert.Equal(expected.Count, wip.Count);
        Assert.Equal(1, wip["in progress"]);
    }
}
