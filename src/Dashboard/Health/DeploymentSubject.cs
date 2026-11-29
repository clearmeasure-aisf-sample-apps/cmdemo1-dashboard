namespace Dashboard.Health;

/// <summary>
/// The identity of where a deployment is read for: the system's slug and the environment of the topology. The
/// three sayers of what is being deployed (<see cref="DeploymentsReport.Marks"/>,
/// <see cref="DeploymentActivity.OfNode"/> and <see cref="DeploymentActivity.OfEnvironment"/>) are asked about a
/// deployment in this place, so they take the place once instead of the slug and the environment as two raw
/// strings. A deployable is named separately where a line is about one node, because a mark may belong to any of
/// the environment's deployables, and the environment's lines to none in particular.
/// <para>
/// The two words keep the very values they are handed: a null slug or a null environment stays null, so a sayer
/// that guards them still faults on a missing slug the way it did when the slug was a string of its own, and a
/// caller that asks for the environment of nothing is answered for the nothing it is. Nothing is trimmed and
/// nothing is filled in.
/// </para>
/// </summary>
/// <param name="Slug">The system's slug; null when the caller has none.</param>
/// <param name="Environment">The environment of the topology; null when the caller has none.</param>
public readonly record struct DeploymentSubject(string? Slug, string Environment)
{
    /// <summary>
    /// The Octopus project of a deployable of the system in this place: <c>&lt;slug&gt;-&lt;deployable&gt;</c>; the
    /// system's own is <c>&lt;slug&gt;-system</c>. A null slug or a null deployable names a project nothing in a
    /// file carries.
    /// </summary>
    public string ProjectOf(string? deployable) => $"{Slug}-{deployable}";

    /// <summary>The place as written; a missing word is said as the empty word.</summary>
    public override string ToString() => $"{Slug ?? string.Empty}/{Environment}";
}
