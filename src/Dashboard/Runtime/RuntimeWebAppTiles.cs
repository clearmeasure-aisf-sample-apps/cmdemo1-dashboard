using System.Globalization;
using Dashboard.Health;

namespace Dashboard.Runtime;

/// <summary>
/// The tile of a web app the monitor checks: its version and the pinned comparison, its own numbers of the last minute
/// (<see cref="TelemetryLines"/>), its role and whether it serves (<see cref="RoleLine"/>, <see cref="SingleNodeLine"/>),
/// and its detailed health check (<see cref="ChecksLine"/>) (#2556, slice 3 of #2526). It builds on the checked-node
/// helpers of <see cref="RuntimeFrontDoorTiles"/> and the builder's tile words of <see cref="RuntimePayloadBuilder"/>.
/// </summary>
internal static class RuntimeWebAppTiles
{
    /// <summary>The line of a checked node the deployable's serving decision sends traffic through; <see cref="RoleLine"/> says it with the node's role, <see cref="SingleNodeLine"/> bare.</summary>
    private const string ServesTraffic = "serves traffic";

    /// <summary>The line of a healthy checked node the serving decision sends no traffic through; <see cref="RoleLine"/> says it after the node's role, beside <see cref="ServesTraffic"/>.</summary>
    private const string ReadyNoTraffic = "ready, no traffic";

    /// <summary>The noun of a web app's requests of the last minute, as in "120 req" per minute; <see cref="TelemetryLines"/> hands it to <see cref="PerMinuteRate"/>.</summary>
    private const string RequestsNoun = "req";

    /// <summary>The noun of a web app's exceptions of the last minute, as in "3 exceptions" per minute; <see cref="TelemetryLines"/> hands it to <see cref="PerMinuteRate"/>.</summary>
    private const string ExceptionsNoun = "exceptions";

    /// <summary>The noun of a web app's failed requests of the last minute, counted by <see cref="Errors"/> with <see cref="Plural"/>: "1 error", "2 errors".</summary>
    private const string ErrorNoun = "error";

    /// <summary>The lead of the process's CPU on the vitals line, before <see cref="VitalsText.Cpu"/>: "CPU 3.2 %".</summary>
    private const string CpuLead = "CPU ";

    /// <summary>The tail of the process's requests being served right now on the vitals line: "2 in flight".</summary>
    private const string InFlightTail = " in flight";

    /// <summary>
    /// The web app the monitor checks: its version, the pinned comparison, its numbers, its role and its detailed
    /// health check. Its numbers lead to Application Insights and its name to the web app in Azure.
    /// </summary>
    internal static RuntimeTile Tile(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node, RuntimePayloadBuilder.Entry entry, EnvironmentStatus environment)
    {
        var target = entry.Target;
        var lines = new List<RuntimeTileLine> { RuntimeFrontDoorTiles.VersionLine(target, entry.Deployable) };
        if (RuntimeFrontDoorTiles.PinnedLine(environment.AssessVersions(entry.Deployable), target) is { } pinned)
        {
            lines.Add(pinned);
        }

        if (target.Telemetry is { } telemetry)
        {
            lines.AddRange(TelemetryLines(node, target, telemetry));
        }

        lines.Add(entry.Assessment.OnlyNode is null ? RoleLine(target, entry.Serves) : SingleNodeLine(target, entry.Serves));

        // Last, so a diagram from before this line (a slot of seven lines) loses it and nothing else.
        if (target.HealthDetail is { } detail)
        {
            lines.Add(ChecksLine(detail));
        }

        return RuntimeFrontDoorTiles.Checked(ctx, node, target, lines, HealthDetailText.Failed(target.HealthDetail)) with
        {
            Link = RuntimeTargetLink.To(target, LinkSet.LiveMetrics, node.Name),
            NameLink = RuntimeTargetLink.To(target, LinkSet.Portal, node.Name),
        };
    }

    /// <summary>
    /// What the node's health check found, as one line: a mark per entry (those that are not healthy first when there
    /// are more than the line holds) and the summary in words.
    /// </summary>
    private static RuntimeTileLine ChecksLine(HealthDetail detail)
    {
        var failing = detail.NotHealthy;
        var shown = detail.Entries.Count <= RuntimePayloadBuilder.MostMarks
            ? detail.Entries
            : [.. failing.Concat(detail.Entries.Where(entry => entry.IsHealthy)).Take(RuntimePayloadBuilder.MostMarks)];
        return new RuntimeTileLine(
            HealthDetailText.Summary(detail),
            failing.Count > 0 ? RuntimeLineTone.Warn : RuntimeLineTone.Plain,
            Marks: [.. shown.Select(entry => new RuntimeCheckMark(RuntimeStateMapping.MarkOf(entry.State), HealthDetailText.Title(entry)))]);
    }

