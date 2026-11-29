namespace Dashboard;

/// <summary>
/// The one owner of the factor between one binary memory unit and the next: the bytes in a KiB, the KiB in a MiB,
/// the MiB in a GiB. The cluster view (<see cref="Cluster.ClusterText" />) and the health tiles
/// (<see cref="Health.VitalsText" />) both read it through their own private const so the factor cannot drift.
/// </summary>
internal static class BinaryUnits
{
    /// <summary>The factor between one binary memory unit and the next: the bytes in a KiB, the KiB in a MiB, the MiB in a GiB.</summary>
    internal const double Step = 1024;
}
