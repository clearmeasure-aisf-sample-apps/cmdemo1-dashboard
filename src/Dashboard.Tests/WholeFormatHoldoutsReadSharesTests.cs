using System.Text.RegularExpressions;

namespace Dashboard.Tests;

/// <summary>
/// The last holdouts of the whole-number format <c>"0"</c>, <see cref="Health.VitalsText" /> (a whole cpu percent and
/// a megabyte count) and <see cref="Health.CostText.EstimateShare" /> (the estimate's whole percent), read it
/// through <see cref="Shares.WholeFormat" />. Pinned here are the aliases, the absence of the re-typed literal, and
/// the words the readers say in the invariant culture and for a comma-decimal viewer.
/// </summary>
public partial class WholeFormatHoldoutsReadSharesTests
{
    [GeneratedRegex("""const\s+string\s+\w+\s*=\s*""0""\s*;""")]
    private static partial Regex WholeFormatConst();

    /// <summary>Each holdout reads the format through <c>Shares.WholeFormat</c> and no longer spells the literal.</summary>
    [Theory]
    [InlineData("Health/ProcessVitals.cs")]
    [InlineData("Health/CostReport.cs")]
    public void TheHoldoutsReadTheFormatThroughShares(string file)
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(file));

        Assert.Contains("Shares.WholeFormat", source, StringComparison.Ordinal);
        Assert.False(WholeFormatConst().IsMatch(source),
            $"{file} still declares a whole-number format const with the literal \"0\".");
    }

    /// <summary><see cref="Health.VitalsText.Cpu" /> says a cpu percent at or above ten as a whole number.</summary>
    [Fact]
    public void VitalsCpuSaysAWholePercent() =>
        Assert.Equal("42 %", VitalsText.Cpu(42.4));

    /// <summary><see cref="Health.VitalsText.Memory" /> says a megabyte count below a gigabyte as a whole number.</summary>
    [Fact]
    public void VitalsMemorySaysWholeMegabytes() =>
        Assert.Equal("412 MB", VitalsText.Memory(412.3));

    /// <summary><see cref="Health.CostText.EstimateShare" /> says the estimate's share as a whole percent.</summary>
    [Fact]
    public void CostEstimateShareSaysAWholePercent() =>
        Assert.Equal(" (20 % of what all pods request)", CostText.EstimateShare(0.2));

    /// <summary>A comma-decimal viewer reads the same whole numbers, with no grouping or decimal separator.</summary>
    [Fact]
    public void AGermanViewerReadsTheSameWholeNumbers() =>
        ViewerCulture.German(() =>
        {
            Assert.Equal("42 %", VitalsText.Cpu(42.4));
            Assert.Equal("412 MB", VitalsText.Memory(412.3));
            Assert.Equal(" (20 % of what all pods request)", CostText.EstimateShare(0.2));
        });
}
