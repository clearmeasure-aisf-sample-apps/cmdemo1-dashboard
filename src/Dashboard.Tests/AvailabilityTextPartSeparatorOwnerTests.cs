using System.Reflection;
using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="AvailabilityText" /> reads its part separator from the owner <c>HourlyCheckText.PartSeparator</c>
/// instead of keeping its own quoted literal, so the availability line never drifts from the box lines.
/// The app declares <c>InternalsVisibleTo</c>, so the internal const is referenced directly; the private
/// const on <c>AvailabilityText</c> is pinned by reflection, the way <see cref="BoxLineSeparatorTests" /> pins
/// <c>HourlyCheckText.PartSeparator</c> and <see cref="CostPartSeparatorOwnerTests" /> pins the work-side consts.
/// </summary>
public class AvailabilityTextPartSeparatorOwnerTests
{
    private static readonly Assembly App = typeof(AvailabilityText).Assembly;

    private static FieldInfo AvailabilityField =>
        typeof(AvailabilityText).GetField("PartSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    // ---------------------------------------------------------------- the alias

    /// <summary>
    /// The availability line's private name is a const alias of the owner's value, not a second literal.
    /// </summary>
    [Fact]
    public void AvailabilityTextReadsTheBoxLineOwner()
    {
        Assert.True(AvailabilityField.IsLiteral, "AvailabilityText.PartSeparator is a compile-time const.");
        Assert.Equal(HourlyCheckText.PartSeparator, AvailabilityField.GetValue(null));
    }

    // ---------------------------------------------------------------- behavior pin

    /// <summary>
    /// Both windows and a last failure: <c>Healthy in 23 of 24 hourly checks (95.8 %) in 24 hours · 164 of 166 in 7 days ·
    /// last failure 9 h ago</c>. Splitting the line on the owner's separator gives exactly three parts.
    /// </summary>
    [Fact]
    public void TheLineSplitsOnTheOwnerSeparatorIntoTheExpectedParts()
    {
        var now = new DateTimeOffset(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);
        var reports = new HealthReports(
            new HealthWindow(24, 23),
            new HealthWindow(166, 164),
            now.AddHours(-9));

        var line = AvailabilityText.Line(reports, now);
        var parts = line.Split(HourlyCheckText.PartSeparator);

        Assert.Equal(3, parts.Length);
        Assert.Equal("Healthy in 23 of 24 hourly checks (95.8 %) in 24 hours", parts[0]);
        Assert.Equal("164 of 166 in 7 days", parts[1]);
        Assert.Equal("last failure 9 h ago", parts[2]);
    }

    // ---------------------------------------------------------------- source guard

    /// <summary>
    /// <c>DeliveryText.cs</c> names the owner and holds no quoted <c>" · "</c> literal.
    /// </summary>
    [Fact]
    public void DeliveryTextNamesTheOwnerAndHoldsNoQuotedDotLiteral()
    {
        const string literal = "\" · \"";
        var source = File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Health", "DeliveryText.cs")));

        Assert.Contains("HourlyCheckText.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain(literal, source, StringComparison.Ordinal);
    }
}
