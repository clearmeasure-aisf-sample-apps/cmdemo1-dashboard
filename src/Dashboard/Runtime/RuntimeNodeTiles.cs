using Dashboard.Health;

namespace Dashboard.Runtime;

/// <summary>
/// The tiles of the node kinds this page draws from its own probe or not at all (#2558, slice 5 of #2526): the
/// container app (the page's own probe of it), the unchecked static site, the unprobed node, the node not in the
/// loaded topology, and a node of a kind the page does not know. The web app's, the Front Door's, the database's
/// (<see cref="RuntimeDatabaseTiles"/>) and the dependency's (<see cref="RuntimeDependencyTiles"/>) tiles are their
/// own families; the builder keeps the dispatch and asks this class for these kinds. The neutral helpers the tiles
/// share with the other families (<c>NeutralTile</c>, <c>NotProbedTile</c>, <c>UnprobedUnder</c>, <c>HealthOrNeutral</c>)
/// and the builder's shared word (<c>NoAddress</c>) stay on the builder, reached as <c>RuntimePayloadBuilder.&lt;member&gt;</c>.
/// </summary>
internal static class RuntimeNodeTiles
{
    /// <summary>The label of a neutral tile for an address the topology this page loaded does not name, so no check runs against it.</summary>
    private const string NotChecked = "Not checked";

    /// <summary>
    /// A container app: the page's own probe (<see cref="ContainerAppProbe"/>), once a minute while the page shows it,
    /// is its state; "Waking" is drawn as a check in progress. Under its address, where the delivery facts say what the
    /// pipeline's hourly health report found for an app <c>system.json</c> declares (the report asks no other), the
    /// result of the last two hours and when, or that there is none, and the counts of 24 hours and 7 days, in neutral
    /// words. An app without an address the browser can ask says what Resource Health said of it.
    /// </summary>
    internal static RuntimeTile ContainerAppTile(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node)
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

    /// <summary>
    /// The static site of the environment that is not this page: what Resource Health said of it, or not probed with
    /// its host (or why it has none). One reason, said in the same words on both sides, with the host in brackets
    /// where the node has one.
    /// </summary>
    internal static RuntimeTile UncheckedStaticSiteTile(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node)
    {
        var why = $"the dashboard of this environment{(node.Url is null ? string.Empty : $" ({node.Url.Host})")}. This page does not check it.";
        return RuntimePayloadBuilder.UnprobedUnder(ctx, node, why, node.Url is null ? "its address is not in this deployment" : node.Url.Host);
    }

    /// <summary>A web app or Front Door endpoint whose address the loaded topology does not have: not checked.</summary>
    internal static RuntimeTile NotInTopologyTile(RuntimeNode node) =>
        RuntimePayloadBuilder.NeutralTile(
            node,
            NotChecked,
            "not in topology.json",
            $"{node.Name}: the topology this page loaded has no such address, so it is not checked. Reload the topology, or deploy the dashboard again.");

    /// <summary>A kind this page does not know, with an address: drawn with it, never probed.</summary>
    internal static RuntimeTile OtherNodeTile(RuntimeNode node, Uri url) =>
        RuntimePayloadBuilder.NotProbedTile(node, url.Host, $"{node.Name} ({url.Host}): the dashboard does not check it.");

    /// <summary>
    /// A node with nothing of its own to say: what Resource Health said of it, or not probed under its name. The
    /// reason-free case of <see cref="RuntimePayloadBuilder.UnprobedUnder"/>, kept apart because its title is the bare name, with no reason.
    /// </summary>
    internal static RuntimeTile UnprobedNodeTile(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node) =>
        ctx.Health.Tile(node, string.Empty) ?? RuntimePayloadBuilder.NotProbedTile(node, string.Empty, node.Name);
}
