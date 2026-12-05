using System.Globalization;

namespace Dashboard.Tests;

/// <summary>
/// Pins where <see cref="Trend.Polyline"/> and <see cref="Trend.Last"/> put a point in the box, in the box
/// <c>TrendLine.razor</c> draws (52 x 16, inset 2.5), so the "now" dot stays on the end of the line.
/// </summary>
public class TrendGeometryTests
{
    private const double Width = 52;
    private const double Height = 16;
    private const double Inset = 2.5;

    private static string Text(double value) => value.ToString(CultureInfo.InvariantCulture);

    [Theory]
    [InlineData(new double[] { 0, 10, 40, 20 })]
    [InlineData(new double[] { 3, 7, 9, 4 })]
    [InlineData(new double[] { 9, 1, 3 })]
    [InlineData(new double[] { 5, 5, 0 })]
    public void TheLastPairOfTheLineIsTheNowDotInTheComponentsBox(double[] readings)
    {
        var trend = Trend.Of(readings.Select(value => (double?)value), "x")!;

        var lastPair = trend.Polyline(Width, Height, Inset).Split(' ')[^1];
        var (x, y) = trend.Last(Width, Height, Inset);

        Assert.Equal($"{Text(x)},{Text(y)}", lastPair);
    }

    [Fact]
    public void AReadingOfZeroSitsInsetAboveTheBottomAndTheLargestInsetBelowTheTop()
    {
        var rising = Trend.Of([0, 40], "x")!;
        var falling = Trend.Of([40, 0], "x")!;

        Assert.Equal("2.5,13.5 49.5,2.5", rising.Polyline(Width, Height, Inset));
        Assert.Equal((49.5, Inset), rising.Last(Width, Height, Inset));
        Assert.Equal("2.5,2.5 49.5,13.5", falling.Polyline(Width, Height, Inset));
        Assert.Equal((49.5, Height - Inset), falling.Last(Width, Height, Inset));
    }

    [Fact]
    public void AFractionalInsetGivesTheseExactPoints()
    {
        var trend = Trend.Of([0, 10, 40, 20], "x")!;

        Assert.Equal("2.5,13.5 18.17,10.75 33.83,2.5 49.5,8", trend.Polyline(Width, Height, Inset));
        Assert.Equal((49.5, 8), trend.Last(Width, Height, Inset));
    }

    [Fact]
    public void PointsWithThreeDecimalsAreRoundedToTwoInBothMembers()
    {
        var trend = Trend.Of([3, 7, 9, 3], "x")!;

        Assert.Equal("2.5,9.84 18.17,4.94 33.83,2.5 49.5,9.84", trend.Polyline(Width, Height, Inset));
        Assert.Equal((49.5, 9.84), trend.Last(Width, Height, Inset));
    }

    [Fact]
    public void AnXStepWithThreeDecimalsStillPrintsTwoAndTheDotStillMatchesTheLineEnd()
    {
        // Four points across width 52 with inset 2.5 give a step of 47/3 = 18.1666…, so the named coordinate
        // constants, not the raw step, decide what is printed.
        var trend = Trend.Of([0, 10, 40, 20], "x")!;

        Assert.Equal("2.5,13.5 18.17,10.75 33.83,2.5 49.5,8", trend.Polyline(Width, Height, Inset));

        var lastPair = trend.Polyline(Width, Height, Inset).Split(' ')[^1];
        var (x, y) = trend.Last(Width, Height, Inset);
        Assert.Equal(x, double.Parse(lastPair.Split(',')[0], CultureInfo.InvariantCulture));
        Assert.Equal(y, double.Parse(lastPair.Split(',')[1], CultureInfo.InvariantCulture));
    }

    [Fact]
    public void LastReturnsTwoDecimalCoordinatesForABoxWhoseHeightGivesAnInexactY()
    {
        // Width 100, height 7, inset 1. Readings [0, 7, 3]: max 7, points [0, 1, 3/7 ≈ 0.429].
        // Last point 0.429 → y = 7 - 1 - 0.429*(7 - 2) = 6 - 2.145 = 3.855 → Math.Round(…, 2) = 3.86.
        // x = 100 - 1 = 99.0 (exact).
        var trend = Trend.Of([0, 7, 3], "x")!;

        var (x, y) = trend.Last(100, 7, 1);

        Assert.Equal(99.0, x);
        Assert.Equal(3.86, y);
    }

    [Theory]
    [InlineData(52, 16, 2.5)]
    [InlineData(100, 7, 1)]
    [InlineData(33, 11, 0.5)]
    [InlineData(48, 14, 2)]
    public void LastWrittenWithCoordinateFormatMatchesTheLastPairOfPolylineForNonMidpointSizes(double width, double height, double inset)
    {
        var trend = Trend.Of([1, 7, 3, 9, 5], "x")!;

        var lastPair = trend.Polyline(width, height, inset).Split(' ')[^1];
        var (x, y) = trend.Last(width, height, inset);

        var xText = x.ToString("0.##", CultureInfo.InvariantCulture);
        var yText = y.ToString("0.##", CultureInfo.InvariantCulture);
        Assert.Equal(xText, lastPair.Split(',')[0]);
        Assert.Equal(yText, lastPair.Split(',')[1]);
    }

    [Fact]
    public void AWholeNumberBoxGivesWholeCoordinatesFromLast()
    {
        var trend = Trend.Of([0, 10, 5], "x")!;
        // width 20, height 10, inset 2: last point = 1.0 (reading 5/5 clamped? no, max=10, so 5/10=0.5)
        // y = 10 - 2 - 0.5*(10-4) = 8 - 3 = 5
        // x = 20 - 2 = 18
        var (x, y) = trend.Last(20, 10, 2);

        Assert.Equal(18.0, x);
        Assert.Equal(5.0, y);
    }

    [Fact]
    public void TheTitleSaysTheCountTheRangeAndTheLastReadingWithTheUnitAndANonWholeMinimum()
    {
        var trend = Trend.Of([1.5, 4, 2], "X", " u")!;

        Assert.Equal("X, last 3 checks: 1.5 to 4 u, now 2 u", trend.Title);
    }
}
