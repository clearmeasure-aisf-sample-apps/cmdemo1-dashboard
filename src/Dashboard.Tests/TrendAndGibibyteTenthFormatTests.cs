namespace Dashboard.Tests;

/// <summary>
/// <see cref="Shares.TenthFormat" /> is read by <see cref="Health.Trend" /> (its title's min, max and now
/// readings) and <see cref="Cluster.ClusterText.Memory" /> (the GiB row), the last two holdouts of the
/// one-decimal number format. Pinned here are the source guards (the literal <c>"0.#"</c> is gone from both
/// files) and the behaviour of both readers in the invariant and the German culture.
/// </summary>
public class TrendAndGibibyteTenthFormatTests
{
    // ----- source guards

    /// <summary>Each file reads the format through <c>Shares.TenthFormat</c> and no longer spells the literal.</summary>
    [Theory]
    [InlineData("Health/Trend.cs")]
    [InlineData("Cluster/ClusterText.cs")]
    public void TheHoldoutsReadTheFormatThroughShares(string file)
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(file));

        Assert.Contains("Shares.TenthFormat", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"0.#\"", source, StringComparison.Ordinal);
    }

    // ----- Trend.Of behaviour

    /// <summary>
    /// <see cref="Trend.Of" /> says the min, max and now readings in the title with at most one decimal, none
    /// for a whole number: <c>1 to 3 %, now 2.3 %</c> (the one-decimal reading of 2.25).
    /// </summary>
    [Fact]
    public void TrendOfSaysTheReadingsToAtMostOneDecimal()
    {
        var trend = Trend.Of([1d, 3d, 2.25d], "cpu", " %");

        Assert.NotNull(trend);
        Assert.Contains("1 to 3 %", trend.Title, StringComparison.Ordinal);
        // 2.25 formatted with "0.#" in invariant culture: pin to the actual output.
        Assert.Contains("now 2.3 %", trend.Title, StringComparison.Ordinal);
    }

    /// <summary>A whole reading is said without a decimal: <c>now 3 %</c>, not <c>now 3.0 %</c>.</summary>
    [Fact]
    public void TrendOfSaysWholeReadingsWithoutADecimal()
    {
        var trend = Trend.Of([1d, 3d, 2d], "cpu", " %");

        Assert.NotNull(trend);
        Assert.Contains("now 2 %", trend.Title, StringComparison.Ordinal);
        Assert.DoesNotContain("2.0", trend.Title, StringComparison.Ordinal);
    }

    // ----- ClusterText.Memory behaviour

    /// <summary>
    /// <see cref="ClusterText.Memory" /> says a GiB value with at most one decimal: 9.2 GiB in bytes reads
    /// <c>9.2 GiB</c>.
    /// </summary>
    [Fact]
    public void ClusterTextMemorySaysGiBToAtMostOneDecimal()
    {
        Assert.Equal("9.2 GiB", ClusterText.Memory(9.2 * 1024d * 1024d * 1024d));
    }

    /// <summary>An exact whole GiB is said without a decimal: 2 GiB in bytes reads <c>2 GiB</c>, not <c>2.0 GiB</c>.</summary>
    [Fact]
    public void ClusterTextMemorySaysWholeGiBWithoutADecimal()
    {
        Assert.Equal("2 GiB", ClusterText.Memory(2d * 1024d * 1024d * 1024d));
    }

    // ----- German culture

    /// <summary>A comma-decimal viewer still reads the trend title's one-decimal reading with a point.</summary>
    [Fact]
    public void AGermanViewerReadsTrendTitleWithAPoint()
    {
        ViewerCulture.German(() =>
        {
            var trend = Trend.Of([1d, 3d, 2.25d], "cpu", " %");
            Assert.NotNull(trend);
            Assert.Contains("now 2.3 %", trend.Title, StringComparison.Ordinal);
        });
    }

    /// <summary>A comma-decimal viewer still reads a GiB value with a point: <c>9.2 GiB</c>.</summary>
    [Fact]
    public void AGermanViewerReadsGiBWithAPoint()
    {
        ViewerCulture.German(() =>
        {
            Assert.Equal("9.2 GiB", ClusterText.Memory(9.2 * 1024d * 1024d * 1024d));
        });
    }
}
