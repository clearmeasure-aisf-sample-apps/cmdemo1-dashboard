namespace Dashboard.Health;

/// <summary>
/// The version the deployment pinned in Git for one deployable of one environment, next to the versions its nodes
/// run. Versions are compared without build metadata (the part from <c>+</c>) and without regard to case. A node whose
/// version is not known (unreachable, not checked yet, no version reported) is left out of the comparison: it never
/// makes the versions differ.
/// </summary>
public sealed record VersionAssessment(
    VersionState State,
    string? Pinned,
    IReadOnlyList<NodeVersion> Matching,
    IReadOnlyList<NodeVersion> Differing,
    IReadOnlyList<NodeVersion> Unknown,
    string Headline,
    string? Detail)
{
    private const string InSyncWord = "In sync";
    private const string DiffersWord = "Differs";
    private const string NotComparedWord = "Not compared";
    private const string NoPinnedVersion = "No pinned version";

    /// <summary>The headline while the pinned version is still being read: <c>Reading the pinned version</c>.</summary>
    private const string ReadingHeadline = "Reading the pinned version";

    /// <summary>The headline when the pinned-version file could not be read: <c>Pinned version not known</c>.</summary>
    private const string PinnedUnknownHeadline = "Pinned version not known";

    /// <summary>
    /// The reason said when the file could not be read and no reason came with it:
    /// <c>versions.json could not be read: no reason given.</c>
    /// </summary>
    private const string NoReasonGiven = "no reason given";

    /// <summary>The lead of the headline before the pinned version: <c>Pinned 2.4.43</c>.</summary>
    private const string PinnedLead = "Pinned ";

    /// <summary>The verb between a node's label and the version it runs: <c>westus3 runs 2.4.43</c>.</summary>
    private const string RunsWord = " runs ";

    /// <summary>
    /// The words between the node count and the version when the nodes are in sync, read by both the all-nodes and
    /// the some-nodes arm: <c>all 3 nodes run 2.4.43</c> and <c>2 of 3 nodes run 2.4.43</c>.
    /// </summary>
    private const string NodesRunWord = " nodes run ";

    /// <summary>The clause when the deployable has no nodes to compare: <c>Not compared: the deployable has no nodes.</c></summary>
    private const string NoNodes = "the deployable has no nodes";

    /// <summary>
    /// The separator between the node clauses of <see cref="Nodes"/>: the one <see cref="CardParts.PartSeparator" />
    /// holds, so the node list never drifts from the card lines beside it. The name is kept so the join reads as the
    /// separator of nodes, not of card parts.
    /// </summary>
    private const string NodeSeparator = CardParts.PartSeparator;

    /// <summary>
    /// The lead between a version headline and what it says, and the separator before the unknown-nodes clause: the one
    /// <see cref="CardParts.LabelLead" /> holds, so the headline never drifts from the card lines beside it. The name is
    /// kept so the join reads as the lead of a word, not of a card part.
    /// </summary>
    private const string WordLead = CardParts.LabelLead;

    /// <summary>
    /// The separator between the known-nodes clause and the unknown-nodes clause: the version tooltip joins its clauses
    /// the way every tooltip does, with <see cref="TooltipClauses.ClauseSeparator"/> of <see cref="TooltipClauses"/>.
    /// </summary>
    private const string ClauseSeparator = TooltipClauses.ClauseSeparator;

    public bool Differs => State == VersionState.Differs;

    /// <summary>The whole line in words, for a tooltip and for tests.</summary>
    public string Text => Detail is null ? Headline : $"{Headline}. {Detail}";

    /// <param name="pinned">The last reading of the file that holds the deployable's pin.</param>
    /// <param name="deployable">The deployable's name: its key in the reading.</param>
    /// <param name="nodes">What the deployable's nodes run.</param>
    /// <param name="file">The name of that file, for the words; <c>versions.json</c> when not given.</param>
    public static VersionAssessment Assess(PinnedVersions pinned, string deployable, IEnumerable<NodeVersion> nodes, string? file = null)
    {
        ArgumentNullException.ThrowIfNull(pinned);
        ArgumentNullException.ThrowIfNull(deployable);
        ArgumentNullException.ThrowIfNull(nodes);
        file ??= PinnedVersions.FileName;

        switch (pinned.State)
        {
            case PinnedVersionsState.NotTracked:
            case PinnedVersionsState.Pending:
                return Without(VersionState.Pending, ReadingHeadline, null);
            case PinnedVersionsState.Missing:
                return Without(
                    VersionState.NotDeployed,
                    NoPinnedVersion,
                    $"{file} was not found: nothing was deployed here yet, or the repository is not public.");
            case PinnedVersionsState.Unavailable:
                return Without(
                    VersionState.PinnedUnknown,
                    PinnedUnknownHeadline,
                    $"{file} could not be read: {pinned.Detail ?? NoReasonGiven}.");
        }

        if (VersionText.Display(pinned.Of(deployable)) is not { } version)
        {
            return Without(
                VersionState.NotDeployed,
                NoPinnedVersion,
                $"{file} has no entry for {deployable}: it was not deployed here yet.");
        }

        var tally = Tally(nodes, version);
        return new VersionAssessment(
            tally.State,
            version,
            tally.Matching,
            tally.Differing,
            tally.Unknown,
            $"{PinnedLead}{version}",
            Describe(tally, version));
    }

    private static VersionAssessment Without(VersionState state, string headline, string? detail) =>
        new(state, null, [], [], [], headline, detail);

    private static bool Same(string? running, string pinned) =>
        string.Equals(running, pinned, StringComparison.OrdinalIgnoreCase);

    /// <summary>Walks the nodes once, reads each node's running version once and puts the node in its list.</summary>
    private static NodeTally Tally(IEnumerable<NodeVersion> nodes, string pinned)
    {
        var tally = new NodeTally([], [], []);
        foreach (var node in nodes)
        {
            var list = node.Running switch
            {
                null => tally.Unknown,
                var running when Same(running, pinned) => tally.Matching,
                _ => tally.Differing,
            };
            list.Add(node);
        }

        return tally;
    }

    /// <summary>The node clause a single node says: its label and the version it runs.</summary>
    private static string Runs(string label, string version) => $"{label}{RunsWord}{version}";

    /// <summary>Joins a list of node clauses with the separator a sentence of nodes uses.</summary>
    private static string Nodes(IEnumerable<string> clauses) => string.Join(NodeSeparator, clauses);

    private static string Describe(NodeTally tally, string version)
    {
        var (matching, differing, unknown) = tally;
        var (total, state) = (tally.Total, tally.State);
        var known = state switch
        {
            // A node in Differing always has a non-null Running: Tally only puts a node there when Running is non-null.
            VersionState.Differs => $"{DiffersWord}{WordLead}{Nodes(differing.Select(node => Runs(node.Label, node.Running!)))}",
            VersionState.InSync when matching.Count == 1 => $"{InSyncWord}{WordLead}{Runs(matching[0].Label, version)}",
            VersionState.InSync when matching.Count == total => $"{InSyncWord}{WordLead}all {total}{NodesRunWord}{version}",
            VersionState.InSync => $"{InSyncWord}{WordLead}{matching.Count} of {total}{NodesRunWord}{version}",
            _ when total == 0 => $"{NotComparedWord}{WordLead}{NoNodes}",
            _ => NotComparedWord,
        };
        if (unknown.Count == 0)
        {
            return $"{known}.";
        }

        var separator = state == VersionState.NodesUnknown ? WordLead : ClauseSeparator;
        return $"{known}{separator}{Nodes(unknown.Select(node => node.UnknownClause))}.";
    }

    /// <summary>
    /// The nodes sorted, in one walk, by what each runs next to the pinned version: every node stands in exactly one
    /// list, in the order it was handed, and the total is the three lists together.
    /// </summary>
    private sealed record NodeTally(List<NodeVersion> Matching, List<NodeVersion> Differing, List<NodeVersion> Unknown)
    {
        public int Total => Matching.Count + Differing.Count + Unknown.Count;

        public VersionState State => Differing.Count > 0 ? VersionState.Differs
            : Matching.Count > 0 ? VersionState.InSync
            : VersionState.NodesUnknown;
    }
}
