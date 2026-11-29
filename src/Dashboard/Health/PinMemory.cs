namespace Dashboard.Health;

/// <summary>
/// The memory of one pin, held by the two places a pin is read into - an <see cref="EnvironmentStatus" />
/// (<c>versions.json</c>) and a <see cref="DeployableStatus" /> that names a pin of its own (<c>pinUrl</c>) - so that
/// the round that reads the pin treats both holders alike: what the page shows, what a new reading is compared with,
/// and the two moves that change them. The rule a reading is kept by is owned by <see cref="Reading{T}"/>, which both
/// holders own one of.
/// </summary>
public interface IPinMemory
{
    /// <summary>
    /// What the page shows of the pin: this round's reading, good or not. Null while the reading it holds is none -
    /// for a deployable whose topology names no <c>pinUrl</c>, for ever; an <see cref="EnvironmentStatus" /> shows a
    /// reading from the start (<see cref="PinnedVersions.Pending" /> or <see cref="PinnedVersions.NotTracked" />).
    /// </summary>
    PinnedVersions? Pinned { get; }

    /// <summary>
    /// The last reading that succeeded: what a new reading is compared with to find a change. Null until a reading
    /// that succeeded comes.
    /// </summary>
    PinnedVersions? LastGood { get; }

    /// <summary>
    /// Replaces what the page shows, and remembers nothing: the memory of the last reading that succeeded stands
    /// where it was. The move of a reading that failed, and of a reading that is not yet compared.
    /// </summary>
    void Show(PinnedVersions pinned);

    /// <summary>
    /// Replaces the memory of the last reading that succeeded, and shows nothing: the page keeps what it showed.
    /// Null clears the memory: a pin that is not there leaves no memory of one.
    /// </summary>
    void Remember(PinnedVersions? pinned);
}
