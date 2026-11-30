using System.Globalization;
using Dashboard.Work;

namespace Dashboard.Tests;

/// <summary>
/// Pins the one SVG coordinate rule, <see cref="SvgCoordinates" />: its format writes at most its digits, and the
/// trend line and the weekly work chart both draw by it.
/// </summary>
public class SvgCoordinatesTests
{
    [Theory]
    [InlineData(1.234, "1.23")]
    [InlineData(2.0, "2")]
    [InlineData(18.1666, "18.17")]
    [InlineData(2.5, "2.5")]
    public void TheFormatWritesAtMostTheDigitsAndNoTrailingZeros(double value, string expected)
    {
        var text = value.ToString(SvgCoordinates.Format, CultureInfo.InvariantCulture);

        Assert.Equal(expected, text);
        var point = text.IndexOf('.', StringComparison.Ordinal);
        Assert.True(point < 0 || text.Length - point - 1 <= SvgCoordinates.Digits);
    }

    [Fact]
    public void TheFormatWritesExactlyWhatRoundingToTheDigitsKeeps()
    {
        foreach (var value in new[] { 1.234, 3.855, 9.8449, 0.005, 12d, 47d / 3 })
        {
            var rounded = Math.Round(value, SvgCoordinates.Digits);

            Assert.Equal(rounded, double.Parse(rounded.ToString(SvgCoordinates.Format, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture));
        }
    }

    [Fact]
    public void TheWeekChartReadsTheSharedRule()
    {
        Assert.Equal(SvgCoordinates.Format, WorkWeekCharts.PixelFormat);
        Assert.Equal(SvgCoordinates.Digits, WorkWeekCharts.HeightDecimals);
        Assert.Equal(SvgCoordinates.Format, WorkItemsText.PixelFormat);
    }

    [Theory]
    [InlineData(52, 16, 2.5)]
    [InlineData(100, 7, 1)]
    [InlineData(33, 11, 0.5)]
    public void ATrendLineEndAndItsDotRoundAlikeByTheSharedRule(double width, double height, double inset)
    {
        var trend = Trend.Of([3, 7, 9, 3, 1.234], "x")!;

        var lastPair = trend.Polyline(width, height, inset).Split(' ')[^1].Split(',');
        var (x, y) = trend.Last(width, height, inset);

        Assert.Equal(x.ToString(SvgCoordinates.Format, CultureInfo.InvariantCulture), lastPair[0]);
        Assert.Equal(y.ToString(SvgCoordinates.Format, CultureInfo.InvariantCulture), lastPair[1]);
        Assert.Equal(Math.Round(x, SvgCoordinates.Digits), x);
        Assert.Equal(Math.Round(y, SvgCoordinates.Digits), y);
    }
}
