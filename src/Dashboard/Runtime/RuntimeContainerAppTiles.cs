using Dashboard.Health;

namespace Dashboard.Runtime;

internal static class RuntimeContainerAppTiles
{
    /// <summary>The container app a node is, as the page probes it; null for another node, and for one without an address.</summary>
    internal static ContainerAppTarget? ContainerTarget(RuntimeNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.Kind == RuntimeNodeKind.ContainerApp && node.Url is { } url
            ? new ContainerAppTarget(url, node.Deployable is null ? null : node.HealthPath)
            : null;
    }

    /// <summary>What the page probes and reads for a diagram: its container apps, and Resource Health where a box shows it.</summary>
    internal static RuntimeWatch Watch(RuntimeManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        return new RuntimeWatch(
            [.. manifest.Nodes.Select(ContainerTarget).OfType<ContainerAppTarget>().Distinct()],
            // Also where only the list of what is in no environment shows it.
            manifest.Nodes.Any(node => node.Ids is { Count: > 0 })
            || (manifest.Unplaced?.Any(entry => entry.Ids is { Count: > 0 }) ?? false));
    }

    /// <summary>
    /// A container app: the page's own probe (<see cref="ContainerAppProbe"/>), once a minute while the page shows it,
    /// is its state; "Waking" is drawn as a check in progress. Under its address, where the delivery facts say what the
    /// pipeline's hourly health report found for an app <c>system.json</c> declares (the report asks no other), the
    /// result of the last two hours and when, or that there is none, and the counts of 24 hours and 7 days, in neutral
    /// words. An app without an address the browser can ask says what Resource Health said of it.
    /// </summary>
    internal static RuntimeTile Tile(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node)
    {
        if (ContainerTarget(node) is not { } target)
        {
            const string Why = "a container app without a public address this page knows: the browser cannot ask it.";
            return RuntimePayloadBuilder.HealthOrNeutral(ctx, node, Why, NoAddress(), "no public address known");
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

    /// <summary>
    /// The label of a container app tile the browser cannot address: the builder's own shared word
    /// (<see cref="RuntimePayloadBuilder.NoAddress"/>), read through a name this file owns so the tile's no-address
    /// exit spells its own call and never a second copy of the word.
    /// </summary>
    private static string NoAddress() => RuntimePayloadBuilder.NoAddress;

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
            if (ContainerTarget(node) is { } target && probes(target) is { } status)
            {
                seen[node.Alias] = status;
            }
        }

        return seen;
    }
}
