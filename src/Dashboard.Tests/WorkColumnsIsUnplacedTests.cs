using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The one home of the rule "this column is neither one of the board's nor Done":
/// <see cref="WorkColumns" />'s internal <c>IsUnplaced</c>. The app declares no <c>InternalsVisibleTo</c>, so the
/// member is reached by reflection the way <c>WorkBoardWordsTests</c> and <c>WorkItemsTextConcernHomesTests</c> do,
/// and the agreement of the three public doors is checked on the rows, groups and counts they each give.
/// </summary>
public class WorkColumnsIsUnplacedTests
{
    private static readonly MethodInfo IsUnplaced = typeof(WorkColumns)
        .GetMethod("IsUnplaced", BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly)!;

    private static WorkItem Item(int number, string? column) =>
        new(new WorkItemIdentity(number, $"Item {number}", null, null, column), [], null, null, [], [], null, WorkItemEnvironments.None, null);

    private static bool Ask(string? column) => (bool)IsUnplaced.Invoke(null, [column])!;

    [Fact]
    public void TheRuleLivesOnTheColumnsOfTheBoardAndIsAnInternalStaticQuestionOfText()
    {
        Assert.NotNull(IsUnplaced);
        Assert.True(IsUnplaced.IsAssembly);
        Assert.True(IsUnplaced.IsStatic);
        Assert.Equal(typeof(bool), IsUnplaced.ReturnType);
        Assert.Single(IsUnplaced.GetParameters());
        Assert.Equal(typeof(string), IsUnplaced.GetParameters()[0].ParameterType);
        Assert.False(IsUnplaced.GetParameters()[0].ParameterType.IsValueType);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Parked")]
    [InlineData(" Review ")]
    public void ABlankOrUnknownColumnIsUnplaced(string? column) => Assert.True(Ask(column));

    [Fact]
    public void TheWordUnplacedItselfIsUnplacedBecauseItIsNotOneOfTheBoardsColumns()
    {
        Assert.DoesNotContain(WorkColumns.Unplaced, WorkColumns.Order);
        Assert.True(Ask(WorkColumns.Unplaced));
        Assert.True(Ask("unplaced"));
        Assert.True(Ask("UNPLACED"));
    }

    [Theory]
    [InlineData("Todo")]
    [InlineData("In Progress")]
    [InlineData("Review")]
    [InlineData("Merged")]
    [InlineData("TDD")]
    [InlineData("UAT")]
    [InlineData("Done")]
    [InlineData("todo")]
    [InlineData("in progress")]
    [InlineData("review")]
    [InlineData("merged")]
    [InlineData("tdd")]
    [InlineData("uat")]
    [InlineData("done")]
    [InlineData("TODO")]
    [InlineData("IN PROGRESS")]
    [InlineData("REVIEW")]
    [InlineData("MERGED")]
    [InlineData("DONE")]
    public void EveryNameOfTheBoardIsKnownOrDoneAndSoNotUnplacedInAnyCase(string column) => Assert.False(Ask(column));

    [Fact]
    public void TheThreeDoorsOfTheWorkPageCountTheSameUnplacedItems()
    {
        WorkItem[] items =
        [
            Item(1, null),
            Item(2, "Parked"),
            Item(3, " Review "),
            Item(4, WorkColumns.Unplaced),
            Item(5, WorkColumns.Todo),
            Item(6, WorkColumns.Done),
        ];

        var botUnplaced = WorkBotText.FromItems(items).WipByColumn;
        var fromBot = botUnplaced.Count == 0 ? 0 : botUnplaced.Where(pair => !WorkColumns.IsKnown(pair.Key)).Sum(pair => pair.Value);
        var wipRow = WorkItemsText.Wip(WorkItemsStats.Empty, items).FirstOrDefault(row => row.Column == WorkColumns.Unplaced);
        var activeGroup = WorkItemsText.Active(items).FirstOrDefault(group => group.Column == WorkColumns.Unplaced);

        Assert.Equal(4, fromBot);
        Assert.NotNull(wipRow);
        Assert.Equal(4, wipRow!.Count);
        Assert.NotNull(activeGroup);
        Assert.Equal(4, activeGroup!.Items.Count);
        Assert.Equal([1, 2, 3, 4], activeGroup!.Items.Select(item => item.Identity.Number));
    }

    [Fact]
    public void NoneOfTheThreeDoorsNamesUnplacedWhenNothingIsUnplaced()
    {
        WorkItem[] items =
        [
            Item(1, WorkColumns.Todo),
            Item(2, WorkColumns.Review),
            Item(3, WorkColumns.Done),
        ];

        Assert.DoesNotContain(WorkBotText.FromItems(items).WipByColumn, pair => WorkColumns.Same(pair.Key, WorkColumns.Unplaced));
        Assert.DoesNotContain(WorkItemsText.Wip(WorkItemsStats.Empty, items), row => row.Column == WorkColumns.Unplaced);
        Assert.DoesNotContain(WorkItemsText.Active(items), group => group.Column == WorkColumns.Unplaced);
    }
}
