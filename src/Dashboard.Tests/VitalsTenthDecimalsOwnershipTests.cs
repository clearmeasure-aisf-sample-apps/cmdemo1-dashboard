namespace Dashboard.Tests;

/// <summary>
/// <see cref="Shares.TenthDecimals" /> is the one owner of the tenth-of-a-percent digit count: the CPU tile's
/// rounding below its one-decimal boundary reads it through <see cref="VitalsText" />'s local alias, so the CPU
/// tile and every other percent the dashboard says to a tenth can never drift apart. Pinned here are the alias's
/// source, the absence of the re-typed literal, and the behaviour of <see cref="VitalsText.Cpu" /> at the rounding
/// edges in the invariant culture.
/// </summary>
public class VitalsTenthDecimalsOwnershipTests
{
    /// <summary>
    /// The CPU tile's file reads the digit count through <c>Shares.TenthDecimals</c> and no longer spells the
    /// literal <c>OneDecimalDigits = 1</c>.
    /// </summary>
    [Fact]
    public void ProcessVitalsReadsTheTenthDigitsThroughShares()
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath("Health/ProcessVitals.cs"));

        Assert.Contains("Shares.TenthDecimals", source, StringComparison.Ordinal);
        Assert.DoesNotContain("OneDecimalDigits = 1", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// <see cref="VitalsText.Cpu" /> rounds a percent to the one tenth the dashboard stands on, in the invariant
    /// culture: <c>3.24</c> says <c>3.2 %</c>, <c>3.04</c> rounds to a whole <c>3 %</c>, <c>9.96</c> carries onto
    /// the whole <c>10 %</c>, <c>9.6</c> keeps its tenth, <c>12.4</c> is whole.
    /// </summary>
    [Theory]
    [InlineData(3.24, "3.2 %")]
    [InlineData(3.04, "3 %")]
    [InlineData(9.96, "10 %")]
    [InlineData(9.6, "9.6 %")]
    [InlineData(12.4, "12 %")]
    public void TheCpuTileRoundsToTheOneTenth(double percent, string words) =>
        Assert.Equal(words, VitalsText.Cpu(percent));
}
