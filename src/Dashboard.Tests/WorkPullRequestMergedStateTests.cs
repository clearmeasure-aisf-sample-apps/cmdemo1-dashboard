namespace Dashboard.Tests;

/// <summary>
/// The state value a merged pull request carries in <c>workitems.json</c>, named once as
/// <see cref="WorkPullRequest.MergedState" /> and read by <see cref="WorkItemsText.IsMerged" />, which
/// <see cref="WorkBotText.Merged" /> and the merged chip of the work rows both go through.
/// </summary>
public class WorkPullRequestMergedStateTests
{
    /// <summary>The value is the word the board file has always said: merged.</summary>
    [Fact]
    public void TheMergedStateIsTheFileSpelling()
    {
        Assert.Equal("merged", WorkPullRequest.MergedState);
    }

    /// <summary>The named value is merged however it is cased.</summary>
    [Fact]
    public void TheMergedStateIsMergedInAnyCase()
    {
        Assert.True(WorkItemsText.IsMerged(WorkPullRequest.MergedState));
        Assert.True(WorkItemsText.IsMerged(WorkPullRequest.MergedState.ToUpperInvariant()));
        Assert.True(WorkItemsText.IsMerged(WorkPullRequest.MergedState.ToLowerInvariant()));
    }

    /// <summary>A pull request that says only the merged state, with no merge time, is still merged to the bot.</summary>
    [Fact]
    public void APullInTheMergedStateWithoutAMergeTimeIsMerged()
    {
        var pull = new WorkPullRequest(1, null, WorkPullRequest.MergedState, null, null);

        Assert.Null(pull.MergedAt);
        Assert.True(WorkBotText.Merged(pull));
    }

    /// <summary>A pull request read from the file with state merged comes back carrying the named value.</summary>
    [Fact]
    public void APullParsedWithStateMergedCarriesTheMergedState()
    {
        var report = WorkItemsReport.Parse("""
            { "items": [ { "number": 2232, "prs": [ { "number": 2233, "state": "merged" } ] } ] }
            """)!;

        var pull = Assert.Single(Assert.Single(report.Items).PullRequests);
        Assert.Equal(WorkPullRequest.MergedState, pull.State);
        Assert.True(WorkItemsText.IsMerged(pull.State));
    }
}
