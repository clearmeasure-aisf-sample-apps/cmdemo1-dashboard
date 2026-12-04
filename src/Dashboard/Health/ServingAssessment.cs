namespace Dashboard.Health;

/// <summary>
/// Which node is expected to serve a deployable's traffic: the first healthy node in priority order (primary nodes,
/// then the others, each in the order of the topology), and whether the Front Door endpoint agrees. A deployable with
/// a Front Door endpoint and more than one primary node is a rotation: the Front Door rotates over every healthy
/// primary node, and a standby serves only when no primary node is healthy.
/// </summary>
/// <param name="OnlyNode">
/// The only node of a deployable without a Front Door endpoint (one app at one public address, as in a cluster); null
/// for every other deployable. Nothing can take over from such a node, so its words name no primary, no standby, no
/// region and no failover: it serves, or it does not.
/// </param>
/// <param name="Rotation">
/// The primary nodes the Front Door rotates over, in the order of the topology; null for a deployable that is not a
/// rotation. <see cref="Expected"/> is then the first of them that is healthy.
/// </param>
/// <param name="FrontDoorState">
/// The state of the deployable's Front Door endpoint; null when it has none. The one part that says the endpoint:
/// <see cref="FrontDoor"/> is read from it, so an absent endpoint and an agreement about one cannot be said apart.
/// </param>
public sealed record ServingAssessment(
    ServingState State,
    NodeHealth? Expected,
    NodeHealth? FailedPrimary,
    HealthState? FrontDoorState,
    NodeHealth? OnlyNode = null,
    IReadOnlyList<NodeHealth>? Rotation = null)
{
    /// <summary>How many nodes that left a rotation the headline names before it counts the rest.</summary>
    public const int MostNamed = 3;

    /// <summary>
    /// Whether the Front Door endpoint shows what the nodes predict, read from <see cref="FrontDoorState"/> and
    /// <see cref="State"/>: <see cref="FrontDoorAgreement.NotPresent"/> exactly when there is no endpoint.
    /// </summary>
    public FrontDoorAgreement FrontDoor => Compare(State, FrontDoorState);

    public bool IsFailedOver => State == ServingState.FailedOver;

    /// <summary>
    /// The shape of the deployable, said once from the two optional parts (see <see cref="ServingShape.Of"/>): every
    /// member below reads it instead of asking the parts again. Private, so the public surface and the words of the
    /// record stay its own.
    /// </summary>
    private ServingShape Shape => ServingShape.Of(OnlyNode, Rotation);

    /// <summary>True when the Front Door rotates over several primary nodes.</summary>
    public bool IsRotation => Shape is ServingShape.Rotation;

    /// <summary>
    /// The nodes expected to serve the traffic: every healthy primary node of a rotation, and otherwise the one node
    /// <see cref="Expected"/> names (none when nothing serves or nothing is decided).
    /// </summary>
    public IReadOnlyList<NodeHealth> Serving =>
        Shape is ServingShape.Rotation rotation && State == ServingState.Primary ? rotation.Healthy
        : Expected is null ? []
        : [Expected];

    /// <summary>The primary nodes of a rotation that are not healthy, in the order of the topology; none without a rotation.</summary>
    public IReadOnlyList<NodeHealth> OutOfRotation =>
        Shape is ServingShape.Rotation rotation ? rotation.NotHealthy : [];

    /// <summary>The headline in the words of the deployable's shape: a rotation, an only node, or a plain deployable.</summary>
    public string Headline => Shape switch
    {
        ServingShape.Rotation rotation => RotationWords(rotation),
        ServingShape.Only only => OnlyNodeWords(only.Node),
        _ => PlainWords(),
    };

    /// <summary>A rotation names regions in the plural: the Front Door rotates over several.</summary>
    private string RotationWords(ServingShape.Rotation rotation) => State switch
    {
        ServingState.Pending => RotationPending,
        ServingState.Primary => RotationHeadline(rotation.Primaries.Count, rotation.NotHealthy),
        ServingState.FailedOver => FailedOverWords(),
        _ => NoRegionHealthy,
    };

    /// <summary>The only node names no primary, no standby and no failover: it serves, or it does not.</summary>
    private string OnlyNodeWords(NodeHealth only) => State switch
    {
        ServingState.Pending => $"{CheckingLead}{only.Label}",
        ServingState.Primary or ServingState.FailedOver => $"{ServesLead}{only.Label}",
        _ => $"{NotServingLead}{only.Label}",
    };

    /// <summary>A plain deployable names the one node expected to serve.</summary>
    private string PlainWords() => State switch
    {
        ServingState.NoNodes => NoNodesWords,
        ServingState.Pending => PlainPending,
        ServingState.Primary => $"{ExpectedLead}{Expected!.Label}{PrimaryTail}",
        ServingState.FailedOver => FailedOverWords(),
        _ => NoHealthyNodeWords,
    };

    /// <summary>A rotation and a plain deployable fail over in the same words.</summary>
    private string FailedOverWords() => $"{FailedOverLead}{Expected!.Label}";

    /// <summary>
    /// Why the deployable failed over; null in every other state, and for a single node. It asks for the only node
    /// part itself rather than <see cref="Shape"/>, where a rotation outranks it: an assessment handed both a rotation
    /// and an only node (which <see cref="Assess"/> never builds) has always told no detail.
    /// </summary>
    public string? FailoverDetail => State != ServingState.FailedOver || OnlyNode is not null
        ? null
        : FailedPrimary is null
            ? $"No primary node is healthy; {ExpectedToServe(Expected!)}"
            : $"Primary {FailedPrimary.Label} is {HealthClassifier.Sentence(FailedPrimary.State)}; {ExpectedToServe(Expected!)}";

    /// <summary>The words <see cref="FailoverDetail" /> ends with in both arms: <c>{label} is expected to serve traffic.</c>.</summary>
    private static string ExpectedToServe(NodeHealth node) => $"{node.Label} is expected to serve traffic.";

    /// <summary>The words <see cref="FrontDoorText" /> says before the healthy arm's <c>healthy.</c> and the not-healthy arm's state: <c>Front Door agrees: it is </c>.</summary>
    private const string AgreesLead = "Front Door agrees: it is ";

    /// <summary>The words <see cref="FrontDoorText" /> says before both disagrees arms: <c>Front Door disagrees: it is </c>.</summary>
    private const string DisagreesLead = "Front Door disagrees: it is ";

    /// <summary>The words <see cref="FrontDoorText" /> names when <see cref="Expected"/> is null: <c>a node</c>.</summary>
    private const string SomeNode = "a node";

    /// <summary>The words <see cref="RotationHeadline" /> says before both returns: <c>Front Door rotates over </c>.</summary>
    private const string RotatesLead = "Front Door rotates over ";

    /// <summary>
    /// The words <see cref="RotationWords" /> says while the rotation is being checked: <c>Checking which regions serve traffic</c>.
    /// Plural on purpose: a rotation has several regions, unlike <see cref="PlainPending" />.
    /// </summary>
    private const string RotationPending = "Checking which regions serve traffic";

    /// <summary>The words <see cref="RotationWords" /> says when no node of the rotation is healthy: <c>No region is healthy</c>.</summary>
    private const string NoRegionHealthy = "No region is healthy";

    /// <summary>The words <see cref="OnlyNodeWords" /> says before the label while the only node is being checked: <c>Checking </c>.</summary>
    private const string CheckingLead = "Checking ";

    /// <summary>The words <see cref="OnlyNodeWords" /> says before the label when the only node serves: <c>Serves traffic: </c>.</summary>
    private const string ServesLead = "Serves traffic: ";

    /// <summary>The words <see cref="OnlyNodeWords" /> says before the label when the only node does not serve: <c>Not serving: </c>.</summary>
    private const string NotServingLead = "Not serving: ";

    /// <summary>The words <see cref="PlainWords" /> says when the topology has no nodes: <c>No nodes in the topology</c>.</summary>
    private const string NoNodesWords = "No nodes in the topology";

    /// <summary>
    /// The words <see cref="PlainWords" /> says while the deployable is being checked: <c>Checking which region serves traffic</c>.
    /// Singular on purpose: one region serves a plain deployable, unlike <see cref="RotationPending" />.
    /// </summary>
    private const string PlainPending = "Checking which region serves traffic";

    /// <summary>The words <see cref="PlainWords" /> says before the primary node's label: <c>Expected to serve traffic: </c>.</summary>
    private const string ExpectedLead = "Expected to serve traffic: ";

    /// <summary>The words <see cref="PlainWords" /> says after the primary node's label: <c> (primary)</c>.</summary>
    private const string PrimaryTail = " (primary)";

    /// <summary>
    /// The words <see cref="PlainWords" /> says when no node is healthy: <c>No healthy node: nothing can serve traffic</c>.
    /// Not <c>EventDetector.NoHealthyNodeLead</c>, which leads a different event sentence.
    /// </summary>
    private const string NoHealthyNodeWords = "No healthy node: nothing can serve traffic";

    /// <summary>The words <see cref="FailedOverWords" /> says before the standby's label: <c>Failed over to </c>.</summary>
    private const string FailedOverLead = "Failed over to ";

    /// <summary>Whether the Front Door endpoint shows what the nodes predict; null without a Front Door endpoint.</summary>
    public string? FrontDoorText => FrontDoor switch
    {
        FrontDoorAgreement.NotPresent => null,
        FrontDoorAgreement.Pending => "Front Door is being checked.",
        FrontDoorAgreement.Agrees when FrontDoorState == HealthState.Healthy => $"{AgreesLead}healthy.",
        FrontDoorAgreement.Agrees => $"{AgreesLead}{HealthClassifier.Sentence(FrontDoorState)} too.",
        _ when FrontDoorState == HealthState.Healthy => $"{DisagreesLead}healthy although no node is.",
        _ => $"{DisagreesLead}{HealthClassifier.Sentence(FrontDoorState)} although {Expected?.Label ?? SomeNode} is healthy.",
    };

    public static ServingAssessment Assess(IEnumerable<NodeHealth> nodes, HealthState? frontDoor)
    {
        ArgumentNullException.ThrowIfNull(nodes);

        // OrderBy is stable: within primaries and within standbys, the order of the topology is the priority.
        var byPriority = nodes.OrderBy(node => node.IsPrimary ? 0 : 1).ToList();
        var primaries = byPriority.Where(node => node.IsPrimary).ToList();
        if (frontDoor is not null && primaries.Count > 1)
        {
            var (rotating, first) = DecideRotation(primaries, byPriority);
            // No primary is named as the failed one: the detail says that none is healthy.
            return Decided(rotating, first, frontDoor, rotation: primaries);
        }

        var (state, expected) = Decide(byPriority);
        var failedPrimary = state == ServingState.FailedOver ? byPriority.FirstOrDefault(node => node.IsPrimary) : null;
        var single = frontDoor is null && byPriority.Count == 1 ? byPriority[0] : null;
        return Decided(state, expected, frontDoor, failedPrimary, onlyNode: single);
    }

    /// <summary>
    /// The one way a decision becomes an assessment: the Front Door endpoint is handed over the same for every shape
    /// (the agreement is read from it), and the shape is the one of <paramref name="onlyNode"/> and
    /// <paramref name="rotation"/> that is set (<paramref name="onlyNode"/> for a lone node without a Front Door endpoint, <paramref name="rotation"/> for the
    /// primary nodes a Front Door rotates over, neither for a plain deployable).
    /// </summary>
    private static ServingAssessment Decided(
        ServingState state,
        NodeHealth? expected,
        HealthState? frontDoor,
        NodeHealth? failedPrimary = null,
        NodeHealth? onlyNode = null,
        IReadOnlyList<NodeHealth>? rotation = null) =>
        new(
            State: state,
            Expected: expected,
            FailedPrimary: failedPrimary,
            FrontDoorState: frontDoor,
            OnlyNode: onlyNode,
            Rotation: rotation);

    /// <summary>
    /// A rotation is decided when every primary node is checked: the healthy ones serve. With none healthy, the
    /// standbys are taken in the order of the topology, as for one primary.
    /// </summary>
    private static (ServingState State, NodeHealth? Expected) DecideRotation(List<NodeHealth> primaries, List<NodeHealth> byPriority)
    {
        if (primaries.Any(node => node.State == HealthState.Pending))
        {
            return (ServingState.Pending, null);
        }

        return primaries.FirstOrDefault(node => node.State == HealthState.Healthy) is { } healthy
            ? (ServingState.Primary, healthy)
            : Decide(byPriority);
    }

    /// <summary><c>Front Door rotates over 10 of 11 regions: wus3 is not healthy</c>.</summary>
    private static string RotationHeadline(int count, IReadOnlyList<NodeHealth> stopped)
    {
        if (stopped.Count == 0)
        {
            return $"{RotatesLead}{count} regions: all healthy";
        }

        var listed = NamedList.Words([.. stopped.Select(node => node.Label)], MostNamed);
        return $"{RotatesLead}{count - stopped.Count} of {count} regions: {listed} {Plural.Be(stopped.Count)} not healthy";
    }

    private static (ServingState State, NodeHealth? Expected) Decide(List<NodeHealth> byPriority)
    {
        if (byPriority.Count == 0)
        {
            return (ServingState.NoNodes, null);
        }

        foreach (var node in byPriority)
        {
            if (node.State == HealthState.Healthy)
            {
                return (node.IsPrimary ? ServingState.Primary : ServingState.FailedOver, node);
            }

            // A node with a higher priority than every healthy one is still unchecked: no decision yet.
            if (node.State == HealthState.Pending)
            {
                return (ServingState.Pending, null);
            }
        }

        return (ServingState.Down, null);
    }

    private static FrontDoorAgreement Compare(ServingState state, HealthState? frontDoor)
    {
        if (frontDoor is null)
        {
            return FrontDoorAgreement.NotPresent;
        }

        if (frontDoor == HealthState.Pending || state is ServingState.Pending or ServingState.NoNodes)
        {
            return FrontDoorAgreement.Pending;
        }

        var nodeServes = state is ServingState.Primary or ServingState.FailedOver;
        return nodeServes == (frontDoor == HealthState.Healthy) ? FrontDoorAgreement.Agrees : FrontDoorAgreement.Disagrees;
    }

}
