using System.Globalization;
using Dashboard.Health;

namespace Dashboard.Runtime;

/// <summary>
/// The tile of the Front Door endpoint: how the deployable's serving decision routes traffic (primary, failed over,
/// down), whether its own check agrees with the web apps, and the version whichever node served (#2557, slice 4 of
/// #2526). It shares the checked-node helpers (<see cref="Checked"/>, <see cref="VersionLine"/>, <see cref="PinnedLine"/>)
/// with the web app tile (<see cref="RuntimeWebAppTiles"/>), and the builder's tile words with <see cref="RuntimePayloadBuilder"/>.
/// </summary>
internal static class RuntimeFrontDoorTiles
{
    /// <summary>
    /// The Front Door endpoint the monitor checks: its version, how the deployable's serving decision routes traffic,
    /// and whether its own check agrees with the web apps. Its name leads to the Front Door in Azure.
    /// </summary>
    internal static RuntimeTile Tile(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node, RuntimePayloadBuilder.Entry entry)
    {
        var assessment = entry.Assessment;
        var lines = new List<RuntimeTileLine> { VersionLine(entry.Target, null), RoutingLine(assessment), AgreementLine(assessment.FrontDoor) };
        return Checked(ctx, node, entry.Target, lines, assessment.FrontDoorText) with
        {
            NameLink = RuntimeTargetLink.To(entry.Target, LinkSet.FrontDoor, entry.Deployable.Info.Name),
        };
    }

    /// <summary>
    /// The routing line of the Front Door tile: how the deployable's serving decision routes traffic, in the words
    /// of the assessment's state. Shared with no other tile; the web app tile says the same in its own words.
    /// </summary>
    private static RuntimeTileLine RoutingLine(ServingAssessment assessment) => assessment.State switch
    {
        ServingState.Primary when assessment.Rotation is { } rotation => new RuntimeTileLine(
            assessment.Serving.Count == rotation.Count
                ? string.Create(CultureInfo.InvariantCulture, $"{RotatesOverLead}{rotation.Count}{RegionsTail}")
                : string.Create(CultureInfo.InvariantCulture, $"{RotatesOverLead}{assessment.Serving.Count} of {rotation.Count}{RegionsTail}"),
            RuntimeLineTone.Plain),
        ServingState.Primary => new RuntimeTileLine($"{RoutesToLead}{assessment.Expected!.Label}{PriorityOneTail}", RuntimeLineTone.Plain),
        ServingState.FailedOver => new RuntimeTileLine($"{RoutesToLead}{assessment.Expected!.Label}{FailedOverTail}", RuntimeLineTone.Serving),
        ServingState.Down => new RuntimeTileLine(NoHealthyOriginWords, RuntimeLineTone.Plain),
        ServingState.NoNodes => new RuntimeTileLine(NoOriginsWords, RuntimeLineTone.Muted),
        _ => new RuntimeTileLine(OriginsBeingCheckedWords, RuntimeLineTone.Muted),
    };

    /// <summary>
    /// The agreement line of the Front Door tile: whether the Front Door endpoint's own check agrees with the web
    /// apps, in the words of the assessment's agreement. The three arms share the ending <c>the web apps</c>.
    /// </summary>
    private static RuntimeTileLine AgreementLine(FrontDoorAgreement agreement) => agreement switch
    {
        FrontDoorAgreement.Agrees => new RuntimeTileLine($"agrees with {WebAppsWord}", RuntimeLineTone.Ok),
        FrontDoorAgreement.Disagrees => new RuntimeTileLine($"disagrees with {WebAppsWord}", RuntimeLineTone.Warn),
        _ => new RuntimeTileLine($"being compared with {WebAppsWord}", RuntimeLineTone.Muted),
    };

    /// <summary>The ending the three agreement arms share: <c>the web apps</c>.</summary>
    private const string WebAppsWord = "the web apps";

    /// <summary>The routing words when no origin is healthy: <c>no healthy origin</c>.</summary>
    private const string NoHealthyOriginWords = "no healthy origin";

