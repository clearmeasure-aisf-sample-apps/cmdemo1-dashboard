namespace Dashboard.Health;

/// <summary>The trends the page draws, each from the readings a node keeps (<see cref="TargetStatus.Samples"/>).</summary>
public static class Trends
{
    /// <summary>The subject of the requests trend, <c>Requests per minute</c>: the lead every other request subject is built from.</summary>
    private const string RequestsPerMinute = "Requests per minute";

    /// <summary>The subject of the Front Door trend, <c>Requests per minute from Front Door</c>.</summary>
    private const string FromFrontDoorWhat = RequestsPerMinute + " from Front Door";

    /// <summary>The subject of the direct trend, <c>Requests per minute to the web app's own address</c>.</summary>
    private const string DirectWhat = RequestsPerMinute + " to the web app's own address";

    /// <summary>The subject of the sum trend, <c>Requests per minute through Front Door</c>.</summary>
    private const string ThroughFrontDoorWhat = RequestsPerMinute + " through Front Door";

    /// <summary>The subject of the SQL trend, <c>SQL commands per minute</c>: the lead the split subject is built from.</summary>
    private const string SqlCommandsPerMinute = "SQL commands per minute";

    /// <summary>The subject of the split SQL trend, <c>SQL commands per minute while handling requests</c>.</summary>
    private const string SqlOfRequestsWhat = SqlCommandsPerMinute + " while handling requests";

    /// <summary>The subject of the HTTP trend, <c>Outgoing HTTP calls per minute</c>.</summary>
    private const string HttpWhat = "Outgoing HTTP calls per minute";

    /// <summary>The subject of the CPU trend, <c>CPU of the process</c>.</summary>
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
