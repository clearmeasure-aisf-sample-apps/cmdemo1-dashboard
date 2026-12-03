namespace Dashboard.Health;

/// <summary>What one regional node says about its version, as the comparison with the pinned version needs it.</summary>
/// <param name="Label">The region, or the node's name when the topology gives no region.</param>
/// <param name="State">The node's last check.</param>
/// <param name="Version">The version the node last reported.</param>
public sealed record NodeVersion(string Label, HealthState State, string? Version)
{
    /// <summary>The reason a <see cref="HealthState.Pending" /> node's version is not known: <c>is being checked</c>.</summary>
    private const string BeingCheckedReason = "is being checked";

    /// <summary>The reason a <see cref="HealthState.Unreachable" /> node's version is not known: <c>is unreachable</c>.</summary>
    private const string UnreachableReason = "is unreachable";

    /// <summary>
    /// The reason a node that answered its check (<see cref="HealthState.Healthy" /> or <see cref="HealthState.Unhealthy" />,
    /// or any other state) gave no version: <c>reports no version</c>.
    /// </summary>
    private const string NoVersionReason = "reports no version";

    /// <summary>The space between the node's label and the reason: <c>eastus2 is unreachable</c>.</summary>
    private const string ReasonLead = " ";

    /// <summary>
    /// The version the node runs now, without build metadata; null when that is not known. A node that did not answer
    /// its last check is not known, although the dashboard remembers the version it reported before.
    /// </summary>
    public string? Running => State is HealthState.Healthy or HealthState.Unhealthy ? VersionText.Display(Version) : null;

    /// <summary>Why the running version is not known, as the end of a sentence that starts with the label.</summary>
    public string UnknownReason => State switch
    {
        HealthState.Pending => BeingCheckedReason,
        HealthState.Unreachable => UnreachableReason,
        _ => NoVersionReason,
    };

    /// <summary>The node's label and why its running version is not known: <c>eastus2 is unreachable</c>.</summary>
    internal string UnknownClause => $"{Label}{ReasonLead}{UnknownReason}";
}
