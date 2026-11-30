namespace Dashboard;

/// <summary>
/// The one rule of the dashboard for writing an SVG coordinate: round it to <see cref="Digits" /> decimals and write
/// it with <see cref="Format" />, which keeps at most that many and drops trailing zeros (<c>18.17</c>, <c>2.5</c>,
/// <c>12</c>). The two must change together, or a shape drawn from a rounded number and the number written beside it
/// disagree. The health trend line and its "now" dot (<see cref="Trend" />) and the bars of the weekly work chart
/// (<see cref="Work.WorkWeekCharts" />) all draw by it.
/// </summary>
internal static class SvgCoordinates
{
    /// <summary>How many decimals an SVG coordinate keeps.</summary>
    internal const int Digits = 2;

    /// <summary>The format an SVG coordinate is written with: at most <see cref="Digits" /> decimals, no trailing zeros.</summary>
    internal const string Format = "0.##";
}
