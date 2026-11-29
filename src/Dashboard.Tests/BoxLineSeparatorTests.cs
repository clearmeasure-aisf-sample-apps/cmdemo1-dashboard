using System.Reflection;
using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// The one owner of the runtime box's line separator: <c>HourlyCheckText.PartSeparator</c> (the middle dot
/// <c> · </c> that joins the parts of a runtime box's lines). <see cref="ContainerAppAnswer.SaidShort" /> and
/// <see cref="ResourceHealthText" />'s count line each keep a private name for it but read the value from the
/// owner, the way <c>WorkCostText</c> reads <see cref="Work.WorkMeasureText.PartSeparator" /> (#2429). The app
/// declares no <c>InternalsVisibleTo</c>, so the internal const is pinned by reflection (the repo's pattern for
/// internal members); the rest is pinned through the public output of the three box-line writers.
/// </summary>
public class BoxLineSeparatorTests
{
    private static readonly Assembly App = typeof(HourlyCheckText).Assembly;

    private static FieldInfo Owner =>
        typeof(HourlyCheckText).GetField("PartSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static string Separator => (string)Owner.GetValue(null)!;

    // ---------------------------------------------------------------- the owner's value

    /// <summary>The owner holds the middle dot as a compile-time const: <c> · </c> — the exact three characters,
    /// space-dot-space, that every runtime box line uses between its parts.</summary>
    [Fact]
    public void TheOwnerHoldsTheMiddleDotConst()
    {
        Assert.True(Owner.IsLiteral, "HourlyCheckText.PartSeparator is a compile-time const.");
        Assert.Equal(" · ", Owner.GetValue(null));
    }

    // ---------------------------------------------------------------- ContainerAppAnswer.SaidShort

    /// <summary>
    /// A status+latency answer: <c>HTTP 200 · 85 ms</c>. The separator between the two parts is the owner's value,
    /// so the parts cannot drift from the rest of the runtime box.
    /// </summary>
    [Fact]
    public void SaidShortWithStatusAndLatencyContainsTheOwnerSeparator()
    {
        var answer = new ContainerAppAnswer("/h", true, 200, false, 85,
            new DateTimeOffset(2026, 10, 4, 22, 0, 0, TimeSpan.Zero));

        var said = answer.SaidShort(waking: false);
        var parts = said.Split(Separator);

        Assert.Equal(2, parts.Length);
        Assert.Equal("HTTP 200", parts[0]);
        Assert.Equal("85 ms", parts[1]);
        Assert.Contains(Separator, said, StringComparison.Ordinal);
    }

    /// <summary>
    /// An opaque+latency answer: <c>answered · 85 ms</c>. The separator between the two parts is the owner's value.
    /// </summary>
    [Fact]
    public void SaidShortWithOpaqueAndLatencyContainsTheOwnerSeparator()
    {
        var answer = new ContainerAppAnswer("/h", true, null, true, 85,
            new DateTimeOffset(2026, 10, 4, 22, 0, 0, TimeSpan.Zero));

        var said = answer.SaidShort(waking: false);
        var parts = said.Split(Separator);

        Assert.Equal(2, parts.Length);
        Assert.Equal("answered", parts[0]);
        Assert.Equal("85 ms", parts[1]);
        Assert.Contains(Separator, said, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- HourlyCheckText.Counts

    /// <summary>
    /// Reports covering both windows: <c>24 h: 23 of 24 · 7 d: 160 of 168</c>. The separator between the two
    /// counted windows is the owner's value.
    /// </summary>
    [Fact]
    public void CountsWithBothWindowsJoinsWithTheOwnerSeparator()
    {
        var reports = new ContainerAppReports(
            "ui",
            new HourlyCheck(HourlyCheck.Healthy, new DateTimeOffset(2026, 10, 7, 0, 50, 0, TimeSpan.Zero)),
            new HealthWindow(24, 23),
            new HealthWindow(168, 160));

        var counts = HourlyCheckText.Counts(reports)!;
        var parts = counts.Split(Separator);

        Assert.Equal(2, parts.Length);
        Assert.Equal("24 h: 23 of 24", parts[0]);
        Assert.Equal("7 d: 160 of 168", parts[1]);
        Assert.Contains(Separator, counts, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- ResourceHealthText.Of

    /// <summary>
    /// A box of several resources with mixed readings: the count line joins its parts with the owner's separator.
    /// Three resources in three different states: <c>1 failed · 1 degraded · 1 available</c>.
    /// </summary>
    [Fact]
    public void ResourceHealthOfWithMixedReadingsJoinsCountsWithTheOwnerSeparator()
    {
        var report = ResourceHealthReport.Parse("""
            { "resources": { "group": [
              { "id": "/s/apps/web", "health": { "status": "available", "source": "resourceHealth", "checkedAt": "2026-10-04T21:00:00Z" } },
              { "id": "/s/identities/id", "health": { "status": "failed", "source": "provisioningState", "checkedAt": "2026-10-04T21:37:00Z" } },
              { "id": "/s/vaults/kv", "health": { "status": "degraded", "source": "resourceHealth", "checkedAt": "2026-10-04T21:20:00Z" } } ] } }
            """)!;
        var now = new DateTimeOffset(2026, 10, 4, 22, 17, 0, TimeSpan.Zero);

        var words = ResourceHealthText.Of(["/s/apps/web", "/s/identities/id", "/s/vaults/kv"], report, now, TimeZoneInfo.Utc)!;
        // Strip the trailing ", N ago" age to isolate the count parts.
        var line = words.Line;
        var countPart = line.Contains(", ", StringComparison.Ordinal) ? line[..line.IndexOf(", ", StringComparison.Ordinal)] : line;
        var parts = countPart.Split(Separator);

        Assert.Equal(3, parts.Length);
        Assert.Contains(parts, part => part.Contains("failed", StringComparison.Ordinal));
        Assert.Contains(parts, part => part.Contains("degraded", StringComparison.Ordinal));
        Assert.Contains(parts, part => part.Contains("available", StringComparison.Ordinal));
        Assert.Contains(Separator, countPart, StringComparison.Ordinal);
    }
}
