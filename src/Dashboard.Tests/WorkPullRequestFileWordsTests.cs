using Dashboard.Work;

namespace Dashboard.Tests;

/// <summary>
/// Pins the behaviour the private field-name consts of <see cref="WorkPullRequest"/> carry, through the public
/// <see cref="WorkItemsReport.Parse"/> entry point: the lookup order of the checks answer (result before state before
/// conclusion in the object form, and <c>checks</c> before <c>checksResult</c> in the flat form), the flat
/// <c>checksUrl</c>, the object form's <c>url</c> winning over the flat <c>checksUrl</c>, and the reading of
/// <c>mergedAt</c> and <c>mergeSha</c>.
/// </summary>
public class WorkPullRequestFileWordsTests
{
    // --------------------------------------------------- object form: result wins over state and conclusion

    /// <summary>
    /// A <c>checks</c> object holding all three of <c>result</c>, <c>state</c> and <c>conclusion</c> with different
    /// answers gives the value of <c>result</c>.
    /// </summary>
    [Fact]
    public void InTheObjectFormResultWinsOverStateAndConclusion()
    {
        var json = """{ "items": [ { "number": 1, "prs": [ { "number": 9, "checks": { "result": "success", "state": "failure", "conclusion": "queued" } } ] } ] }""";
        var report = WorkItemsReport.Parse(json)!;
        var pull = report.Items.Single().PullRequests.Single();
        Assert.Equal(WorkPullRequest.PassedChecks, pull.Checks);
    }

    /// <summary>
    /// A <c>checks</c> object with only <c>state</c> and <c>conclusion</c> (no <c>result</c>) gives the value of
    /// <c>state</c>.
    /// </summary>
    [Fact]
    public void InTheObjectFormStateWinsWhenResultIsAbsent()
    {
        var json = """{ "items": [ { "number": 1, "prs": [ { "number": 9, "checks": { "state": "failure", "conclusion": "queued" } } ] } ] }""";
        var report = WorkItemsReport.Parse(json)!;
        var pull = report.Items.Single().PullRequests.Single();
        Assert.Equal(WorkPullRequest.FailedChecks, pull.Checks);
    }

    /// <summary>
    /// A <c>checks</c> object with only <c>conclusion</c> (no <c>result</c>, no <c>state</c>) gives the value of
    /// <c>conclusion</c>.
    /// </summary>
    [Fact]
    public void InTheObjectFormConclusionIsTheLastResort()
    {
        var json = """{ "items": [ { "number": 1, "prs": [ { "number": 9, "checks": { "conclusion": "queued" } } ] } ] }""";
        var report = WorkItemsReport.Parse(json)!;
        var pull = report.Items.Single().PullRequests.Single();
        Assert.Equal(WorkPullRequest.PendingChecks, pull.Checks);
    }

    // --------------------------------------------------- flat form: checks wins over checksResult

    /// <summary>
    /// When both a flat <c>checks</c> and <c>checksResult</c> are present, <c>checks</c> wins.
    /// </summary>
    [Fact]
    public void InTheFlatFormChecksWinsOverChecksResult()
    {
        var json = """{ "items": [ { "number": 1, "prs": [ { "number": 9, "checks": "success", "checksResult": "failure" } ] } ] }""";
        var report = WorkItemsReport.Parse(json)!;
        var pull = report.Items.Single().PullRequests.Single();
        Assert.Equal(WorkPullRequest.PassedChecks, pull.Checks);
    }

    /// <summary>
    /// When only <c>checksResult</c> is present (no flat <c>checks</c>), <c>checksResult</c> is read.
    /// </summary>
    [Fact]
    public void InTheFlatFormChecksResultIsReadWhenChecksIsAbsent()
    {
        var json = """{ "items": [ { "number": 1, "prs": [ { "number": 9, "checksResult": "failure" } ] } ] }""";
        var report = WorkItemsReport.Parse(json)!;
        var pull = report.Items.Single().PullRequests.Single();
        Assert.Equal(WorkPullRequest.FailedChecks, pull.Checks);
    }

    // --------------------------------------------------- checksUrl: flat and object form

    /// <summary>
    /// A flat <c>checksUrl</c> is read into <see cref="WorkPullRequest.ChecksUrl"/>.
    /// </summary>
    [Fact]
    public void AFlatChecksUrlIsReadIntoChecksUrl()
    {
        var url = "https://github.com/org/repo/pull/9/checks";
        var json = $$"""{ "items": [ { "number": 1, "prs": [ { "number": 9, "checksUrl": "{{url}}" } ] } ] }""";
        var report = WorkItemsReport.Parse(json)!;
        var pull = report.Items.Single().PullRequests.Single();
        Assert.Equal(new Uri(url), pull.ChecksUrl);
    }

    /// <summary>
    /// A <c>checks</c> object's <c>url</c> is read into <see cref="WorkPullRequest.ChecksUrl"/> and the flat
    /// <c>checksUrl</c> is ignored.
    /// </summary>
    [Fact]
    public void AChecksObjectsUrlWinsOverTheFlatChecksUrl()
    {
        var objectUrl = "https://github.com/org/repo/pull/9/checks";
        var flatUrl = "https://example.com/other";
        var json = $$"""{ "items": [ { "number": 1, "prs": [ { "number": 9, "checks": { "result": "passed", "url": "{{objectUrl}}" }, "checksUrl": "{{flatUrl}}" } ] } ] }""";
        var report = WorkItemsReport.Parse(json)!;
        var pull = report.Items.Single().PullRequests.Single();
        Assert.Equal(new Uri(objectUrl), pull.ChecksUrl);
    }

    // --------------------------------------------------- mergedAt and mergeSha

    /// <summary>
    /// <c>mergedAt</c> and <c>mergeSha</c> are read into <see cref="WorkPullRequest.MergedAt"/> and
    /// <see cref="WorkPullRequest.MergeSha"/> respectively.
    /// </summary>
    [Fact]
    public void MergedAtAndMergeShaAreReadIntoTheirProperties()
    {
        var json = """{ "items": [ { "number": 1, "prs": [ { "number": 9, "mergedAt": "2026-11-09T18:00:00Z", "mergeSha": "deadbeef1234" } ] } ] }""";
        var report = WorkItemsReport.Parse(json)!;
        var pull = report.Items.Single().PullRequests.Single();
        Assert.Equal(new DateTimeOffset(2026, 11, 9, 18, 0, 0, TimeSpan.Zero), pull.MergedAt);
        Assert.Equal("deadbeef1234", pull.MergeSha);
    }
}
