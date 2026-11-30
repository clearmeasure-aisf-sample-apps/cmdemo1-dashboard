using System.Reflection;
using Dashboard.Cluster;
using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="ClusterEventDetector" /> reads the change-event arrow from the owner <c>EventDetector.Arrow</c>
/// instead of keeping its own quoted literal, so the arrow of a cluster event never drifts from the arrow of the
/// endpoint events beside it in the same dashboard event log. The app declares <c>InternalsVisibleTo</c>, so the
/// internal owner is referenced directly; the private const on <see cref="ClusterEventDetector" /> is pinned by
/// reflection, the way <see cref="ClusterTextPartSeparatorOwnerTests" /> pins <c>ClusterText.PartSeparator</c>.
/// </summary>
public class EventArrowOwnerTests
{
    private static FieldInfo ClusterField =>
        typeof(ClusterEventDetector).GetField("Arrow", BindingFlags.NonPublic | BindingFlags.Static)!;

    // ---------------------------------------------------------------- the alias

    /// <summary>
    /// The cluster change-event's private name is a compile-time const alias of the owner's value, not a second
    /// literal.
    /// </summary>
    [Fact]
    public void ClusterEventDetectorReadsTheEventDetectorOwner()
    {
        Assert.True(ClusterField.IsLiteral, "ClusterEventDetector.Arrow is a compile-time const.");
        Assert.Equal(EventDetector.Arrow, ClusterField.GetValue(null));
    }

    // ---------------------------------------------------------------- the owner

    /// <summary>The owner's arrow is pinned to the arrow between what was and what is now: <c>" → "</c>.</summary>
    [Fact]
    public void TheOwnerArrowIsPinnedToTheArrowBetweenWhatWasAndWhatIsNow()
    {
        Assert.Equal(" → ", EventDetector.Arrow);
    }

    // ---------------------------------------------------------------- behaviour pin

    /// <summary>
    /// A change of the AKS service's power state: the same <c>Running → Stopped</c> change
    /// <see cref="ClusterMonitorTests" />'s <c>AChangeOfAzuresFactsIsObserved</c> pins. Splitting the event text on
    /// the owner's arrow gives exactly the two parts, in order.
    /// </summary>
    [Fact]
    public void ThePowerStateChangeSplitsOnTheOwnerArrowIntoTheExpectedParts()
    {
        var at = new DateTimeOffset(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);
        var before = ClusterFixture.SampleService with { PowerState = AksService.Running };
        var after = ClusterFixture.SampleService with { PowerState = AksService.Stopped };

        var events = ClusterEventDetector.Service(before, after, at);

        var powerState = events.Single(entry => entry.Text.StartsWith("The power state of", StringComparison.Ordinal));
        var parts = powerState.Text.Split(EventDetector.Arrow);
        Assert.Equal(2, parts.Length);
        Assert.Equal("The power state of the AKS service: Running", parts[0]);
        Assert.Equal("Stopped", parts[1]);
    }

    /// <summary>
    /// A change of an endpoint's version: the same <c>2.4.14 → 2.4.15</c> deployment
    /// <see cref="EventDetectorTests" />'s <c>AnotherVersionIsADeployment</c> pins. Splitting the event text on the
    /// owner's arrow gives exactly the two parts, in order.
    /// </summary>
    [Fact]
    public void TheVersionChangeSplitsOnTheOwnerArrowIntoTheExpectedParts()
    {
        var at = new DateTimeOffset(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);
        var events = EventCalls.Node(
            NodeObservations.Seen(HealthState.Healthy, "2.4.14", uptime: 9000),
            NodeObservations.Seen(HealthState.Healthy, "2.4.15", uptime: 20),
            at: at);

        var version = events.Single(entry => entry.Kind == EventKind.Version);
        var parts = version.Text.Split(EventDetector.Arrow);
        Assert.Equal(2, parts.Length);
        Assert.Equal("ui: 2.4.14", parts[0]);
        Assert.Equal("2.4.15, deployed", parts[1]);
    }
}
