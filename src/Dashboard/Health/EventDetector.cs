using System.Globalization;

namespace Dashboard.Health;

/// <summary>
/// Finds the events between two observations: what changed from one check to the next. It decides nothing about the
/// system; it names what the page saw, in words.
/// </summary>
public static class EventDetector
{
    /// <summary>The arrow between what was and what is now in a change event: <c>ui: 2.4.14 → 2.4.15, deployed</c>.</summary>
    private const string Arrow = " → ";

    /// <summary>The words of a state seen at the page's first check, with no check before it: <c>ui: Unhealthy at the first check</c>.</summary>
    private const string AtFirstCheck = " at the first check";

    /// <summary>The lead of a failover event: <c>Failover: uat-eu → uat-ui. The rotation no longer serves.</c></summary>
    private const string FailoverLead = "Failover: ";

    /// <summary>The lead of a failback event: <c>Failback: uat-ui → uat-eu. The primary is healthy again.</c></summary>
    private const string FailbackLead = "Failback: ";

    /// <summary>The lead of a no-healthy-node event: <c>No healthy node: nothing can serve traffic.</c></summary>
    private const string NoHealthyNodeLead = "No healthy node: ";

    /// <summary>The lead before the uptime tail of a restart event (<c>, up 3 min</c>): reads the one owner, <see cref="CardParts.PartSeparator" />, instead of keeping its own copy.</summary>
    private const string UpLead = CardParts.PartSeparator;

    /// <summary>
    /// The events of one endpoint between the check before and this one: its health state, and for a web app the
    /// entries of its detailed health check that changed, a restart and another version. The first check of the page
    /// is an event only when the endpoint, or an entry, is not healthy.
    /// </summary>
    /// <param name="node">The node's label: its region or name, or "Front Door".</param>
    /// <param name="isNode">False for a Front Door endpoint, which answers with the version of whichever node served.</param>
    public static IReadOnlyList<DashboardEvent> Node(
        NodeObservation before,
        NodeObservation after,
        string environment,
        string deployable,
        string node,
        bool isNode,
        DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        var events = new List<DashboardEvent>();
        if (after.State != before.State && after.State != HealthState.Pending && !(before.State == HealthState.Pending && after.State == HealthState.Healthy))
        {
            events.Add(new DashboardEvent(at, EventKind.Health, LevelOf(after.State), environment, node, HealthWords(before, after, deployable)));
        }

        if (!isNode)
        {
            return events;
        }

        // After the state they explain: the list shows the events of one moment in this order.
        events.AddRange(HealthChecks(before.Checks, after.Checks, environment, deployable, node, at));
        if (Restarted(before.Telemetry, after.Telemetry))
        {
            var uptime = after.Telemetry?.Process?.UptimeSeconds is { } seconds
                ? UpLead + VitalsText.Up(seconds)
                : string.Empty;
            events.Add(new DashboardEvent(at, EventKind.Restart, EventLevel.Warning, environment, node, $"{deployable} restarted{uptime}"));
        }

        if (before.Version is { } old && after.Version is { } current && !string.Equals(old, current, StringComparison.OrdinalIgnoreCase))
        {
            events.Add(new DashboardEvent(at, EventKind.Version, EventLevel.Info, environment, node, $"{deployable}: {old}{Arrow}{current}, deployed"));
        }

        return events;
    }

    /// <summary>
    /// The entries of a node's detailed health check whose state changed between two answers, in the answer's order:
    /// <c>ui: LlmGateway Healthy → Degraded: Chat client answered slowly</c>, with the entry's own words. The first
    /// answer, and an entry the answer before did not have, is an event only when the entry is not healthy. An answer
    /// without entries (<paramref name="after"/> null) says nothing, and neither does an entry that is gone.
    /// </summary>
    /// <param name="before">The last answer that had entries; null before the first.</param>
    public static IReadOnlyList<DashboardEvent> HealthChecks(
        HealthDetail? before,
        HealthDetail? after,
        string environment,
        string deployable,
        string node,
        DateTimeOffset at)
    {
        if (after is null)
        {
            return [];
        }

        var events = new List<DashboardEvent>();
        foreach (var entry in after.Entries)
        {
            var label = HealthDetailText.Label(entry.State);
            var words = TextReason.Reason(entry.Description);
            string? text = null;
            if (before is null)
            {
                text = entry.IsHealthy ? null : $"{deployable}: {entry.Name} {label}{AtFirstCheck}{words}";
            }
            else if (before.Find(entry.Name) is not { } known)
            {
                text = entry.IsHealthy ? null : $"{deployable}: {entry.Name} {label}, new in the health check{words}";
            }
            else if (known.State != entry.State)
            {
                text = $"{deployable}: {entry.Name} {HealthDetailText.Label(known.State)}{Arrow}{label}{words}";
            }

            if (text is not null)
            {
                events.Add(new DashboardEvent(at, EventKind.HealthCheck, LevelOf(entry.State), environment, node, text));
            }
        }

        return events;
    }

