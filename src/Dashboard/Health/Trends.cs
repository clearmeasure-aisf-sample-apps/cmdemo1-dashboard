namespace Dashboard.Health;

/// <summary>The trends the page draws, each from the readings a node keeps (<see cref="TargetStatus.Samples"/>).</summary>
public static class Trends
{
    /// <summary>
    /// The lead subject of the request trends: the per-minute word every request trend is built on. The three extra
    /// request subjects and the SQL-of-requests subject concatenate off it, so a wording change is one edit.
    /// </summary>
    private const string RequestsPerMinute = "Requests per minute";

    /// <summary>The requests Front Door forwarded to the node: the lead with where they came from.</summary>
    private const string FromFrontDoorWhat = RequestsPerMinute + " from Front Door";

    /// <summary>The requests that reached the web app's own address, not through Front Door: the lead with where.</summary>
    private const string DirectWhat = RequestsPerMinute + " to the web app's own address";

    /// <summary>The requests Front Door forwarded to all of its origins together: the lead with the path taken.</summary>
    private const string ThroughFrontDoorWhat = RequestsPerMinute + " through Front Door";

    /// <summary>The lead subject of the SQL trends: the per-minute word of the commands the node counted.</summary>
    private const string SqlCommandsPerMinute = "SQL commands per minute";

    /// <summary>The SQL commands of the requests while the node tells them from the background ones: the lead with when.</summary>
    private const string SqlOfRequestsWhat = SqlCommandsPerMinute + " while handling requests";

    /// <summary>The subject of the outgoing HTTP trend: the calls the node made to its dependencies.</summary>
    private const string HttpWhat = "Outgoing HTTP calls per minute";

    /// <summary>The subject of the CPU trend: the share of the process's CPU it counted.</summary>
    private const string CpuWhat = "CPU of the process";

    public static Trend? Requests(TargetStatus node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.TrendOf(telemetry => telemetry.Requests, RequestsPerMinute);
    }

    public static Trend? FromFrontDoor(TargetStatus node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.TrendOf(telemetry => telemetry.FromFrontDoor, FromFrontDoorWhat);
    }

    public static Trend? Direct(TargetStatus node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.TrendOf(telemetry => telemetry.Direct, DirectWhat);
    }

    /// <summary>
    /// The trend of the SQL number that is shown: the commands of the requests when the node tells them from the
    /// background ones now (a reading from before it did is left out), all commands otherwise.
    /// </summary>
    public static Trend? Sql(TargetStatus node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.Telemetry is { SplitsSql: true }
            ? node.TrendOf(telemetry => telemetry.SplitsSql ? telemetry.SqlRequests : null, SqlOfRequestsWhat)
            : node.TrendOf(telemetry => telemetry.Sql, SqlCommandsPerMinute);
    }

    public static Trend? Http(TargetStatus node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.TrendOf(telemetry => telemetry.Http, HttpWhat);
    }

    public static Trend? Cpu(TargetStatus node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.TrendOf(telemetry => telemetry.Process?.CpuPercent, CpuWhat, VitalsText.PercentSign);
    }

    /// <summary>
    /// The requests Front Door forwarded to all of its origins together: the readings of the same check added up,
    /// counted back from the last one. A check where no origin reported is left out.
    /// </summary>
    public static Trend? Sum(IEnumerable<TargetStatus> origins)
    {
        ArgumentNullException.ThrowIfNull(origins);
        var samples = origins.Select(origin => origin.Samples).ToList();
        var length = samples.Count == 0 ? 0 : samples.Max(readings => readings.Count);
        var sums = new List<double?>();
        for (var back = length; back >= 1; back--)
        {
            var readings = samples
                .Where(buffer => buffer.Count >= back)
                .Select(buffer => buffer[buffer.Count - back])
                .OfType<TelemetrySnapshot>()
                .ToList();
            sums.Add(readings.Count == 0 ? null : readings.Sum(reading => reading.FromFrontDoor));
        }

        return Trend.Of(sums, ThroughFrontDoorWhat);
    }
}
