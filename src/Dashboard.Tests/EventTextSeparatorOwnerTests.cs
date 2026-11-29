using System.Reflection;
using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="EventText" /> reads its place separator from the owner <c>HourlyCheckText.PartSeparator</c>
/// instead of keeping its own quoted literal, so the events strip's place text never drifts from the box lines.
/// The app declares <c>InternalsVisibleTo</c>, so the internal const is referenced directly; the private
/// const on <see cref="EventText" /> is pinned by reflection, the way <see cref="BoxLineSeparatorTests" /> pins
/// <c>HourlyCheckText.PartSeparator</c> and <see cref="AvailabilityTextPartSeparatorOwnerTests" /> pins the
/// availability line's alias.
/// </summary>
public class EventTextSeparatorOwnerTests
{
    private static FieldInfo EventField =>
        typeof(EventText).GetField("Separator", BindingFlags.NonPublic | BindingFlags.Static)!;

    // ---------------------------------------------------------------- the alias

    /// <summary>
    /// The events strip's private name is a const alias of the owner's value, not a second literal.
    /// </summary>
    [Fact]
    public void EventTextReadsTheBoxLineOwner()
    {
        Assert.True(EventField.IsLiteral, "EventText.Separator is a compile-time const.");
        Assert.Equal(HourlyCheckText.PartSeparator, EventField.GetValue(null));
    }

    // ---------------------------------------------------------------- behavior pin

    /// <summary>
    /// An event with an environment and a node: <c>production · eu-west1</c>. Splitting the place on the owner's
    /// separator gives exactly the two parts, in order.
    /// </summary>
    [Fact]
    public void ThePlaceSplitsOnTheOwnerSeparatorIntoTheTwoParts()
    {
        var place = EventText.Where(new DashboardEvent(
            DateTimeOffset.UnixEpoch,
            EventKind.Health,
            EventLevel.Info,
            "production",
            "eu-west1",
            "text"));

        var parts = place.Split(HourlyCheckText.PartSeparator);

        Assert.Equal(2, parts.Length);
        Assert.Equal("production", parts[0]);
        Assert.Equal("eu-west1", parts[1]);
    }

    // ---------------------------------------------------------------- source guard

    /// <summary>
    /// <c>EventText.cs</c> names the owner and holds no quoted <c>" · "</c> literal.
    /// </summary>
    [Fact]
    public void EventTextNamesTheOwnerAndHoldsNoQuotedDotLiteral()
    {
        const string literal = "\" · \"";
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Health", "EventText.cs"));

        Assert.Contains("HourlyCheckText.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain(literal, source, StringComparison.Ordinal);
    }
}
