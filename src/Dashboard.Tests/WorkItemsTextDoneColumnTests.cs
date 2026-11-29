namespace Dashboard.Tests;

/// <summary>
/// The Recently done section of the work board: its heading id comes from the same <see cref="WorkItemsText.ColumnId" />
/// rule as the active columns, and its heading words live on <see cref="WorkItemsText" />. Fixed inputs only.
/// </summary>
public class WorkItemsTextDoneColumnTests
{
    [Fact]
    public void TheDoneHeadingIdIsWorkColDone() =>
        Assert.Equal("work-col-done", WorkItemsText.DoneColumnId);

    [Fact]
    public void TheDoneHeadingIdIsTheColumnIdOfDone() =>
        Assert.Equal(WorkItemsText.DoneColumnId, WorkItemsText.ColumnId(WorkColumns.Done));

    [Fact]
    public void NoActiveColumnSharesTheDoneHeadingId() =>
        Assert.DoesNotContain(WorkItemsText.DoneColumnId, WorkColumns.Active.Select(WorkItemsText.ColumnId));

    [Fact]
    public void TheDoneHeadingSaysRecentlyDone() =>
        Assert.Equal("Recently done", WorkItemsText.RecentlyDoneHeading);
}
