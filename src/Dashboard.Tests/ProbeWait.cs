using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// The shared probe wait, as the tests read it: the one value <see cref="NodeProber" />,
/// <see cref="PinnedVersionsReader" /> and <see cref="ClusterReader" /> all hold by default -
/// <c>ProbeDefaults.DefaultTimeout</c>. <c>Dashboard.csproj</c> declares <c>InternalsVisibleTo</c> for
/// <c>Dashboard.Tests</c>, so the tests read the internal member directly.
/// </summary>
internal static class ProbeWait
{
    /// <summary>
    /// The shared wait the probes hold by default, read off <c>ProbeDefaults.DefaultTimeout</c>.
    /// </summary>
    public static TimeSpan SharedWait()
    {
        return ProbeDefaults.DefaultTimeout;
    }
}
