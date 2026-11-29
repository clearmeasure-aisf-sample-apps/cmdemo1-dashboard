using System.Reflection;
using Dashboard.Cluster;
using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="ClusterText" /> reads its part separator from the owner <c>HourlyCheckText.PartSeparator</c> instead of
/// keeping its own quoted literal, so a cluster line never drifts from the runtime box lines beside it on the
/// dashboard. The private const on <c>ClusterText</c> is pinned by reflection, the way <see cref="BoxLineSeparatorTests"
/// /> pins <c>HourlyCheckText.PartSeparator</c> and <see cref="CostPartSeparatorOwnerTests" /> pins the work-side
/// consts; the behaviour is pinned through the public output of <see cref="ClusterText.Summary" /> and
/// <see cref="ClusterText.Volumes" />.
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

    // ---------------------------------------------------------------- behaviour pin

    /// <summary>
    /// A namespace group that says three things - the ready count, a finished job and a restart - joins them with the
    /// owner's separator: <c>1 of 2 ready · 1 finished · 3 restarts</c>. Splitting the line on the owner's separator
    /// gives exactly three parts.
    /// </summary>
    [Fact]
    public void TheSummarySplitsOnTheOwnerSeparatorIntoTheExpectedParts()
    {
        var readyPod = Pod(ready: true, restarts: 0, finished: false);
        var finishedPod = Pod(ready: false, restarts: 0, finished: true);
        var restartPod = Pod(ready: true, restarts: 3, finished: false);

        var group = new NamespaceGroup("cmdemo3-tdd", null, true, [readyPod, finishedPod, restartPod], []);

        var line = ClusterText.Summary(group);
        var parts = line.Split(HourlyCheckText.PartSeparator);

        Assert.Equal(3, parts.Length);
        Assert.Equal("2 of 2 ready", parts[0]);
        Assert.Equal("1 finished", parts[1]);
        Assert.Equal("3 restarts", parts[2]);
    }

    /// <summary>
    /// Two claims are joined in the order they are given with the owner's separator: the parts are the words
    /// <see cref="ClusterText.Volume" /> says each claim in, split on the owner's separator.
    /// </summary>
    [Fact]
    public void TheVolumesLineSplitsOnTheOwnerSeparatorIntoTheExpectedParts()
    {
        var data = new ClusterVolume("data-db-0", 8589934592d, "Bound");
        var logs = new ClusterVolume("logs", 1073741824d, null);

        var line = ClusterText.Volumes([data, logs]);
        var parts = line.Split(HourlyCheckText.PartSeparator);

        Assert.Equal(2, parts.Length);
        Assert.Equal("data-db-0 8 GiB, Bound", parts[0]);
        Assert.Equal("logs 1 GiB", parts[1]);
        Assert.Contains(HourlyCheckText.PartSeparator, line, StringComparison.Ordinal);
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

    // ---------------------------------------------------------------- helpers

    private static PodRow Pod(bool ready, int restarts, bool finished) => new(
        new ClusterPod(
            Name: finished ? "job" : "ui",
            Workload: null,
            Kind: null,
            Node: null,
            Phase: finished ? ClusterPod.Succeeded : ClusterPod.Running,
            Ready: ready,
            Containers: null,
            ContainersReady: null,
            Restarts: restarts,
            Reason: null,
            StartedAt: null,
            Cpu: new ResourceUse(null, null, null),
            Memory: new ResourceUse(null, null, null)),
        finished ? PodState.Finished : PodState.Ready);
}
