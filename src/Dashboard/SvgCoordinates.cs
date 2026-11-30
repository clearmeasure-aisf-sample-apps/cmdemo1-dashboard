namespace Dashboard;

/// <summary>
/// The dashboard's one SVG coordinate rule: the decimal count and the format string that must change together, or
/// a drawn shape and its number drift apart. The trend sparkline and the weekly bar chart both read it.
/// </summary>
internal static class SvgCoordinates
{
    /// <summary>How many decimals an SVG coordinate keeps.</summary>
    internal const int Digits = 2;

    /// <summary>
    /// The format the coordinates are written with: at most <see cref="Digits"/> decimals, a whole number without a
    /// point. It must change with <see cref="Digits"/>, or the drawn shape and its number no longer agree. It spells
    /// the same string as <see cref="Shares.HundredthFormat"/> but is a different rule, so it keeps its own literal.
    /// </summary>
    internal const string Format = "0.##";
}
