namespace Dashboard.Tests;

/// <summary>
/// The file words the work-item readers still type inline, each pinned through the parse of
/// <see cref="WorkItemsReport" /> to the value the word lands in: the item's <c>title</c>, the
/// <c>columnHistory</c> of a visit with its <c>enteredAt</c>, <c>leftAt</c> and <c>hours</c>, the
/// <c>assignee</c>, the <c>cursorSessions</c>, the <c>prs</c>, the <c>releaseCandidate</c>, the
/// <c>environments</c>, the <c>costUsd</c> and the <c>worker</c>; and the note's fallback chain,
/// <c>latestStatusComment</c>, then <c>blocker</c>, then the flat <c>status</c> with <c>statusUrl</c>
/// and <c>statusAt</c>. Every value below is one the test brought, and no test reaches the network
/// or asks a clock what time it is.
/// </summary>
public class WorkItemFileWordsTests
{
    /// <summary>One work item that says every field the file names for it.</summary>
    private const string Item = """
        { "items": [ {
            "title": "Pin the board",
            "columnHistory": [ { "column": "Todo", "enteredAt": "2026-11-08T00:00:00Z", "leftAt": "2026-11-09T12:00:00Z", "hours": 36 } ],
            "assignee": "cm-ai-ops",
            "cursorSessions": [ "https://cursor.com/agents/bc-1", "https://cursor.com/agents/bc-2" ],
            "prs": [ { "number": 912, "url": "https://github.com/clearmeasure-aisf-sample-apps/cmdemo1-system/pull/912", "state": "merged" } ],
            "releaseCandidate": { "version": "2.4.86", "createdAt": "2026-11-09T23:00:00Z" },
            "environments": { "tdd": { "version": "2.4.86", "deployedAt": "2026-11-09T23:04:00Z" }, "prod": { "deployedAt": "2026-11-08T06:00:00Z" } },
            "costUsd": 4.5,
            "worker": "bot"
        } ] }
    """;

    /// <summary>The one item of a body, so that the parts are asserted through the parse and not by hand.</summary>
    private static WorkItem ItemOf(string body) => Assert.Single(WorkItemsReport.Parse(body)!.Items);

    /// <summary>Every field the file names for an item arrives as the value the field says: the title, the
    /// visits with their column, moments and hours, the assignee, the sessions, the pull request, the release
    /// candidate with its version and its moment, the environments with the one the file did not write standing
    /// unsaid, the cost and the worker.</summary>
    [Fact]
    public void TheItemSaysEveryWordTheFileNamesIt()
    {
        var item = ItemOf(Item);

        Assert.Equal("Pin the board", item.Identity.Title);

        var visit = Assert.Single(item.ColumnHistory);
        Assert.Equal("Todo", visit.Column);
        Assert.Equal(new DateTimeOffset(2026, 11, 8, 0, 0, 0, TimeSpan.Zero), visit.EnteredAt);
        Assert.Equal(new DateTimeOffset(2026, 11, 9, 12, 0, 0, TimeSpan.Zero), visit.LeftAt);
        Assert.Equal(36d, visit.Hours);

        Assert.Equal("cm-ai-ops", item.Assignee);
        Assert.Equal(
            ["https://cursor.com/agents/bc-1", "https://cursor.com/agents/bc-2"],
            item.CursorSessions.Select(session => session.AbsoluteUri));

        var pull = Assert.Single(item.PullRequests);
        Assert.Equal(912, pull.Number);
        Assert.Equal("https://github.com/clearmeasure-aisf-sample-apps/cmdemo1-system/pull/912", pull.Url!.AbsoluteUri);
        Assert.Equal("merged", pull.State);

        Assert.Equal("2.4.86", item.ReleaseCandidate!.Version);
        Assert.Equal(new DateTimeOffset(2026, 11, 9, 23, 0, 0, TimeSpan.Zero), item.ReleaseCandidate.CreatedAt);

        Assert.Equal("2.4.86", item.Environments.Tdd!.Version);
        Assert.Equal(new DateTimeOffset(2026, 11, 9, 23, 4, 0, TimeSpan.Zero), item.Environments.Tdd.DeployedAt);
        Assert.Null(item.Environments.Uat);
        Assert.Equal(new DateTimeOffset(2026, 11, 8, 6, 0, 0, TimeSpan.Zero), item.Environments.Prod!.DeployedAt);

        Assert.Equal(4.5, item.CostUsd);
        Assert.Equal(WorkWorker.Bot, item.Worker);
    }

    /// <summary>The note falls in its declared order: the <c>latestStatusComment</c> with its kind, its page and
    /// its moment; the <c>blocker</c> when the latest is not there; and the flat <c>status</c> with its
    /// <c>statusUrl</c> and <c>statusAt</c> as the last resort, carrying no kind.</summary>
    [Fact]
    public void TheNoteFallsFromTheLatestStatusCommentToTheBlockerAndThenTheFlatStatus()
    {
        var latest = ItemOf("""
            { "items": [ { "number": 1, "title": "t",
                "latestStatusComment": { "kind": "status", "text": "from latest", "url": "https://example.net/latest", "at": "2026-11-09T10:00:00Z" },
                "blocker": { "text": "from blocker" } } ] }
            """);
        var note = latest.Blocker!;
        Assert.Equal("from latest", note.Text);
        Assert.Equal(new Uri("https://example.net/latest"), note.Url);
        Assert.Equal(new DateTimeOffset(2026, 11, 9, 10, 0, 0, TimeSpan.Zero), note.At);
        Assert.Equal("status", note.Kind);

        var blocker = ItemOf("""{ "items": [ { "number": 1, "title": "t", "blocker": { "text": "from blocker" } } ] }""");
        Assert.Equal("from blocker", blocker.Blocker!.Text);
        Assert.Null(blocker.Blocker.Url);
        Assert.Null(blocker.Blocker.At);

        var flat = ItemOf("""{ "items": [ { "number": 1, "title": "t", "status": "from status", "statusUrl": "https://example.net/s", "statusAt": "2026-11-09T22:00:00Z" } ] }""");
        var last = flat.Blocker!;
        Assert.Equal("from status", last.Text);
        Assert.Equal(new Uri("https://example.net/s"), last.Url);
        Assert.Equal(new DateTimeOffset(2026, 11, 9, 22, 0, 0, TimeSpan.Zero), last.At);
        Assert.Null(last.Kind);
    }
}
