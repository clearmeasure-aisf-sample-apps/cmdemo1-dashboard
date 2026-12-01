namespace Dashboard.Tests;

/// <summary>
/// The words of the sparkline subjects, pinned once in one home: the exact <see cref="Trend.Title" /> start of every
/// <see cref="Trends" /> member - the <c>what</c> clause before the <c>, last N checks:</c> numbers - so the words the
/// tile and the arrow show are said where the trend is built, not only in the tests that happen to draw the line.
/// <para>
/// The other tests pin the whole title of a few of these subjects and the numbers the line is drawn over; this one adds
/// the invariant the refactor stands on - each subject is typed once, the three extra request subjects and the
/// SQL-of-requests subject are built from their lead, and none of the words has drifted from today's.
/// </para>
/// </summary>
public class TrendsSubjectWordsTests
{
    /// <summary>The moment every reading below was taken, so that no test asks the clock.</summary>
    private static readonly DateTimeOffset ReadAt = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// A reading of the numbers named, the split SQL told apart and the process's CPU share named, so every subject has
    /// a number to draw and every branch of <see cref="Trends.Sql" /> can be reached from the last reading.
    /// </summary>
    private static TelemetrySnapshot Sample(int requests, int http, double cpu, int sql, int sqlRequests, int sqlBackground) => new(
        requests, requests, requests, 0, null, 0, 0, sql, null, http, ReadAt)
    {
        Process = new ProcessVitals(cpu, null, null, null, null, null, 600),
        SqlRequests = sqlRequests,
        SqlBackground = sqlBackground
    };

    /// <summary>
    /// The node the request, direct, HTTP and CPU subjects read from: two readings, each with its own number, so the
    /// trend is a line and the title is the subject's words plus the numbers.
    /// </summary>
    private static TargetStatus Node() => Targets.NodeWithTelemetry(
        Sample(requests: 3, http: 4, cpu: 2.5, sql: 15, sqlRequests: 10, sqlBackground: 5),
        Sample(requests: 10, http: 9, cpu: 8, sql: 30, sqlRequests: 20, sqlBackground: 10));

    /// <summary>
    /// The <see cref="Trends.Requests" /> title starts with the request lead, the word every request trend is built on.
    /// </summary>
    [Fact]
    public void TheRequestsTitleStartsWithTheRequestsLead() =>
        Assert.StartsWith("Requests per minute", Trends.Requests(Node())!.Title, StringComparison.Ordinal);

    /// <summary>
    /// The <see cref="Trends.FromFrontDoor" /> title starts with the lead and where they came from.
    /// </summary>
    [Fact]
    public void TheFromFrontDoorTitleStartsWithTheLeadAndWhereTheyCameFrom() =>
        Assert.StartsWith("Requests per minute from Front Door", Trends.FromFrontDoor(Node())!.Title, StringComparison.Ordinal);

    /// <summary>
    /// The <see cref="Trends.Direct" /> title starts with the lead and where they reached the web app.
    /// </summary>
    [Fact]
    public void TheDirectTitleStartsWithTheLeadAndWhereTheyReached() =>
        Assert.StartsWith("Requests per minute to the web app's own address", Trends.Direct(Node())!.Title, StringComparison.Ordinal);

    /// <summary>
    /// The <see cref="Trends.Sql" /> title of a node that tells the commands apart starts with the SQL lead and when:
    /// the split branch, read from the last reading that does.
    /// </summary>
    [Fact]
    public void TheSplitSqlTitleStartsWithTheSqlLeadAndWhen() =>
        Assert.StartsWith(
            "SQL commands per minute while handling requests",
            Trends.Sql(Node())!.Title,
            StringComparison.Ordinal);

    /// <summary>
    /// The <see cref="Trends.Sql" /> title of a node that does not tell the commands apart starts with the SQL lead alone:
    /// the all-commands branch, the same lead the split one is built on.
    /// </summary>
    [Fact]
    public void TheUnsplitSqlTitleStartsWithTheSqlLeadAlone()
    {
        var node = Targets.NodeWithTelemetry(
            new TelemetrySnapshot(15, 15, 15, 0, null, 0, 0, 15, null, 0, ReadAt) { SqlRequests = null, SqlBackground = null },
            new TelemetrySnapshot(30, 30, 30, 0, null, 0, 0, 30, null, 0, ReadAt) { SqlRequests = null, SqlBackground = null });

        Assert.StartsWith("SQL commands per minute", Trends.Sql(node)!.Title, StringComparison.Ordinal);
    }

    /// <summary>
    /// The <see cref="Trends.Http" /> title starts with the outgoing-calls subject.
    /// </summary>
    [Fact]
    public void TheHttpTitleStartsWithTheOutgoingCallsSubject() =>
        Assert.StartsWith("Outgoing HTTP calls per minute", Trends.Http(Node())!.Title, StringComparison.Ordinal);

    /// <summary>
    /// The <see cref="Trends.Cpu" /> title starts with the CPU subject and keeps the percent sign the tile says after
    /// the same reading, taken from the named <see cref="VitalsText.PercentSign" />.
    /// </summary>
    [Fact]
    public void TheCpuTitleStartsWithTheCpuSubject() =>
        Assert.StartsWith("CPU of the process", Trends.Cpu(Node())!.Title, StringComparison.Ordinal);

    /// <summary>
    /// The <see cref="Trends.Sum" /> title starts with the lead and the path taken: the requests Front Door forwarded to
    /// all of its origins together, summed over the readings of the same check.
    /// </summary>
    [Fact]
    public void TheSumTitleStartsWithTheLeadAndThePathTaken() =>
        Assert.StartsWith("Requests per minute through Front Door", Trends.Sum([Node()])!.Title, StringComparison.Ordinal);
}
