namespace Dashboard.Tests;

/// <summary>
/// <see cref="Shares.TenthPercent" /> is the one word of the dashboard for a percent rounded to the even tenth: the
/// availability line of the "Delivery" card and the rework rate of the Work stats strip both say it. Pinned here
/// are the rounding, the format, the culture, the sign, and the two sites that route through it.
/// </summary>
public class SharesTenthPercentTests
{
    /// <summary>A percent keeps at most one decimal and drops the one that has nothing to say.</summary>
    [Theory]
    [InlineData(95.84, "95.8 %")]
    [InlineData(100d, "100 %")]
    [InlineData(0d, "0 %")]
    [InlineData(12.5, "12.5 %")]
    public void APercentSaysAtMostOneDecimal(double percent, string words) =>
        Assert.Equal(words, Shares.TenthPercent(percent));

    /// <summary>A half tenth rounds to the even tenth, the way <see cref="Math.Round(double, int)" /> does.</summary>
    [Theory]
    [InlineData(0.25, "0.2 %")]
    [InlineData(0.75, "0.8 %")]
    [InlineData(-1.25, "-1.2 %")]
    public void AHalfTenthRoundsToTheEvenTenth(double percent, string words) =>
        Assert.Equal(words, Shares.TenthPercent(percent));

    /// <summary>A percent already at a tenth says the same word rounded again: the availability clamps stay put.</summary>
    [Theory]
    [InlineData(99.9, "99.9 %")]
    [InlineData(0.1, "0.1 %")]
    public void RoundingATenthAgainKeepsItsWord(double percent, string words)
    {
        Assert.Equal(words, Shares.TenthPercent(percent));
        Assert.Equal(words, Shares.TenthPercent(Math.Round(percent, Shares.TenthDecimals)));
        Assert.Equal(percent, Math.Round(percent, Shares.TenthDecimals));
    }

    /// <summary>A comma-decimal viewer still reads the tenth with a point.</summary>
    [Theory]
    [InlineData(95.84, "95.8 %")]
    [InlineData(-1.25, "-1.2 %")]
    public void AGermanViewerReadsTheInvariantWords(double percent, string words) =>
        ViewerCulture.German(() => Assert.Equal(words, Shares.TenthPercent(percent)));

    /// <summary>The availability line says the tenth word of its share wherever the clamps do not step in.</summary>
    [Theory]
    [InlineData(24, 23)]
    [InlineData(24, 24)]
    [InlineData(3, 1)]
    [InlineData(8, 1)]
    [InlineData(166, 164)]
    [InlineData(5, 0)]
    public void TheAvailabilityLineSaysTheTenthPercent(int reports, int healthy) =>
        Assert.Equal(
            Shares.TenthPercent(Shares.Of(healthy, reports)),
            AvailabilityText.Percent(new HealthWindow(reports, healthy)));

    /// <summary>The rework rate says the tenth word of its share of one.</summary>
    [Theory]
    [InlineData(0d)]
    [InlineData(0.125)]
    [InlineData(0.1234)]
    [InlineData(0.0025)]
    [InlineData(1d)]
    public void TheReworkRateSaysTheTenthPercent(double rate) =>
        Assert.Equal(
            Shares.TenthPercent(Shares.Of(rate, 1d)),
            WorkItemsText.Rework(new WorkRework(null, null, rate)));

    /// <summary>Neither caller writes the format or a private suffix by hand again.</summary>
    [Theory]
    [InlineData("Health/DeliveryText.cs")]
    [InlineData("Work/WorkMeasureText.cs")]
    public void TheCallersDoNotRetypeTheRule(string file)
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(file));

        Assert.Contains("Shares.TenthPercent(", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"0.#\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("PercentSuffix", source, StringComparison.Ordinal);
    }
}