    /// <summary>
    /// A restart: the process's uptime went down, or it reports a later start. Neither is known for an app that
    /// reports no telemetry, and a check without telemetry (the app was down) says nothing.
    /// </summary>
    public static bool Restarted(TelemetrySnapshot? before, TelemetrySnapshot? after)
    {
        if (before is null || after is null)
        {
            return false;
        }

        if (before.Process?.UptimeSeconds is { } earlier && after.Process?.UptimeSeconds is { } now)
        {
            return now < earlier;
        }

        return before.StartedAt is { } started && after.StartedAt is { } restarted && restarted > started;
    }

    /// <summary>
    /// The serving decision of a deployable changed: a failover, a failback, or nothing serves. Null when the node
    /// expected to serve is the same, and while the page has not decided yet.
    /// </summary>
    public static DashboardEvent? Serving(ServingAssessment? before, ServingAssessment after, string environment, string deployable, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(after);
        if (after.State is ServingState.Pending or ServingState.NoNodes)
        {
            return null;
        }

        var known = before is not null && before.State is not (ServingState.Pending or ServingState.NoNodes);
        var from = known ? before!.Expected?.Label : null;
        var to = after.Expected?.Label;
        if (known && before!.State == after.State && string.Equals(from, to, StringComparison.Ordinal))
        {
            return null;
        }

        DashboardEvent Event(EventLevel level, string text) => new(at, EventKind.Serving, level, environment, deployable, text);
        return after.State switch
        {
            // A single node whose role is not primary: nothing failed over, it serves again or still.
            ServingState.FailedOver when after.OnlyNode is not null => known && before!.State == ServingState.Down ? Event(EventLevel.Good, ServesAgain(to)) : null,
            ServingState.FailedOver when from is not null => Event(EventLevel.Warning, $"{FailoverLead}{from}{Arrow}{to}. {after.FailoverDetail}"),
            ServingState.FailedOver => Event(EventLevel.Warning, $"Failed over to {to}. {after.FailoverDetail}"),
            ServingState.Primary when known && before!.State == ServingState.FailedOver => Event(EventLevel.Good, $"{FailbackLead}{from}{Arrow}{to}. The primary is healthy again."),
            ServingState.Primary when known && before!.State == ServingState.Down => Event(EventLevel.Good, ServesAgain(to)),
            ServingState.Primary when known => Event(EventLevel.Info, $"Serving region: {from}{Arrow}{to}."),
            ServingState.Down => Event(EventLevel.Problem, from is null ? NoHealthyNodeLead + "nothing can serve traffic." : $"{NoHealthyNodeLead}{from} no longer serves, and nothing else can."),
            _ => null,
        };
    }

