namespace Dashboard.Tests;

/// <summary>
/// Pins the subject words of every trend the page draws, the part of <see cref="Trend.Title"/> before the first
/// comma, so that a change to the wording of one subject is caught here rather than scattered across the full-title
/// assertions in <see cref="TrendsEdgeCaseTests"/>, <see cref="TrendTests"/> and HealthTextHelperTests.
/// The subject is typed once in <c>Trends.cs</c> as a private const; this test pins the public contract.
/// </summary>
public class TrendsSubjectWordsTests
{
    private static readonly DateTimeOffset ReadAt = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);

    /// <summary>A minimal telemetry reading with the named numbers set and all others zero.</summary>
    private static TelemetrySnapshot Sample(
        int requests = 0,
        int direct = 0,
        int sql = 0,
        int? sqlRequests = null,
        int? sqlBackground = null,
        int http = 0,
        double? cpu = null) =>
        new(requests, requests, direct, 0, null, 0, 0, sql, null, http, ReadAt)
    {
        Process = cpu is not null
            ? new ProcessVitals(cpu, null, null, null, null, null, 600)
            : null,
        SqlRequests = sqlRequests,
        SqlBackground = sqlBackground
    };

    /// <summary>The subject of a trend title: the words before the first comma.</summary>
    private static string SubjectOf(Trend? trend)
    {
        Assert.NotNull(trend);
        var title = trend.Title;
        var comma = title.IndexOf(',', StringComparison.Ordinal);
        return comma < 0 ? title : title[..comma];
    }

    [Fact]
    public void RequestsSubjectIsTheLeadWord()
    {
        var node = Targets.NodeWithTelemetry(Sample(requests: 3), Sample(requests: 10));
        Assert.Equal("Requests per minute", SubjectOf(Trends.Requests(node)));
    }

    [Fact]
    public void FromFrontDoorSubjectExtendsTheLead()
    {
        var node = Targets.NodeWithTelemetry(Sample(requests: 10), Sample(requests: 20));
        Assert.Equal("Requests per minute from Front Door", SubjectOf(Trends.FromFrontDoor(node)));
    }

    [Fact]
    public void DirectSubjectExtendsTheLead()
    {
        var node = Targets.NodeWithTelemetry(Sample(requests: 6, direct: 2), Sample(requests: 10, direct: 5));
        Assert.Equal("Requests per minute to the web app's own address", SubjectOf(Trends.Direct(node)));
    }

    [Fact]
    public void SqlSubjectWhenSplitIsTheSplitWord()
    {
        var node = Targets.NodeWithTelemetry(
            Sample(requests: 4, sql: 25, sqlRequests: 20, sqlBackground: 5),
            Sample(requests: 9, sql: 30, sqlRequests: 25, sqlBackground: 5));

        Assert.Equal("SQL commands per minute while handling requests", SubjectOf(Trends.Sql(node)));
    }

    [Fact]
    public void SqlSubjectWhenNotSplitIsTheTotalWord()
    {
        var node = Targets.NodeWithTelemetry(
            Sample(requests: 4, sql: 70),
            Sample(requests: 9, sql: 75));

        Assert.Equal("SQL commands per minute", SubjectOf(Trends.Sql(node)));
    }

    [Fact]
    public void HttpSubjectIsItsOwnWord()
    {
        var node = Targets.NodeWithTelemetry(Sample(requests: 4, http: 2), Sample(requests: 8, http: 5));
        Assert.Equal("Outgoing HTTP calls per minute", SubjectOf(Trends.Http(node)));
    }

    [Fact]
    public void CpuSubjectIsItsOwnWord()
    {
        var node = Targets.NodeWithTelemetry(Sample(requests: 4, cpu: 3), Sample(requests: 8, cpu: 9));
        Assert.Equal("CPU of the process", SubjectOf(Trends.Cpu(node)));
    }

    [Fact]
    public void SumSubjectExtendsTheLead()
    {
        var origin = Targets.NodeWithTelemetry(Sample(requests: 5), Sample(requests: 10));
        Assert.Equal("Requests per minute through Front Door", SubjectOf(Trends.Sum([origin])));
    }
}
