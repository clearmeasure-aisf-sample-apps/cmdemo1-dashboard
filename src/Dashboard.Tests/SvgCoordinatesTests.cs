using System.Globalization;

namespace Dashboard.Tests;

/// <summary>
/// Pins the one owner of the SVG coordinate rule: <see cref="SvgCoordinates" /> holds the digit count and the
/// format, and Trend and WorkWeekCharts both read it.
/// </summary>
public class SvgCoordinatesTests
{
    /// <summary>
    /// The format writes at most <see cref="SvgCoordinates.Digits" /> decimals: a fraction is cut to two, a whole
    /// number is written without a point, and the count it holds never exceeds the digits.
    /// </summary>
    [Theory]
    [InlineData(1.234, "1.23")]
    [InlineData(2.0, "2")]
    [InlineData(0.005, "0.01")]
    [InlineData(123.456, "123.46")]
    public void TheFormatWritesAtMostTheDigitsDecimals(double value, string expected)
    {
        var text = value.ToString(SvgCoordinates.Format, CultureInfo.InvariantCulture);
        Assert.Equal(expected, text);

        // The decimal count never exceeds the digits.
        if (text.Contains('.'))
        {
            Assert.True(text.Length - text.IndexOf('.') - 1 <= SvgCoordinates.Digits);
        }
    }

    /// <summary>
    /// WorkWeekCharts reads the owner's values: its format is the owner's format, and its decimal count is the
    /// owner's digits.
    /// </summary>
    [Fact]
    public void WorkWeekChartsReadsSvgCoordinates()
    {
        Assert.Equal(SvgCoordinates.Format, WorkItemsText.PixelFormat);
        Assert.Equal(SvgCoordinates.Digits, WorkWeekCharts.HeightDecimals);
    }

    /// <summary>
    /// A Trend polyline coordinate and its dot round alike, through the public entry points: the last pair of
    /// the polyline and the last point of <see cref="Trend.Last"/> agree.
    /// </summary>
    [Fact]
    public void TrendPolylineAndDotRoundAlike()
    {
        double[] readings = [0, 10, 40, 20];
        var trend = Trend.Of(readings.Select(value => (double?)value), "x")!;

        var lastPair = trend.Polyline(52, 16, 2.5).Split(' ')[^1];
        var (x, y) = trend.Last(52, 16, 2.5);

        var xText = x.ToString(SvgCoordinates.Format, CultureInfo.InvariantCulture);
        var yText = y.ToString(SvgCoordinates.Format, CultureInfo.InvariantCulture);

        Assert.Equal(xText, lastPair.Split(',')[0]);
        Assert.Equal(yText, lastPair.Split(',')[1]);
    }
}