    /// <summary>
    /// A node's role and whether the deployable's traffic goes through it. A node that names no role is not primary
    /// (<see cref="NodeRole.IsPrimary"/> of null is false), so it is said as the <see cref="NodeInfo.StandbyRole"/>.
    /// </summary>
    private static RuntimeTileLine RoleLine(TargetStatus target, bool serves)
    {
        var role = target.Role ?? NodeInfo.StandbyRole;
        return serves
            ? new RuntimeTileLine($"{role}: {ServesTraffic}", RuntimeLineTone.Serving)
            : target.State switch
            {
                HealthState.Healthy => new RuntimeTileLine($"{role}: {ReadyNoTraffic}", RuntimeLineTone.Muted),
                HealthState.Pending => new RuntimeTileLine(role, RuntimeLineTone.Muted),
                _ => new RuntimeTileLine($"{role}: {RuntimePayloadBuilder.NotServing}", RuntimeLineTone.Plain),
            };
    }

    /// <summary>
    /// The same line for the only node of a deployable without a Front Door endpoint: no role, since nothing stands by.
    /// </summary>
    private static RuntimeTileLine SingleNodeLine(TargetStatus target, bool serves) =>
        serves ? new RuntimeTileLine(ServesTraffic, RuntimeLineTone.Serving)
        : target.State == HealthState.Pending ? new RuntimeTileLine(RuntimeStateWords.Checking, RuntimeLineTone.Muted)
        : new RuntimeTileLine(RuntimePayloadBuilder.NotServing, RuntimeLineTone.Plain);

    /// <summary>A count of the last minute with its noun and the <see cref="RuntimePayloadBuilder.PerMinute" /> mark, as in "120 req" per minute.</summary>
    internal static string PerMinuteRate(int count, string noun) =>
        string.Create(CultureInfo.InvariantCulture, $"{count} {noun}{RuntimePayloadBuilder.PerMinute}");

    /// <summary>
    /// A web app's own numbers: its traffic of the last minute with the trend of the requests, what failed, and its
    /// process's vitals (an app that reports none gets the first two lines only).
    /// </summary>
    private static IEnumerable<RuntimeTileLine> TelemetryLines(RuntimeNode node, TargetStatus target, TelemetrySnapshot telemetry)
    {
        var requests = PerMinuteRate(telemetry.Requests, RequestsNoun);
        var traffic = new List<RuntimeTextPart> { new(requests, RuntimeTargetLink.To(target, LinkSet.Performance, node.Name)) };
        if (telemetry.P95Ms is { } p95)
        {
            traffic.Add(new RuntimeTextPart(RuntimePayloadBuilder.PartSeparator + HistoryText.Percentile95(p95)));
        }

        yield return RuntimeTileLine.Of(RuntimeLineTone.Plain, traffic, RuntimeTrend.Of(Trends.Requests(target)));

        var vitals = telemetry.Process;
        var failed = new List<RuntimeTextPart> { new(Errors(telemetry.Errors), RuntimeTargetLink.To(target, LinkSet.Failures, node.Name)) };
        if (vitals?.ExceptionsPerMinute is { } exceptions)
        {
            failed.Add(new RuntimeTextPart(RuntimePayloadBuilder.PartSeparator + PerMinuteRate(exceptions, ExceptionsNoun)));
        }

        yield return RuntimeTileLine.Of(telemetry.Errors > 0 || vitals?.ExceptionsPerMinute > 0 ? RuntimeLineTone.Warn : RuntimeLineTone.Plain, failed);

        if (vitals is null)
        {
            yield break;
        }

        var process = new List<string>();
        if (vitals.CpuPercent is { } cpu)
        {
            process.Add($"{CpuLead}{VitalsText.Cpu(cpu)}");
        }

        if ((vitals.WorkingSetMb ?? vitals.GcHeapMb) is { } memory)
        {
            process.Add(VitalsText.Memory(memory));
        }

        if (vitals.InFlight is { } inFlight)
        {
            process.Add(string.Create(CultureInfo.InvariantCulture, $"{inFlight}{InFlightTail}"));
        }

        if (process.Count > 0)
        {
            yield return new RuntimeTileLine(string.Join(RuntimePayloadBuilder.PartSeparator, process), RuntimeLineTone.Plain, null, RuntimeTrend.Of(Trends.Cpu(target)));
        }

        if (vitals.UptimeSeconds is { } uptime)
        {
            // A process that started within the last minutes is worth a second look: a deployment, a crash, a scale-in.
            yield return new RuntimeTileLine(VitalsText.Uptime(uptime), vitals.RestartedRecently ? RuntimeLineTone.Warn : RuntimeLineTone.Muted);
        }
    }

    private static string Errors(int errors) => Plural.Of(errors, ErrorNoun);
}
