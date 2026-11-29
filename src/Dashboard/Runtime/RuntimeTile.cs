namespace Dashboard.Runtime;

/// <summary>The tile drawn into a node's slot, and the look of its box.</summary>
/// <param name="Alias">The node's alias.</param>
/// <param name="State"><c>healthy</c>, <c>unhealthy</c>, <c>unreachable</c>, <c>checking</c> or <c>neutral</c> (not probed).</param>
/// <param name="Label">The badge's word: the state, never colour alone.</param>
/// <param name="Facts">Next to the badge: HTTP status and latency, or why there is none.</param>
/// <param name="Lines">The lines under the badge, top to bottom.</param>
/// <param name="History">The last checks, oldest first, as states; null for a node that is not checked.</param>
/// <param name="Title">The tooltip of the whole node.</param>
/// <param name="Link">Where the badge leads (Live Metrics); null without a link.</param>
/// <param name="NameLink">Where the node's name leads (the resource in the Azure portal); null without a link.</param>
/// <param name="Deployment">The mark of a deployment of the node's deployable to this environment; null without one.</param>
public sealed record RuntimeTile(
    string Alias,
    string State,
    string Label,
    string? Facts,
    IReadOnlyList<RuntimeTileLine> Lines,
    IReadOnlyList<string>? History,
    string Title,
    RuntimeLink? Link = null,
    RuntimeLink? NameLink = null,
    RuntimeDeployment? Deployment = null)
{
    /// <summary>
    /// The general monitored shape: every required field named, no links or deployment. The links and the deployment
    /// mark are put on afterwards with <c>with</c>, where the topology or the deployment file has one for the node.
    /// </summary>
    /// <param name="Alias">The node's alias.</param>
    /// <param name="State">The state word at the JSON boundary (<see cref="RuntimeStateWords"/>).</param>
    /// <param name="Label">The badge's word.</param>
    /// <param name="Facts">HTTP status and latency, or why there is none; null without them.</param>
    /// <param name="Lines">The lines under the badge, top to bottom.</param>
    /// <param name="History">The last checks, oldest first, as state words; null for a node that is not checked.</param>
    /// <param name="Title">The tooltip of the whole node.</param>
    public static RuntimeTile Checked(string alias, string state, string label, string? facts, IReadOnlyList<RuntimeTileLine> lines, IReadOnlyList<string>? history, string title) =>
        new(alias, state, label, facts, lines, history, title);

    /// <summary>
    /// The neutral shape: not probed, or a box the browser cannot ask. No facts, no history, no links — the label
    /// and the line say in words why the page has nothing else to show.
    /// </summary>
    /// <param name="Alias">The node's alias.</param>
    /// <param name="Label">The badge's word: the reason in words, never colour alone.</param>
    /// <param name="Lines">The lines under the badge; empty for a bare box.</param>
    /// <param name="Title">The tooltip of the whole node.</param>
    public static RuntimeTile Neutral(string alias, string label, IReadOnlyList<RuntimeTileLine> lines, string title) =>
        new(alias, TileState.Neutral.Word(), label, null, lines, null, title);

    /// <summary>
    /// The reachable shape: a passing health check reached the node. Healthy, labelled <c>Reachable</c>, one line,
    /// no history, no links — the line and the title say who reached it and what the check found.
    /// </summary>
    /// <param name="Alias">The node's alias.</param>
    /// <param name="Line">The one line under the badge.</param>
    /// <param name="Facts">The facts beside the badge; null without them.</param>
    /// <param name="Title">The tooltip of the whole node.</param>
    public static RuntimeTile Reachable(string alias, RuntimeTileLine line, string? facts, string title) =>
        new(alias, TileState.Healthy.Word(), "Reachable", facts, [line], null, title);
}
