using System.Text.RegularExpressions;

namespace Dashboard.Tests;

/// <summary>
/// The cluster meter's whole number writes through the one whole-number format:
/// <see cref="ClusterText.MeterValue" /> reads <see cref="Shares.WholeFormat" />, so the bar's position and the
/// screen-reader words beside it can never drift from the format the rest of the cluster view uses. Pinned here are
/// the source scan - the method's body names the format and no bare format-less write of the rounded number is
/// left - and the edge cases of the format change: negative zero and <see cref="double.NaN" />.
/// </summary>
public partial class ClusterTextMeterValueReadsWholeFormatTests
{
    private const string Reader = "fi-FI";

    [GeneratedRegex("""public\s+static\s+string\s+MeterValue\s*\([^)]*\)\s*=>[\s\S]*?;""")]
    private static partial Regex MeterValueBody();

    /// <summary>The <see cref="ClusterText.MeterValue" /> body writes the number with <c>WholeFormat</c>.</summary>
    [Fact]
    public void TheMeterValueBodyWritesThroughWholeFormat()
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath("Cluster/ClusterText.cs"));
        var body = MeterValueBody().Match(source).Value;

        Assert.True(body.Contains("WholeFormat"), $"MeterValue's body does not write through WholeFormat:\n{body}");
        Assert.False(body.Contains(".ToString(CultureInfo.InvariantCulture)"),
            $"MeterValue still writes the rounded meter number without a format:\n{body}");
    }

    /// <summary>
    /// Negative zero is recorded as it stands - <c>-0</c> - the same word <see cref="Shares.WholePercent" /> says
    /// for it, minus the percent sign.
    /// </summary>
    [Fact]
    public void NegativeZeroSaysTheSameAsWholePercentWithoutThePercentSign()
    {
        var percent = Shares.WholePercent(-0.0);
        var expected = percent.AsSpan(0, percent.Length - Shares.PercentSign.Length).ToString();
        Assert.Equal(expected, CultureScope.Says(Reader, () => ClusterText.MeterValue(-0.0)));
    }

    /// <summary>A share the double holds no number for says <c>NaN</c>, as the invariant culture spells it.</summary>
    [Fact]
    public void AShareTheDoubleCannotHoldSaysNaN() =>
        Assert.Equal("NaN", CultureScope.Says(Reader, () => ClusterText.MeterValue(double.NaN)));

    /// <summary>A German viewer reads the same whole number, with no decimal separator.</summary>
    [Fact]
    public void AGermanViewerReadsTheSameWholeNumber() =>
        ViewerCulture.German(() => Assert.Equal("63", ClusterText.MeterValue(63.4)));
}
