namespace Dashboard.Runtime;

/// <summary>
/// The tile of a node no check of the monitor speaks for (#2569, after #2526): the static site of the environment
/// that is not this page, a web app or Front Door endpoint the loaded topology does not have, an undeployed Front Door
/// endpoint (<see cref="RuntimeFrontDoorTiles.Undeployed"/>), a node of a kind this page does not know, and a node with
/// nothing of its own to say (a resource among them). Each is neutral, in the builder's tile words of
/// <see cref="RuntimePayloadBuilder"/>, or says what Resource Health last said of it.
/// </summary>
internal static class RuntimeUncheckedTiles
{
    /// <summary>The subject of the static site that is not this page, with its host in brackets where it has one.</summary>
    private const string ThisEnvironmentsDashboard = "the dashboard of this environment";

    /// <summary>The tile of a node without a monitor target, by its kind.</summary>
    internal static RuntimeTile Tile(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node) =>
        node.Kind switch
        {
            RuntimeNodeKind.StaticSite => UncheckedStaticSiteTile(ctx, node),
            RuntimeNodeKind.FrontDoor when node.Url is null => RuntimeFrontDoorTiles.Undeployed(node),
            RuntimeNodeKind.WebApp or RuntimeNodeKind.FrontDoor => NotInTopologyTile(node),
            RuntimeNodeKind.Other when node.Url is { } url => OtherNodeTile(node, url),
            _ => UnprobedNodeTile(ctx, node),
        };

    /// <summary>
    /// The static site of the environment that is not this page: what Resource Health said of it, or not probed with
    /// its host (or why it has none). One reason, said in the same words on both sides, with the host in brackets
    /// where the node has one.
    /// </summary>
    private static RuntimeTile UncheckedStaticSiteTile(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node)
    {
        var why = $"{(node.Url is null ? ThisEnvironmentsDashboard : RuntimeTileShared.NameAndHost(ThisEnvironmentsDashboard, node.Url.Host))}. This page does not check it.";
        return RuntimeTileShared.UnprobedUnder(ctx, node, why, node.Url is null ? "its address is not in this deployment" : node.Url.Host);
    }

    /// <summary>A web app or Front Door endpoint whose address the loaded topology does not have: not checked.</summary>
    private static RuntimeTile NotInTopologyTile(RuntimeNode node) =>
        RuntimeTileShared.NeutralTile(
            node,
            RuntimePayloadBuilder.NotChecked,
            "not in topology.json",
            $"{node.Name}: the topology this page loaded has no such address, so it is not checked. Reload the topology, or deploy the dashboard again.");

    /// <summary>A kind this page does not know, with an address: drawn with it, never probed.</summary>
    private static RuntimeTile OtherNodeTile(RuntimeNode node, Uri url) =>
        RuntimeTileShared.NotProbedTile(node, url.Host, $"{RuntimeTileShared.NameAndHost(node.Name, url.Host)}: the dashboard does not check it.");

    /// <summary>
    /// A node with nothing of its own to say: what Resource Health said of it, or not probed under its name. The
    /// reason-free case of <see cref="RuntimeTileShared.UnprobedUnder"/>, kept apart because its title is the bare
    /// name, with no reason.
    /// </summary>
    private static RuntimeTile UnprobedNodeTile(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node) =>
        ctx.Health.Tile(node, string.Empty) ?? RuntimeTileShared.NotProbedTile(node, string.Empty, node.Name);
}