    /// <summary>
    /// The same for every deployable, as a list. A rotation (several primary nodes behind a Front Door endpoint) names
    /// each primary node that left the rotation or is back in it, and keeps "failover" for the move from the primary
    /// nodes to a standby; every other deployable has the one event of <see cref="Serving"/>.
    /// </summary>
    public static IReadOnlyList<DashboardEvent> ServingChanges(ServingAssessment? before, ServingAssessment after, string environment, string deployable, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(after);
        if (after.Rotation is not { } rotation)
        {
            return Serving(before, after, environment, deployable, at) is { } change ? [change] : [];
        }

        var known = before is not null && before.State is not (ServingState.Pending or ServingState.NoNodes);
        if (after.State is ServingState.Pending or ServingState.NoNodes || !known)
        {
            // The first decision: a failover or nothing serving is an event, a rotation is not.
            return after.State == ServingState.Primary || Serving(before, after, environment, deployable, at) is not { } first ? [] : [first];
        }

        DashboardEvent Event(EventLevel level, string text) => new(at, EventKind.Serving, level, environment, deployable, text);
        var serve = string.Create(CultureInfo.InvariantCulture, $"{after.Serving.Count} of {rotation.Count} regions serve traffic");
        switch (before!.State, after.State)
        {
            case (ServingState.Primary, ServingState.Primary):
                {
                    var served = before.Serving.Select(node => node.Name).ToHashSet(StringComparer.Ordinal);
                    return [.. rotation
                    .Where(node => served.Contains(node.Name) != (node.State == HealthState.Healthy))
                    .Select(node => node.State == HealthState.Healthy
                        ? Event(EventLevel.Good, $"{node.Label} is back in the rotation: {serve}.")
                        : Event(EventLevel.Warning, $"{node.Label} left the rotation: {serve}."))];
                }

            case (ServingState.Primary, ServingState.FailedOver):
                return [Event(EventLevel.Warning, $"{FailoverLead}the rotation{Arrow}{after.Expected!.Label}. {after.FailoverDetail}")];
            case (ServingState.Primary, ServingState.Down):
                return [Event(EventLevel.Problem, NoHealthyNodeLead + "the rotation no longer serves, and nothing else can.")];
            case (ServingState.FailedOver, ServingState.Primary):
                return [Event(EventLevel.Good, $"{FailbackLead}{before.Expected!.Label}{Arrow}the rotation. {serve}.")];
            case (ServingState.Down, ServingState.Primary):
                return [Event(EventLevel.Good, $"The rotation serves traffic again: {serve}.")];
            default:
                // Between standbys, or between a standby and nothing: the words of one primary.
                return Serving(before, after, environment, deployable, at) is { } other ? [other] : [];
        }
    }

    /// <summary>
    /// The version pinned in Git for a deployable changed between two readings of the file that holds its pin: the
    /// environment's <c>versions.json</c>, or the deployable's own Kustomize file.
    /// </summary>
    public static DashboardEvent? Pinned(PinnedVersions before, PinnedVersions after, string environment, string deployable, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        if (before.State != PinnedVersionsState.Read || after.State != PinnedVersionsState.Read)
        {
            return null;
        }

        var (old, current) = (before.Of(deployable), after.Of(deployable));
        if (current is null || string.Equals(old, current, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var text = old is null ? $"{deployable}: pinned {current} in Git (its first pin)" : $"{deployable}: pinned {old}{Arrow}{current} in Git";
        return new DashboardEvent(at, EventKind.Pinned, EventLevel.Info, environment, deployable, text);
    }

    /// <summary>The traffic button, started or stopped, in the words of the panel.</summary>
    public static DashboardEvent Traffic(string environment, string text, DateTimeOffset at) =>
        new(at, EventKind.Traffic, EventLevel.Info, environment, null, text);

    /// <summary>The sentence of a node that serves again after nothing could: <c>uat-ui serves traffic again.</c></summary>
    private static string ServesAgain(string? to) => $"{to} serves traffic again.";

    private static EventLevel LevelOf(CheckState state) => state switch
    {
        CheckState.Healthy => EventLevel.Good,
        CheckState.Degraded => EventLevel.Warning,
        CheckState.Unhealthy => EventLevel.Problem,
        _ => EventLevel.Info,
    };

    private static EventLevel LevelOf(HealthState state) => state switch
    {
        HealthState.Healthy => EventLevel.Good,
        HealthState.Unhealthy => EventLevel.Warning,
        _ => EventLevel.Problem,
    };

    private static string HealthWords(NodeObservation before, NodeObservation after, string deployable)
    {
        var label = HealthClassifier.Label(after.State);
        var facts = after.Last switch
        {
            { StatusCode: { } status } => string.Create(CultureInfo.InvariantCulture, $" (HTTP {status})"),
            { Detail: { } detail } => TextReason.Reason(detail),
            _ => string.Empty,
        };
        return before.State == HealthState.Pending
            ? $"{deployable}: {label}{AtFirstCheck}{facts}"
            : $"{deployable}: {HealthClassifier.Label(before.State)}{Arrow}{label}{facts}";
    }
}
