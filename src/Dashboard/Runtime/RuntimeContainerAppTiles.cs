using Dashboard.Health;

namespace Dashboard.Runtime;

/// <summary>
/// The tile of a container app: the page's own probe of it (<see cref="ContainerAppProbe"/>) and, under its address,
/// what the pipeline's hourly health report last found there (<see cref="HourlyCheckText"/>) (#2569, after #2526). It
/// also keeps what the page's probes last saw of each container app (<see cref="Probes"/>), which the database tiles
/// and the edge marks read. It builds on the builder's tile words and helpers of <see cref="RuntimePayloadBuilder"/>.
/// </summary>
internal static class RuntimeContainerAppTiles
{
    /// <summary>
    /// A container app: the page's own probe (<see cref="ContainerAppProbe"/>), once a minute while the page shows it,
    /// is its state; "Waking" is drawn as a check in progress. Under its address, where the delivery facts say what the
    /// pipeline's hourly health report found for an app <c>system.json</c> declares (the report asks no other), the
    /// result of the last two hours and when, or that there is none, and the counts of 24 hours and 7 days, in neutral
    /// words. An app without an address the browser can ask says what Resource Health said of it.
    /// </summary>
    internal static RuntimeTile Tile(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node)
    {
        if (RuntimePayloadBuilder.ContainerTarget(node) is not { } target)
        {
            const string Why = "a container app without a public address this page knows: the browser cannot ask it.";
            return RuntimePayloadBuilder.HealthOrNeutral(ctx, node, Why, RuntimePayloadBuilder.NoAddress, "no public address known");
        }

        var status = ctx.Probes?.Invoke(target) ?? ContainerAppStatus.NotYet;
        var lines = new List<RuntimeTileLine> { new(target.Url.Host, RuntimeLineTone.Muted) };
        var title = ContainerAppText.Title(node.Name, target, status, ctx.Zone);
        if (node.Deployable is not null && ctx.Hourly is not null && ctx.Now is { } moment)
        {
            var reports = ctx.Hourly.FirstOrDefault(entry => string.Equals(entry.Name, node.Deployable, StringComparison.OrdinalIgnoreCase));
            lines.Add(new RuntimeTileLine(HourlyCheckText.Result(reports, moment), HourlyCheckText.RecentResult(reports, moment) is null ? RuntimeLineTone.Muted : RuntimeLineTone.Plain));
            if (HourlyCheckText.Counts(reports) is { } counts)
            {
                lines.Add(new RuntimeTileLine(counts, RuntimeLineTone.Muted));
            }

            title = $"{title}\n{HourlyCheckText.Title(reports, moment, ctx.Zone)}";
        }

        return new RuntimeTile(node.Alias, RuntimeStateMapping.StateOf(status.State), ContainerAppText.Label(status.State), ContainerAppText.Facts(status), lines, null, title);
    }

    /// <summary>What the page's probes last saw of each container app, by the node's alias.</summary>
    internal static Dictionary<string, ContainerAppStatus> Probes(RuntimeManifest manifest, Func<ContainerAppTarget, ContainerAppStatus?>? probes)
    {
        var seen = new Dictionary<string, ContainerAppStatus>(StringComparer.Ordinal);
        if (probes is null)
        {
            return seen;
        }

        foreach (var node in manifest.Nodes)
        {
            if (RuntimePayloadBuilder.ContainerTarget(node) is { } target && probes(target) is { } status)
            {
                seen[node.Alias] = status;
            }
        }

        return seen;
    }
}
