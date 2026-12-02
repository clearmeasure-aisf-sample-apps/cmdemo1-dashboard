using System.Text.RegularExpressions;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="ClusterText.MeterValue" /> writes its rounded whole number with <see cref="Shares.WholeFormat" />
/// (through the local <c>ClusterText.WholeFormat</c> alias), not with a bare format-less
/// <c>ToString(CultureInfo.InvariantCulture)</c>. Pinned here are the source scan that the body names the
/// format, the edge cases of the format change (negative zero and NaN), and the German-viewer check that the
/// number stays a plain digit string.
/// </summary>
public partial class ClusterTextMeterValueReadsWholeFormatTests
{
    [GeneratedRegex(@"MeterValue\s*\([^)]*\)\s*=>")]
    private static partial Regex MeterValueSignature();

    /// <summary>The <c>MeterValue</c> body names <c>WholeFormat</c>, so the bar's number rides the shared format.</summary>
    [Fact]
    public void TheMeterValueBodyNamesWholeFormat()
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath("Cluster/ClusterText.cs"));

        // The MeterValue expression body is a single line: signature, then the body up to the semicolon.
        var match = MeterValueSignature().Match(source);
        Assert.True(match.Success, "Could not find the MeterValue expression body in ClusterText.cs.");
        var bodyStart = match.Index + match.Length;
        var bodyEnd = source.IndexOf(';', bodyStart);
        var body = source[bodyStart..bodyEnd];

        Assert.Contains("WholeFormat", body, StringComparison.Ordinal);
    }

    /// <summary>The meter's number for negative zero matches <c>Shares.WholePercent</c> minus the percent sign.</summary>
    [Fact]
    public void NegativeZeroMatchesWholePercentWithoutTheSign()
    {
        var meter = ClusterText.MeterValue(-0.0);
        var percent = Shares.WholePercent(-0.0);

        Assert.Equal(percent[..^Shares.PercentSign.Length], meter);
    }

    /// <summary>The meter's number for NaN is <c>"NaN"</c>, the same the invariant culture writes.</summary>
    [Fact]
    public void NaNIsSaidAsNaN()
    {
        Assert.Equal("NaN", ClusterText.MeterValue(double.NaN));
    }

    /// <summary>A German viewer reads the meter's number as a plain digit string, no comma.</summary>
    [Fact]
    public void AGermanViewerReadsTheMeterNumberInDigits()
    {
        ViewerCulture.German(() =>
            Assert.Equal("63", ClusterText.MeterValue(63.4)));
    }
}
