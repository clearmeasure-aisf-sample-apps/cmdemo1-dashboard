namespace Dashboard.Tests;

/// <summary>
/// Pins the exact subject words of every trend title: the words <see cref="Trends" /> types once, letter for letter.
/// Each trend is built from a node with two telemetry samples so a line exists, and the title's subject prefix is
/// asserted before the ", last N checks:" separator. The two branches of <see cref="Trends.Sql" /> are pinned
/// separately: the split words when the node's last reading tells the commands apart, the plain words otherwise.
/// </summary>
public class TrendsSubjectWordsTests
{
    private static readonly DateTimeOffset At = new(2026, 11, 15, 12, 0, 0, TimeSpan.Zero);

    /// <summary>A telemetry sample with the named numbers; every other number zero, the process absent.</summary>
    private static TelemetrySnapshot Sample(
        int requests = 0,
        int frontDoor = 0,
        int direct = 0,
        int sql = 0,
        int? sqlRequests = null,
        int? sqlBackground = null,
        int http = 0,
        double? cpu = null) =>
        new(requests, frontDoor, direct, 0, null, 0, 0, sql, null, http, At)
        {
            Process = cpu is { } c ? new ProcessVitals(c, null, null, null, null, null, 600) : null,
            SqlRequests = sqlRequests,
            SqlBackground = sqlBackground
        };

    [Fact]
    public void RequestsTitleStartsWithTheRequestsPerMinuteSubject()
    {
        var trend = Trends.Requests(Targets.NodeWithTelemetry(Sample(requests: 3), Sample(requests: 10)))!;
        Assert.StartsWith("Requests per minute, last 2 checks:", trend.Title, StringComparison.Ordinal);
    }

    [Fact]
    public void FromFrontDoorTitleStartsWithTheFromFrontDoorSubject()
    {
        var trend = Trends.FromFrontDoor(Targets.NodeWithTelemetry(Sample(frontDoor: 4), Sample(frontDoor: 8)))!;
        Assert.StartsWith("Requests per minute from Front Door, last 2 checks:", trend.Title, StringComparison.Ordinal);
    }

    [Fact]
    public void DirectTitleStartsWithTheDirectSubject()
    {
        var trend = Trends.Direct(Targets.NodeWithTelemetry(Sample(direct: 2), Sample(direct: 5)))!;
        Assert.StartsWith("Requests per minute to the web app's own address, last 2 checks:", trend.Title, StringComparison.Ordinal);
    }

    [Fact]
    public void SqlTitleWhenSplitStartsWithTheSqlOfRequestsSubject()
    {
        var node = Targets.NodeWithTelemetry(
            Sample(sql: 30, sqlRequests: 20, sqlBackground: 10),
            Sample(sql: 50, sqlRequests: 40, sqlBackground: 10));

        var trend = Trends.Sql(node)!;
        Assert.StartsWith("SQL commands per minute while handling requests, last 2 checks:", trend.Title, StringComparison.Ordinal);
    }

    [Fact]
    public void SqlTitleWhenNotSplitStartsWithTheSqlCommandsPerMinuteSubject()
    {
        var node = Targets.NodeWithTelemetry(Sample(sql: 12), Sample(sql: 18));

        var trend = Trends.Sql(node)!;
        Assert.StartsWith("SQL commands per minute, last 2 checks:", trend.Title, StringComparison.Ordinal);
    }

    [Fact]
    public void HttpTitleStartsWithTheOutgoingHttpCallsSubject()
    {
        var trend = Trends.Http(Targets.NodeWithTelemetry(Sample(http: 3), Sample(http: 7)))!;
        Assert.StartsWith("Outgoing HTTP calls per minute, last 2 checks:", trend.Title, StringComparison.Ordinal);
    }

    [Fact]
    public void CpuTitleStartsWithTheCpuOfTheProcessSubject()
    {
        var trend = Trends.Cpu(Targets.NodeWithTelemetry(Sample(cpu: 3), Sample(cpu: 9)))!;
        Assert.StartsWith("CPU of the process, last 2 checks:", trend.Title, StringComparison.Ordinal);
    }

    [Fact]
    public void SumTitleStartsWithTheThroughFrontDoorSubject()
    {
        var node = Targets.NodeWithTelemetry(Sample(frontDoor: 4), Sample(frontDoor: 10));

        var trend = Trends.Sum([node])!;
        Assert.StartsWith("Requests per minute through Front Door, last 2 checks:", trend.Title, StringComparison.Ordinal);
    }
}
