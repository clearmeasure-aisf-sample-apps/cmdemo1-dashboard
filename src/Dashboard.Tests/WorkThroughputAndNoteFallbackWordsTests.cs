namespace Dashboard.Tests;

/// <summary>
/// The three fallback words that two readers met by hand, now named beside the documented consts:
/// <c>WorkThroughput.NameWord</c> and <c>WorkThroughput.IdentityWord</c> beside <c>WorkThroughput.AgentWord</c>,
/// and <c>WorkNote.SummaryWord</c> after <c>WorkNote.TextWord</c> and <c>WorkNote.CommentWord</c>. The consts are
/// internal and <c>Dashboard</c> declares <c>InternalsVisibleTo Dashboard.Tests</c>, so they are pinned directly,
/// and the precedence of each <c>??</c> ladder is pinned through <see cref="WorkItemsReport.Parse" />.
/// </summary>
public class WorkThroughputAndNoteFallbackWordsTests
{
    /// <summary>The three words are what the work file has always said them: name, identity, summary - three
    /// different words, and each distinct from the const it falls back to.</summary>
    [Fact]
    public void TheThreeWordsAreTheWorkFileNames()
    {
        Assert.Equal("name", WorkThroughput.NameWord);
        Assert.Equal("identity", WorkThroughput.IdentityWord);
        Assert.Equal("summary", WorkNote.SummaryWord);

        Assert.Equal("agent", WorkThroughput.AgentWord);
        Assert.Equal("text", WorkNote.TextWord);
        Assert.Equal("comment", WorkNote.CommentWord);

        Assert.Equal(3, new[] { WorkThroughput.NameWord, WorkThroughput.IdentityWord, WorkNote.SummaryWord }
            .Distinct(StringComparer.Ordinal).Count());
        Assert.NotEqual(WorkThroughput.AgentWord, WorkThroughput.NameWord);
        Assert.NotEqual(WorkThroughput.AgentWord, WorkThroughput.IdentityWord);
        Assert.NotEqual(WorkNote.TextWord, WorkNote.SummaryWord);
        Assert.NotEqual(WorkNote.CommentWord, WorkNote.SummaryWord);
    }

    /// <summary>A throughput row that carries <c>agent</c>, <c>name</c> and <c>identity</c> all reads
    /// <c>agent</c>: the documented word wins.</summary>
    [Fact]
    public void TheAgentWordWinsWhenAllThreeWordsAreGiven()
    {
        var row = Assert.Single(ThroughputRows($$"""
            { "{{WorkThroughput.AgentWord}}": "fixer-bot", "{{WorkThroughput.NameWord}}": "name-bot", "{{WorkThroughput.IdentityWord}}": "identity-bot" }
            """));
        Assert.Equal("fixer-bot", row.Agent);
    }

    /// <summary>A throughput row with only <c>name</c> and <c>identity</c> reads <c>name</c>: the older word is
    /// tried before the alternate.</summary>
    [Fact]
    public void TheNameWordWinsWhenTheAgentWordIsAbsent()
    {
        var row = Assert.Single(ThroughputRows($$"""
            { "{{WorkThroughput.NameWord}}": "name-bot", "{{WorkThroughput.IdentityWord}}": "identity-bot" }
            """));
        Assert.Equal("name-bot", row.Agent);
    }

    /// <summary>A throughput row with only <c>identity</c> reads <c>identity</c>: the alternate word is the last
    /// name tried before the row is unnamed.</summary>
    [Fact]
    public void TheIdentityWordWinsWhenNeitherAgentNorNameIsGiven()
    {
        var row = Assert.Single(ThroughputRows($$"""
            { "{{WorkThroughput.IdentityWord}}": "identity-bot" }
            """));
        Assert.Equal("identity-bot", row.Agent);
    }

    /// <summary>A throughput row with none of the three words but a <c>merged</c> count is kept and read as
    /// <see cref="WorkThroughput.Unnamed" />.</summary>
    [Fact]
    public void NoNameWordAtAllIsTheUnnamedDefault()
    {
        var row = Assert.Single(ThroughputRows($$"""
            { "{{WorkThroughput.MergedWord}}": 3 }
            """));
        Assert.Equal(WorkThroughput.Unnamed, row.Agent);
        Assert.Equal(3, row.Merged);
    }

    /// <summary>A note section written only in <c>summary</c> comes back as the note's text: the last fallback
    /// reads what the feed gives.</summary>
    [Fact]
    public void ANoteWithOnlyTheSummaryWordReadsThatText()
    {
        var report = WorkItemsReport.Parse($$"""
            { "items": [ { "number": 490, "blocker": { "{{WorkNote.SummaryWord}}": "Waiting on the review" } } ] }
            """)!;

        var note = report.Items.Single().Blocker;
        Assert.NotNull(note);
        Assert.Equal("Waiting on the review", note.Text);
    }

    /// <summary>The <see cref="WorkThroughput" /> row of the <c>stats.throughput</c> array of one JSON object body.</summary>
    private static IReadOnlyList<WorkThroughput> ThroughputRows(string row)
    {
        var report = WorkItemsReport.Parse($$"""
            { "stats": { "throughput": [ {{row}} ] } }
            """)!;
        return report.Stats.Throughput!;
    }
}
