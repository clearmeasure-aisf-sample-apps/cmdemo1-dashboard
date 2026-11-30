namespace Dashboard.Tests;

/// <summary>
/// <see cref="WorkMeasureText" /> reads its part separator from the owner <c>HourlyCheckText.PartSeparator</c>
/// instead of keeping its own quoted literal, so the work strip, bot lines and cost line never drift from the
/// runtime boxes, events and cluster lines. The app declares <c>InternalsVisibleTo</c>, so the internal consts
/// are referenced directly.
/// </summary>
public class WorkMeasureTextSeparatorOwnerTests
{
    // ---------------------------------------------------------------- the alias

    /// <summary>
    /// <c>WorkMeasureText.PartSeparator</c> is a const alias of the owner's value, not a second literal.
    /// </summary>
    [Fact]
    public void WorkMeasureTextReadsTheBoxLineOwner()
    {
        Assert.Equal(HourlyCheckText.PartSeparator, WorkMeasureText.PartSeparator);
    }

    // ---------------------------------------------------------------- behavior pin

    /// <summary>
    /// A duration with a median, a p85 and a count: <c>median 18.5 h · p85 3 d · 11 items</c>. Splitting the
    /// rendered line on the owner's separator gives exactly the three parts, in order.
    /// </summary>
    [Fact]
    public void TheDurationLineSplitsOnTheOwnerSeparatorIntoTheExpectedParts()
    {
        var duration = new WorkDuration(18.5, 72.0, 11);

        var line = WorkMeasureText.Duration(duration);

        var parts = line.Split(HourlyCheckText.PartSeparator);

        Assert.Equal(3, parts.Length);
        Assert.Equal("median " + DeliveryText.LeadTime(18.5), parts[0]);
        Assert.Equal("p85 " + DeliveryText.LeadTime(72.0), parts[1]);
        Assert.Equal("11 items", parts[2]);
    }

    // ---------------------------------------------------------------- source guard

    /// <summary>
    /// <c>WorkMeasureText.cs</c> names the owner and holds no quoted <c>" · "</c> literal.
    /// </summary>
    [Fact]
    public void WorkMeasureTextNamesTheOwnerAndHoldsNoQuotedDotLiteral()
    {
        const string literal = "\" · \"";
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Work", "WorkMeasureText.cs"));

        Assert.Contains("HourlyCheckText.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain(literal, source, StringComparison.Ordinal);
    }
}
