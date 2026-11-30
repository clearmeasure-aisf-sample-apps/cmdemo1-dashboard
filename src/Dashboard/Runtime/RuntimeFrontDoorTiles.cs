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
                ? string.Create(CultureInfo.InvariantCulture, $"rotates over {rotation.Count} regions")
                : string.Create(CultureInfo.InvariantCulture, $"rotates over {assessment.Serving.Count} of {rotation.Count} regions"),
            RuntimeLineTone.Plain),
        ServingState.Primary => new RuntimeTileLine($"routes to {assessment.Expected!.Label} (priority 1)", RuntimeLineTone.Plain),
        ServingState.FailedOver => new RuntimeTileLine($"routes to {assessment.Expected!.Label} (failed over)", RuntimeLineTone.Serving),
        ServingState.Down => new RuntimeTileLine("no healthy origin", RuntimeLineTone.Plain),
        ServingState.NoNodes => new RuntimeTileLine("no origins in the topology", RuntimeLineTone.Muted),
        _ => new RuntimeTileLine("origins being checked", RuntimeLineTone.Muted),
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
            null => "not checked yet",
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
            return new RuntimeTileLine("version not known", RuntimeLineTone.Muted);
        }

        return RuntimeTileLine.Of(RuntimeLineTone.Strong, [new RuntimeTextPart("version "), new RuntimeTextPart(version, deployable is null ? null : VersionLink(deployable, version))]);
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
            VersionState.Pending => new RuntimeTileLine("reading the pinned version", RuntimeLineTone.Unknown),
            VersionState.NotDeployed => new RuntimeTileLine("no pinned version", RuntimeLineTone.Unknown),
            VersionState.PinnedUnknown => new RuntimeTileLine("pinned version not known", RuntimeLineTone.Unknown),
            _ when Has(versions.Differing) => new RuntimeTileLine($"differs from pinned {versions.Pinned}", RuntimeLineTone.Differs),
            _ when Has(versions.Matching) => new RuntimeTileLine($"pinned {versions.Pinned}: in sync", RuntimeLineTone.InSync),
            _ => new RuntimeTileLine($"pinned {versions.Pinned}: not compared", RuntimeLineTone.Unknown),
        };
    }
}
