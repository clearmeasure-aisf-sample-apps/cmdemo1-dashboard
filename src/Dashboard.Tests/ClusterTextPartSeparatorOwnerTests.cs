using System.Reflection;
using Dashboard.Cluster;
using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="ClusterText" /> reads its part separator from the owner <c>HourlyCheckText.PartSeparator</c>
/// instead of keeping its own quoted literal, so the cluster lines never drift from the box lines.
/// The app declares <c>InternalsVisibleTo</c>, so the internal const is referenced directly; the private
/// const on <c>ClusterText</c> is pinned by reflection, the way <see cref="AvailabilityTextPartSeparatorOwnerTests" />
/// pins <c>AvailabilityText.PartSeparator</c>.
/// </summary>
public class ClusterTextPartSeparatorOwnerTests
{
    private static FieldInfo ClusterField =>
        typeof(ClusterText).GetField("PartSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    // ---------------------------------------------------------------- the alias

    /// <summary>
    /// The cluster line's private name is a const alias of the owner's value, not a second literal.
    /// </summary>
    [Fact]
    public void ClusterTextReadsTheBoxLineOwner()
    {
        Assert.True(ClusterField.IsLiteral, "ClusterText.PartSeparator is a compile-time const.");
        Assert.Equal(HourlyCheckText.PartSeparator, ClusterField.GetValue(null));
    }

    // ---------------------------------------------------------------- behavior pin

    /// <summary>
    /// A cluster summary with ready, finished, restart and CPU and memory parts:
    /// <c>3 of 3 ready · 1 finished · 1 restart · CPU 53 m · memory 1.5 GiB</c>. Splitting the line on the
    /// owner's separator gives exactly five parts.
    /// </summary>
    [Fact]
    public void TheSummarySplitsOnTheOwnerSeparatorIntoTheExpectedParts()
    {
        // Only the "ui" pod carries a CPU and memory usage (53 m, 1.5 GiB); the finished pod carries the restart,
        // the other ready pods say nothing, so the tally is exactly "3 of 3 ready · 1 finished · 1 restart · CPU 53 m · memory 1.5 GiB".
        var ui = ClusterFixture.Pod("ui", restarts: 0) with
            {
                Cpu = ResourceUses.Pod(usage: 53, requests: 100, limit: 500),
                Memory = ResourceUses.Pod(usage: 1610612736, requests: 268435456, limit: 536870912),
            };
        var none = ClusterFixture.Pod("web") with { Cpu = ResourceUse.None, Memory = ResourceUse.None };
        var noneApi = ClusterFixture.Pod("api") with { Cpu = ResourceUse.None, Memory = ResourceUse.None };
        var finished = ClusterFixture.Pod("backup", ClusterPod.Succeeded, false, reason: "Completed", restarts: 1) with
            { Cpu = ResourceUse.None, Memory = ResourceUse.None };

        var group = new NamespaceGroup("apps", null, true,
        [
            new PodRow(ui, PodState.Ready),
            new PodRow(none, PodState.Ready),
            new PodRow(noneApi, PodState.Ready),
            new PodRow(finished, PodState.Finished),
        ],
        []);

        var line = ClusterText.Summary(group);
        var parts = line.Split(HourlyCheckText.PartSeparator);

        Assert.Equal(5, parts.Length);
        Assert.Equal("3 of 3 ready", parts[0]);
        Assert.Equal("1 finished", parts[1]);
        Assert.Equal("1 restart", parts[2]);
        Assert.Equal("CPU 53 m", parts[3]);
        Assert.Equal("memory 1.5 GiB", parts[4]);
    }

    /// <summary>
    /// Two volume claims, one with a phase and one without: <c>data-db-0 8 GiB, Bound · logs 1 GiB</c>. Splitting the
    /// line on the owner's separator gives exactly two parts.
    /// </summary>
    [Fact]
    public void TheVolumesSplitOnTheOwnerSeparatorIntoTheExpectedParts()
    {
        var volumes = new[]
        {
            ClusterFixture.Volume("data-db-0", 8589934592d, "Bound"),
            ClusterFixture.Volume("logs", 1073741824d, null),
        };

        var line = ClusterText.Volumes(volumes);
        var parts = line.Split(HourlyCheckText.PartSeparator);

        Assert.Equal(2, parts.Length);
        Assert.Equal("data-db-0 8 GiB, Bound", parts[0]);
        Assert.Equal("logs 1 GiB", parts[1]);
    }

    // ---------------------------------------------------------------- source guard

    /// <summary>
    /// <c>ClusterText.cs</c> names the owner and holds no quoted <c>" · "</c> literal.
    /// </summary>
    [Fact]
    public void ClusterTextNamesTheOwnerAndHoldsNoQuotedDotLiteral()
    {
        const string literal = "\" · \"";
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Cluster", "ClusterText.cs"));

        Assert.Contains("HourlyCheckText.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain(literal, source, StringComparison.Ordinal);
    }
}
