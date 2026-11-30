using System.Text.RegularExpressions;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="Shares.WholeFormat" /> is the one owner of the whole-number format <c>"0"</c>: no decimal.
/// <see cref="Health.TimeText.Rounded" /> and <see cref="Cluster.ClusterText.MillicoreFormat" />
/// (through it, the MiB and KiB rows of <see cref="Cluster.ClusterText.Memory" />) read it through local
/// aliases, so a whole percent, a rounded length and a millicore or MiB count can never drift apart. Pinned here
/// are the aliases, the absence of the re-typed literal, and the behaviour of the readers in the invariant
/// culture.
/// </summary>
public partial class WholeFormatOwnershipTests
{
    [GeneratedRegex("""const\s+string\s+\w+\s*=\s*""0""\s*;""")]
    private static partial Regex WholeFormatConst();

    /// <summary>Each holdout now reads the format through <c>Shares.WholeFormat</c> and no longer spells the literal.</summary>
    [Theory]
    [InlineData("Health/TimeText.cs")]
    [InlineData("Cluster/ClusterText.cs")]
    public void TheHoldoutsReadTheFormatThroughShares(string file)
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(file));

        Assert.Contains("Shares.WholeFormat", source, StringComparison.Ordinal);
        Assert.False(WholeFormatConst().IsMatch(source),
            $"{file} still declares a whole-number format const with the literal \"0\".");
    }

    /// <summary><see cref="Health.TimeText.Rounded" /> says the whole number in the invariant culture.</summary>
    [Theory]
    [InlineData(39.6, "40 min")]
    [InlineData(59.994, "60 min")]
    [InlineData(-2.5 * 60, "-150 min")]
    [InlineData(0d, "0 min")]
    public void TimeTextRoundedSaysTheWholeNumberInInvariantCulture(double amount, string words) =>
        Assert.Equal(words, TimeText.Rounded(amount, TimeText.MinutesUnit));

    /// <summary><see cref="Shares.WholePercent" /> says the whole percent with the sign, in the invariant culture.</summary>
    [Theory]
    [InlineData(63.4, "63 %")]
    [InlineData(100d, "100 %")]
    [InlineData(0d, "0 %")]
    public void SharesWholePercentSaysTheWholeNumberWithTheSign(double percent, string words) =>
        Assert.Equal(words, Shares.WholePercent(percent));

    /// <summary><see cref="Cluster.ClusterText.Cpu" /> says a sub-core millicore count as a whole number.</summary>
    [Theory]
    [InlineData(14d, "14 m")]
    [InlineData(500d, "500 m")]
    [InlineData(0d, "0 m")]
    public void ClusterTextCpuSaysMillicoresAsWholeNumbers(double millicores, string words) =>
        Assert.Equal(words, ClusterText.Cpu(millicores));

    /// <summary><see cref="Cluster.ClusterText.Memory" /> says a MiB or KiB count as a whole number.</summary>
    [Theory]
    [InlineData(258d * 1024d * 1024d, "258 MiB")]
    [InlineData(512d * 1024d, "512 KiB")]
    [InlineData(1024d, "1 KiB")]
    public void ClusterTextMemorySaysMiBAndKiBAsWholeNumbers(double bytes, string words) =>
        Assert.Equal(words, ClusterText.Memory(bytes));

    /// <summary>A comma-decimal viewer still reads the whole number in digits, with no grouping or decimal separator.</summary>
    [Theory]
    [InlineData(63.4, "63 %")]
    [InlineData(39.6, "40 min")]
    public void AGermanViewerReadsWholeNumbersInDigits(double value, string words) =>
        ViewerCulture.German(() =>
            Assert.Equal(words, words.EndsWith('%') ? Shares.WholePercent(value) : TimeText.Rounded(value, TimeText.MinutesUnit)));

    /// <summary><see cref="Shares.WholeFormat" /> is the value every reader writes, and it is <c>0</c>.</summary>
    [Fact]
    public void TheFormatIsWholeAndWritesNoDecimal()
    {
        Assert.Equal("0", Shares.WholeFormat);
        Assert.Equal("63", 63d.ToString(Shares.WholeFormat, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal("0", 0d.ToString(Shares.WholeFormat, System.Globalization.CultureInfo.InvariantCulture));
    }
}