    /// <summary>The routing words when the topology names no origins: <c>no origins in the topology</c>.</summary>
    private const string NoOriginsWords = "no origins in the topology";

    /// <summary>The routing words while the origins are still being checked: <c>origins being checked</c>.</summary>
    private const string OriginsBeingCheckedWords = "origins being checked";

    /// <summary>The lead of the routing line that rotates: <c>rotates over </c>.</summary>
    private const string RotatesOverLead = "rotates over ";

    /// <summary>The lead of the routing line that routes to a node: <c>routes to </c>.</summary>
    private const string RoutesToLead = "routes to ";

    /// <summary>The tail of a routing line over whole regions: <c> regions</c>.</summary>
    private const string RegionsTail = " regions";

    /// <summary>The tail of the routing line when the primary serves: <c> (priority 1)</c>.</summary>
    private const string PriorityOneTail = " (priority 1)";

    /// <summary>The tail of the routing line when the primary has failed over: <c> (failed over)</c>.</summary>
    private const string FailedOverTail = " (failed over)";

    /// <summary>The facts when the target has no last result: <c>not checked yet</c>.</summary>
    private const string NotCheckedYetWords = "not checked yet";

    /// <summary>The facts when the version is not known: <c>version not known</c>.</summary>
    private const string VersionNotKnownWords = "version not known";

    /// <summary>The lead of the version text part: <c>version </c>.</summary>
    private const string VersionLead = "version ";

    /// <summary>The pinned line while the pinned version is still being read: <c>reading the pinned version</c>.</summary>
    private const string ReadingPinnedWords = "reading the pinned version";

    /// <summary>The pinned line when nothing is pinned for the environment: <c>no pinned version</c>.</summary>
    private const string NoPinnedWords = "no pinned version";

    /// <summary>The pinned line when the pinned version cannot be read: <c>pinned version not known</c>.</summary>
    private const string PinnedNotKnownWords = "pinned version not known";

    /// <summary>The lead of the pinned line when the running version differs: <c>differs from pinned </c>.</summary>
    private const string DiffersFromPinnedLead = "differs from pinned ";

    /// <summary>The lead of the pinned line when the running version matches: <c>pinned </c>.</summary>
    private const string PinnedLead = "pinned ";

    /// <summary>The tail of the pinned line when the running version matches: <c>: in sync</c>.</summary>
    private const string InSyncTail = ": in sync";

    /// <summary>The tail of the pinned line when the running version was not compared: <c>: not compared</c>.</summary>
    private const string NotComparedTail = ": not compared";

    /// <summary>A Front Door endpoint the deployment found no address for: not deployed yet.</summary>
    internal static RuntimeTile Undeployed(RuntimeNode node) =>
        RuntimeTileShared.NeutralTile(
            node,
            RuntimeTileShared.NoAddress,
            "endpoint not deployed yet",
            $"{node.Name}: the deployment found no such endpoint in the Front Door profile. Deploy the dashboard again once the environment has it.");

    /// <summary>
    /// A node this page checks: its state, the facts of its last check, and the title the caller assembles. Shared
    /// with the web app tile (<see cref="RuntimeWebAppTiles"/>).
    /// </summary>
    internal static RuntimeTile Checked(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node, TargetStatus target, List<RuntimeTileLine> lines, string? note = null)
    {
        var last = target.Last;
        var facts = last switch
        {
            null => NotCheckedYetWords,
            { StatusCode: null } => ProbeDefaults.NoAnswer,
            _ => HistoryText.ResultFacts(last, RuntimePayloadBuilder.PartSeparator),
        };

        return new RuntimeTile(
            node.Alias,
            RuntimeStateMapping.StateOf(target.State),
            HealthClassifier.Label(target.State),
            facts,
            lines,
            HistoryWords(target),
            CheckedTitle(ctx, node, target, note));
    }

