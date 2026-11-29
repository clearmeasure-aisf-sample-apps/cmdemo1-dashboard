using System.Reflection;
using Dashboard.Cluster;
using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="ClusterText" /> reads its part separator from the owner <c>HourlyCheckText.PartSeparator</c>
/// instead of keeping its own quoted literal, so a cluster line never drifts from the runtime box lines beside
/// it on the dashboard. The app declares <c>InternalsVisibleTo</c>, so the internal owner is referenced directly;
/// the private const on <see cref="ClusterText" /> is pinned by reflection, the way
/// <see cref="BoxLineSeparatorTests" /> pins <c>HourlyCheckText.PartSeparator</c> and
/// <see cref="AvailabilityTextPartSeparatorOwnerTests" /> / <see cref="WorkBotTextPartSeparatorOwnerTests" /> pin
/// their own aliases.
/// </summary>
public class ClusterTextPartSeparatorOwnerTests
{
    private static FieldInfo ClusterField =>
        typeof(ClusterText).GetField("PartSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    // ---------------------------------------------------------------- the alias

    /// <summary>
    /// The cluster line's private name is a compile-time const alias of the owner's value, not a second literal.
    /// </summary>
    [Fact]
    public void ClusterTextReadsTheBoxLineOwner()
    {
        Assert.True(ClusterField.IsLiteral, "ClusterText.PartSeparator is a compile-time const.");
        Assert.Equal(HourlyCheckText.PartSeparator, ClusterField.GetValue(null));
    }

    // ---------------------------------------------------------------- behaviour pin

    /// <summary>
    /// A namespace with one ready pod that reports a cpu: <c>1 of 1 ready · 0 restarts · CPU 53 m</c>, the same line
    /// <see cref="ClusterTextEdgeCaseTests" /> pins. Splitting the line on the owner's separator gives exactly the
    /// three parts, in order.
    /// </summary>
    [Fact]
    public void TheSummarySplitsOnTheOwnerSeparatorIntoTheExpectedParts()
    {
        var cpuOnly = ClusterFixture.Row("ui", PodState.Ready, cpu: ResourceUses.Pod(usage: 53), memory: ResourceUse.None);
        var group = new NamespaceGroup("apps", null, true, [cpuOnly], []);

        var parts = ClusterText.Summary(group).Split(HourlyCheckText.PartSeparator);

        Assert.Equal(3, parts.Length);
        Assert.Equal("1 of 1 ready", parts[0]);
        Assert.Equal("0 restarts", parts[1]);
        Assert.Equal("CPU 53 m", parts[2]);
    }

    /// <summary>
    /// Two volume claims, joined in the order given by the owner's separator: <c>data-db-0 8 GiB, Bound · logs 1 GiB</c>.
    /// </summary>
    [Fact]
    public void TheVolumesSplitsOnTheOwnerSeparatorIntoTheExpectedParts()
    {
        var data = new ClusterVolume("data-db-0", ClusterFixture.EightGiB, "Bound");
        var logs = new ClusterVolume("logs", 1073741824d, null);

        var parts = ClusterText.Volumes([data, logs]).Split(HourlyCheckText.PartSeparator);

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
