using System.Reflection;
using Dashboard.Cluster;
using Dashboard.Health;
using static Dashboard.Tests.NodeObservations;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="EventDetector" /> is the single owner of the arrow that separates what was from what is now in a change
/// event, so a cluster event never drifts from the endpoint events beside it in the dashboard log. The app declares
/// <c>InternalsVisibleTo</c>, so the internal owner is referenced directly; the private const on
/// <see cref="ClusterEventDetector" /> is pinned by reflection, the way <see cref="ClusterTextPartSeparatorOwnerTests" />
/// pins <c>ClusterText.PartSeparator</c> and <see cref="EventTextSeparatorOwnerTests" /> pins <c>EventText.Separator</c>.
/// </summary>
public class EventArrowOwnerTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);

    private static FieldInfo ClusterField =>
        typeof(ClusterEventDetector).GetField("Arrow", BindingFlags.NonPublic | BindingFlags.Static)!;

    // ---------------------------------------------------------------- the alias

    /// <summary>
    /// The cluster event's private name is a compile-time const alias of the owner's value, not a second literal.
    /// </summary>
    [Fact]
    public void ClusterEventDetectorReadsTheEventDetectorOwner()
    {
        Assert.True(ClusterField.IsLiteral, "ClusterEventDetector.Arrow is a compile-time const.");
        Assert.Equal(EventDetector.Arrow, ClusterField.GetValue(null));
    }

    /// <summary>The owner's arrow is pinned to the mark it has always been: <c>" → "</c>.</summary>
    [Fact]
    public void TheEventDetectorArrowIsTheMark()
    {
        Assert.Equal(" → ", EventDetector.Arrow);
    }

    // ---------------------------------------------------------------- behaviour pin

    /// <summary>
    /// A cluster power-state change, the same setup <see cref="ClusterMonitorTests" /> pins:
    /// <c>The power state of the AKS service: Running → Stopped</c>. Splitting the text on the owner's arrow gives
    /// exactly the before and the after, in order.
    /// </summary>
    [Fact]
    public void ThePowerStateChangeSplitsOnTheOwnerArrowIntoTheExpectedParts()
    {
        var available = ClusterFixture.SampleService;
        var stopped = available with { PowerState = "Stopped" };

        var text = Assert.Single(ClusterEventDetector.Service(available, stopped, Now)).Text;
        var parts = text.Split(EventDetector.Arrow);

        Assert.Equal(2, parts.Length);
        Assert.Equal("The power state of the AKS service: Running", parts[0]);
        Assert.Equal("Stopped", parts[1]);
    }

    /// <summary>
    /// An endpoint version change, the same setup <see cref="EventDetectorTests" /> pins:
    /// <c>ui: 2.4.14 → 2.4.15, deployed</c>. Splitting the text on the owner's arrow gives exactly the before and the
    /// after, in order.
    /// </summary>
    [Fact]
    public void TheVersionChangeSplitsOnTheOwnerArrowIntoTheExpectedParts()
    {
        var events = EventCalls.Node(Seen(HealthState.Healthy, "2.4.14", uptime: 9000), Seen(HealthState.Healthy, "2.4.15", uptime: 20), at: Now);
        var version = events.Single(entry => entry.Kind == EventKind.Version);

        var parts = version.Text.Split(EventDetector.Arrow);

        Assert.Equal(2, parts.Length);
        Assert.Equal("ui: 2.4.14", parts[0]);
        Assert.Equal("2.4.15, deployed", parts[1]);
    }

    // ---------------------------------------------------------------- source guard

    /// <summary>
    /// The arrow's literal <c>" → ";</c> is held in one file of <c>src/Dashboard</c> — the owner <c>EventDetector.cs</c> —
    /// and nowhere else: a reader that types the arrow by hand again is a copy the test sees. The needle is the literal
    /// with its closing semicolon, so a <c>→</c> that appears in a comment or a test expectation is not counted.
    /// </summary>
    [Fact]
    public void TheArrowIsSpelledOnceInTheApp()
    {
        var writers = TestPaths.FilesSaying("\" → \";", extensions: "cs");

        Assert.Equal(["EventDetector.cs"], writers);
    }
}
