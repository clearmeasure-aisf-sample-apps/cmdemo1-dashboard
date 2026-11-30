using System.Reflection;
using Dashboard.Cluster;
using Dashboard.Health;
using static Dashboard.Tests.NodeObservations;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="EventDetector" /> is the single owner of the arrow between what was and what is now in a change
/// event, and <see cref="ClusterEventDetector" /> reads it as a compile-time const alias instead of keeping its own
/// quoted literal, so a cluster line never drifts from the endpoint lines beside it in the same event log.
/// The app declares <c>InternalsVisibleTo</c>, so the owner is referenced directly; the private const on
/// <see cref="ClusterEventDetector" /> is pinned by reflection, the way <see cref="ClusterTextPartSeparatorOwnerTests" />
/// pins <c>ClusterText.PartSeparator</c> and <see cref="EventTextSeparatorOwnerTests" /> pins <c>EventText.Separator</c>.
/// </summary>
public class EventArrowOwnerTests
{
    private static FieldInfo ClusterField =>
        typeof(ClusterEventDetector).GetField("Arrow", BindingFlags.NonPublic | BindingFlags.Static)!;

    // ---------------------------------------------------------------- the alias

    /// <summary>
    /// The cluster's private arrow is a compile-time const alias of the owner's value, not a second literal.
    /// </summary>
    [Fact]
    public void ClusterEventDetectorReadsTheOwnerArrow()
    {
        Assert.True(ClusterField.IsLiteral, "ClusterEventDetector.Arrow is a compile-time const.");
        Assert.Equal(EventDetector.Arrow, ClusterField.GetValue(null));
    }

    /// <summary>
    /// The owner's arrow is pinned to the wording every change event already says with: <c>" → "</c>.
    /// </summary>
    [Fact]
    public void TheOwnerArrowIsPinnedToTheArrowWords()
    {
        Assert.Equal(" → ", EventDetector.Arrow);
    }

    // ---------------------------------------------------------------- behaviour pin

    /// <summary>
    /// A cluster power-state change, the <c>Running → Stopped</c> reading <see cref="ClusterMonitorTests" /> pins:
    /// <c>The power state of the AKS service: Running → Stopped</c>. Splitting the text on the owner's arrow
    /// gives exactly the two parts, in order.
    /// </summary>
    [Fact]
    public void ThePowerStateChangeSplitsOnTheOwnerArrowIntoTheExpectedParts()
    {
        var before = ClusterFixture.SampleService;
        var after = before with { PowerState = AksService.Stopped };

        var change = Assert.Single(ClusterEventDetector.Service(before, after, ClusterFixture.Now));

        var parts = change.Text.Split(EventDetector.Arrow);

        Assert.Equal(2, parts.Length);
        Assert.Equal("The power state of the AKS service: Running", parts[0]);
        Assert.Equal("Stopped", parts[1]);
    }

    /// <summary>
    /// An endpoint version change, the <c>ui: 2.4.14 → 2.4.15, deployed</c> reading <see cref="EventDetectorTests" />
    /// pins. Splitting the text on the owner's arrow gives exactly the two parts, in order.
    /// </summary>
    [Fact]
    public void TheVersionChangeSplitsOnTheOwnerArrowIntoTheExpectedParts()
    {
        var events = EventCalls.Node(Seen(HealthState.Healthy, "2.4.14", uptime: 9000), Seen(HealthState.Healthy, "2.4.15", uptime: 20), at: DateTimeOffset.UnixEpoch);
        var version = Assert.Single(events, entry => entry.Kind == EventKind.Version);

        var parts = version.Text.Split(EventDetector.Arrow);

        Assert.Equal(2, parts.Length);
        Assert.Equal("ui: 2.4.14", parts[0]);
        Assert.Equal("2.4.15, deployed", parts[1]);
    }

    // ---------------------------------------------------------------- source guard

    /// <summary>
    /// <c>ClusterEvents.cs</c> names the owner and holds no quoted <c>" → "</c> literal, and the const declaration
    /// <c>Arrow = " → "</c> lives on exactly one file of <c>src/Dashboard</c>: <c>EventDetector.cs</c>.
    /// </summary>
    [Fact]
    public void ClusterEventsNamesTheOwnerAndTheArrowIsAConstInOneFileOnly()
    {
        const string arrowConst = "Arrow = \" → \"";
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Cluster", "ClusterEvents.cs"));

        Assert.Contains("EventDetector.Arrow", source, StringComparison.Ordinal);
        Assert.DoesNotContain(arrowConst, source, StringComparison.Ordinal);
        Assert.Equal(["EventDetector.cs"], TestPaths.FilesSaying(arrowConst, src: null, "cs"));
    }
}
