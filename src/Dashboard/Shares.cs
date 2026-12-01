using System.Globalization;

namespace Dashboard;

/// <summary>
/// The one rule of the dashboard for the percent a part holds of a whole: the part over the whole, on the
/// <see cref="PercentScale" />. The language bar of the "Code" card, the meters and the "requested" line of the
/// cluster view, the estimate of the cost card, the availability line of the "Delivery" card and the rework rate of
/// the Work stats strip (<see cref="Work.WorkMeasureText" />) all cut their percents by it, in one order: the part over the whole first, then the scale. The other order - the scale on the
/// part first - differs from it by the last ulp at the rounding boundary, so a share that stands exactly on a half
/// percent can say a different word cut in the other order; this one is chosen for the order the cluster's own
/// share has always been cut in, and because the whole then brings the part down before the scale lifts it, so a part no double holds never overflows into the
/// scale. The rule says the number. The two cards that round it to the even whole - the language bar and the
/// cluster view - share its word too, <see cref="WholePercent" />; the availability and rework lines, rounded half to
/// the even tenth, share theirs, <see cref="TenthPercent" />; the cost
/// estimate, away from zero, keeps its own rounding, pinned beside its words (<see cref="CostText.EstimateShare" />).
/// </summary>
internal static class Shares
{
    /// <summary>The hundred a share of a whole is a percent of.</summary>
    internal const double PercentScale = 100d;

    /// <summary>The suffix every percent word ends with, a space and the sign: <c>63 %</c>.</summary>
    internal const string PercentSign = " %";

    /// <summary>
    /// The format of a whole number: no decimal, in the invariant culture - <c>63</c>, <c>40</c>, <c>0</c>. The one
    /// owner of the whole-number format: <see cref="WholePercent" /> writes its number with it, and
    /// <see cref="Health.TimeText.Rounded" /> and <see cref="Cluster.ClusterText.MillicoreFormat" />
    /// (through it, the MiB and KiB rows of <see cref="Cluster.ClusterText.Memory" />),
    /// <see cref="Health.VitalsText.Cpu" /> and <see cref="Health.VitalsText.Memory" /> (a whole cpu percent and a
    /// megabyte count), <see cref="Health.CostText.EstimateShare" /> (the estimate's whole percent),
    /// <see cref="Health.ProbeDefaults.NoAnswerWithin" /> (the probe timeout's whole seconds) and
    /// <see cref="Health.ContainerAppText" />'s wake sentence (the scale-to-zero grace's whole seconds) read it too,
    /// so a whole percent, a rounded length, a millicore, MiB or MB count and a whole-second wait can never drift
    /// apart. The format rounds half away from zero (2.5 s reads 3 s), unlike <see cref="Math.Round(double)" />.
    /// </summary>
    internal const string WholeFormat = "0";

    /// <summary>
    /// The number of decimal places <see cref="TenthPercent" /> rounds to: one tenth of a percent.
    /// <see cref="Health.AvailabilityText.Percent" /> and <see cref="Health.VitalsText" /> (the CPU tile's
    /// rounding below its one-decimal boundary) read it too, so every percent the dashboard says to a tenth is
    /// cut to the same count.
    /// </summary>
    internal const int TenthDecimals = 1;

    /// <summary>
    /// The format of the number <see cref="TenthPercent" /> writes after rounding: at most one decimal, none for a
    /// whole number - <c>95.8</c>, and <c>100</c>, not <c>100.0</c>. The one owner of the one-decimal number format:
    /// <see cref="Health.TimeText.Tenth" />, <see cref="Health.BuildText.Number" /> (through it,
    /// <see cref="Health.BuildText.Percent" />), <see cref="Health.Trend" /> (its title's min, max and now readings)
    /// and <see cref="Cluster.ClusterText.Memory" /> (the GiB row) read it too, so a length said to its tenth, a
    /// trend title and a GiB count can never drift apart.
    /// </summary>
    internal const string TenthFormat = "0.#";

    /// <summary>
    /// The format of a number said to its hundredth: at most two decimals, none for a whole number - <c>0.81</c>,
    /// <c>1.5</c>, and <c>2</c>, not <c>2.00</c>. The one owner of the two-decimal number format:
    /// <see cref="Cluster.ClusterText.Cores" /> and <see cref="Work.WorkMeasureText" /> (a rework rate above one)
    /// read it, so a count of cores and a rework rate can never drift apart. <see cref="SvgCoordinates.Format" />
    /// spells the same string but stays its own owner: it must change with <see cref="SvgCoordinates.Digits" />.
    /// </summary>
    internal const string HundredthFormat = "0.##";

    /// <summary>
    /// The format of a count: a whole number with thousands grouped and no decimal, in the invariant culture -
    /// <c>84,210</c>, <c>1,234</c>, <c>0</c>. The one owner of the grouped-count format:
    /// <see cref="Health.BuildText.Count" />, <see cref="Runtime.DatabaseText.Number" /> and
    /// <see cref="Health.Plural.Of(long, string, string?)" /> (through <see cref="Health.Plural.CountFormat" />) read it,
    /// so a build count, a table's row count and a grouped count-and-noun phrase can never drift apart.
    /// </summary>
    internal const string CountFormat = "#,0";

    /// <summary>
    /// The percent a part holds of a whole: <c>part / whole * <see cref="PercentScale" /></c> - the part over the
    /// whole first, then the scale, in the order the rule says it.
    /// </summary>
    internal static double Of(double part, double whole) => part / whole * PercentScale;

    /// <summary>
    /// A percent as a whole percentage: rounded half to the even whole, the way <see cref="Math.Round(double)" />
    /// does, in the invariant culture, and the <see cref="PercentSign" /> - <c>63 %</c>, and <c>-0 %</c> for
    /// negative zero.
    /// </summary>
    internal static string WholePercent(double percent) =>
        Math.Round(percent).ToString(WholeFormat, CultureInfo.InvariantCulture) + PercentSign;

    /// <summary>
    /// A percent to a tenth: the one-decimal sibling of <see cref="WholePercent" />. Rounded half to the even tenth,
    /// the way <see cref="Math.Round(double, int)" /> does, to <see cref="TenthDecimals" /> decimals, written without
    /// a trailing zero in the invariant culture, and the <see cref="PercentSign" /> - <c>95.8 %</c>, <c>100 %</c>.
    /// </summary>
    internal static string TenthPercent(double percent) =>
        Math.Round(percent, TenthDecimals).ToString(TenthFormat, CultureInfo.InvariantCulture) + PercentSign;
}
