namespace Dashboard.Health;

/// <summary>An environment with the state of its deployables and the versions the deployments pinned for it in Git.</summary>
public sealed class EnvironmentStatus : IPinMemory
{
    public EnvironmentStatus(EnvironmentInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        Info = info;
        Deployables = [.. info.Deployables.Select(deployable => new DeployableStatus(deployable))];
        _pin.Show(info.VersionsUrl is null ? PinnedVersions.NotTracked : PinnedVersions.Pending);
    }

    /// <summary>
    /// The reading of the environment's <c>versions.json</c> pin: what the page shows of it, and the last reading
    /// that succeeded, owned by one <see cref="Reading{T}" /> so that the rule a new reading is kept by is written
    /// once.
    /// </summary>
    private readonly Reading<PinnedVersions> _pin = new();

    public EnvironmentInfo Info { get; }

    public string Name => Info.Name;

    public string? Tier => Info.Tier;

    public IReadOnlyList<DeployableStatus> Deployables { get; }

    /// <summary>
    /// The reading of the environment's <c>versions.json</c> of this round: what the page shows of it. A reading
    /// that failed replaces what the page shows but not what the next reading is compared with. Never null: the
    /// environment shows <see cref="PinnedVersions.Pending" /> or <see cref="PinnedVersions.NotTracked" /> from the
    /// start, whatever the round reads afterwards.
    /// </summary>
    public PinnedVersions Pinned => _pin.Current!;

    /// <inheritdoc cref="IPinMemory.LastGood" />
    public PinnedVersions? LastGood => _pin.LastGood;

    /// <summary>True when a deployable of this environment has a node that runs another version than the pinned one.</summary>
    public bool VersionsDiffer => Deployables.Any(deployable => AssessVersions(deployable) is { Differs: true });

    /// <summary>
    /// The last reading of the environment's <c>versions.json</c> that succeeded: what a new reading is compared
    /// with to find a new pin. Null until a reading that succeeded comes.
    /// </summary>
    public PinnedVersions? LastReadPinned => _pin.LastGood;

    /// <inheritdoc cref="IPinMemory.Show(PinnedVersions)" />
    public void Show(PinnedVersions pinned)
    {
        ArgumentNullException.ThrowIfNull(pinned);
        _pin.Show(pinned);
    }

    /// <inheritdoc cref="IPinMemory.Remember(PinnedVersions?)" />
    public void Remember(PinnedVersions? pinned) => _pin.Remember(pinned);

    public void Record(PinnedVersions pinned) => Show(pinned);

    public void RecordGoodPinned(PinnedVersions pinned) => Remember(pinned);

    /// <summary>
    /// The pinned version of a deployable next to the versions its nodes run: from the deployable's own pin where the
    /// topology names one (<c>pinUrl</c>), from the environment's <c>versions.json</c> otherwise; null when the
    /// topology names neither.
    /// </summary>
    public VersionAssessment? AssessVersions(DeployableStatus deployable)
    {
        ArgumentNullException.ThrowIfNull(deployable);
        var nodes = deployable.Nodes.Select(node => node.ToNodeVersion());
        if (deployable.Pinned is { } own)
        {
            return VersionAssessment.Assess(own, deployable.Info.Name, nodes, deployable.Info.PinFile);
        }

        return Info.VersionsUrl is null ? null : VersionAssessment.Assess(Pinned, deployable.Info.Name, nodes);
    }

    /// <summary>
    /// The page with the history of a deployable's pin: the deployable's own (<c>pinHistoryUrl</c>), or else the
    /// history of the environment's <c>versions.json</c>; null without both.
    /// </summary>
    public Uri? PinHistoryOf(DeployableStatus deployable)
    {
        ArgumentNullException.ThrowIfNull(deployable);
        return deployable.Info.PinHistoryUrl ?? Info.VersionsHistoryUrl;
    }
}