    /// <summary>
    /// The title of a checked node: its name and state label, its address, when its health check last found it
    /// (with the probe's own detail where it has one), what its recent history says, and the optional note the
    /// caller appends (#2528).
    /// </summary>
    private static string CheckedTitle(RuntimePayloadBuilder.RuntimeTileContext ctx, RuntimeNode node, TargetStatus target, string? note)
    {
        var last = target.Last;
        var title = new List<string> { $"{node.Name}: {HealthClassifier.Label(target.State)}", target.Url.AbsoluteUri };
        if (last is not null)
        {
            title.Add($"Last check {TimeText.Clock(last.CheckedAt, ctx.Zone)}{(last.Detail is { } detail ? $": {detail}" : string.Empty)}");
        }

        title.Add(HistoryText.Describe(target.History));
        if (note is not null)
        {
            title.Add(note);
        }

        return string.Join('\n', title);
    }

    /// <summary>The state words of a checked node's recent history, one per result (#2528).</summary>
    private static IReadOnlyList<string> HistoryWords(TargetStatus target) =>
        [.. target.History.Select(result => RuntimeStateMapping.StateOf(result.State))];

    /// <summary>
    /// The version a node runs. A web app's version leads to its release in Octopus Deploy, or else to the commit its
    /// build names for that version; a Front Door endpoint (no deployable given) answers with the version of whichever
    /// node served, so its version is no link. Shared with the web app tile (<see cref="RuntimeWebAppTiles"/>).
    /// </summary>
    internal static RuntimeTileLine VersionLine(TargetStatus target, DeployableStatus? deployable)
    {
        if (target.Version is not { } version)
        {
            return new RuntimeTileLine(VersionNotKnownWords, RuntimeLineTone.Muted);
        }

        return RuntimeTileLine.Of(RuntimeLineTone.Strong, [new RuntimeTextPart(VersionLead), new RuntimeTextPart(version, deployable is null ? null : VersionLink(deployable, version))]);
    }

    /// <summary>Where a version leads: the release in Octopus Deploy, or else the commit of the build with that version.</summary>
    public static RuntimeLink? VersionLink(DeployableStatus deployable, string version)
    {
        ArgumentNullException.ThrowIfNull(deployable);
        if (LinkText.Release(deployable.Info.ProjectUrl, version) is { } release)
        {
            return RuntimeLink.To(release, LinkText.ReleaseTitle(deployable.Info.Name, version));
        }

        return deployable.Build is { CommitUrl: { } commit, Commit: { } sha } build && string.Equals(build.Version, version, StringComparison.OrdinalIgnoreCase)
            ? RuntimeLink.To(commit, LinkText.CommitTitle(sha))
            : null;
    }

    /// <summary>
    /// This node's part of the comparison with the version pinned in Git; null when nothing is pinned for the
    /// environment. Shared with the web app tile (<see cref="RuntimeWebAppTiles"/>).
    /// </summary>
    internal static RuntimeTileLine? PinnedLine(VersionAssessment? versions, TargetStatus target)
    {
        if (versions is null)
        {
            return null;
        }

        var label = target.Label;
        bool Has(IReadOnlyList<NodeVersion> nodes) => nodes.Any(node => node.Label == label);
        return versions.State switch
        {
            VersionState.Pending => new RuntimeTileLine(ReadingPinnedWords, RuntimeLineTone.Unknown),
            VersionState.NotDeployed => new RuntimeTileLine(NoPinnedWords, RuntimeLineTone.Unknown),
            VersionState.PinnedUnknown => new RuntimeTileLine(PinnedNotKnownWords, RuntimeLineTone.Unknown),
            _ when Has(versions.Differing) => new RuntimeTileLine($"{DiffersFromPinnedLead}{versions.Pinned}", RuntimeLineTone.Differs),
            _ when Has(versions.Matching) => new RuntimeTileLine($"{PinnedLead}{versions.Pinned}{InSyncTail}", RuntimeLineTone.InSync),
            _ => new RuntimeTileLine($"{PinnedLead}{versions.Pinned}{NotComparedTail}", RuntimeLineTone.Unknown),
        };
    }
}
