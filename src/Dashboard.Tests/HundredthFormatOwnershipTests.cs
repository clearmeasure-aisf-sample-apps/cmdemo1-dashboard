using System.Globalization;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="Shares.HundredthFormat" /> is the one owner of the two-decimal number format <c>"0.##"</c>: at most two
/// decimals, none for a whole number. <see cref="ClusterText.Cores" /> and <see cref="WorkMeasureText" /> (a rework
/// rate above one) read it through local aliases, so a count of cores and a rework rate can never drift apart.
/// Pinned here are the aliases, the absence of the re-typed literal, and the behaviour of the two readers.
/// </summary>
public class HundredthFormatOwnershipTests
{
    /// <summary>Each holdout now reads the format through <c>Shares.HundredthFormat</c> and no longer spells the literal.</summary>
    [Theory]
    [InlineData("Cluster/ClusterText.cs")]
    [InlineData("Work/WorkMeasureText.cs")]
    public void TheHoldoutsReadTheFormatThroughShares(string file)
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(file));

        Assert.Contains("Shares.HundredthFormat", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"0.##\"", source, StringComparison.Ordinal);
    }

    /// <summary><see cref="ClusterText.Cores" /> says at most two decimals, none for a whole number.</summary>
    [Theory]
    [InlineData(810d, "0.81")]
    [InlineData(1500d, "1.5")]
    [InlineData(2000d, "2")]
    [InlineData(1234d, "1.23")]
    public void CoresSaysAtMostTwoDecimalsInInvariantCulture(double millicores, string words) =>
        Assert.Equal(words, ClusterText.Cores(millicores));

    /// <summary>A comma-decimal viewer still reads the cores with a point.</summary>
    [Theory]
    [InlineData(810d, "0.81")]
    [InlineData(1500d, "1.5")]
    [InlineData(2000d, "2")]
    [InlineData(1234d, "1.23")]
    public void AGermanViewerReadsTheCoresWithAPoint(double millicores, string words) =>
        ViewerCulture.German(() => Assert.Equal(words, ClusterText.Cores(millicores)));

    /// <summary>A rework rate above one is kept as the file gave it, to two decimals, none for a whole number.</summary>
    [Theory]
    [InlineData(1.256, "1.26")]
    [InlineData(2d, "2")]
    [InlineData(1.5, "1.5")]
    public void AReworkRateAboveOneSaysAtMostTwoDecimals(double rate, string words)
    {
        Assert.Equal(words, WorkMeasureText.Rework(new WorkRework(null, null, rate)));
        ViewerCulture.German(() => Assert.Equal(words, WorkMeasureText.Rework(new WorkRework(null, null, rate))));
    }

    /// <summary><see cref="Shares.HundredthFormat" /> is the value every reader writes, and it is <c>0.##</c>.</summary>
    [Fact]
    public void TheFormatIsTwoDecimalsAndWholeNumbersDropTheDot()
    {
        Assert.Equal("0.##", Shares.HundredthFormat);
        Assert.Equal("2", 2d.ToString(Shares.HundredthFormat, CultureInfo.InvariantCulture));
        Assert.Equal("0.81", 0.81d.ToString(Shares.HundredthFormat, CultureInfo.InvariantCulture));
    }
}
