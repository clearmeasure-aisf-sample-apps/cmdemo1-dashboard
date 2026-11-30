namespace Dashboard.Tests;

/// <summary>
/// The page answer words <see cref="WorkPullRequest.PassedChecks"/>, <see cref="WorkPullRequest.FailedChecks"/> and
/// <see cref="WorkPullRequest.PendingChecks"/> are also accepted file words, so each maps to itself through the flat
/// <c>checks</c> form.
/// </summary>
public class WorkPullRequestPageWordAliasTests
{
    /// <summary>A flat <c>checks</c> word that names its own page answer gives that same answer back.</summary>
    [Theory]
    [InlineData(WorkPullRequest.PassedChecks)]
    [InlineData(WorkPullRequest.FailedChecks)]
    [InlineData(WorkPullRequest.PendingChecks)]
    public void EachPageAnswerWordMapsToItselfThroughTheFlatChecksForm(string answer)
    {
        var json = $$"""{ "items": [ { "number": 1, "prs": [ { "number": 9, "checks": "{{answer}}" } ] } ] }""";
        var pull = WorkItemsReport.Parse(json)!.Items.Single().PullRequests.Single();
        Assert.Equal(answer, pull.Checks);
    }
}
