using System.Globalization;
using Dashboard.Health;

namespace Dashboard.Work;

/// <summary>The duration and rework measures of the stats strip, in words. <see cref="WorkItemsText"/> says them.</summary>
internal static class WorkMeasureText
{
    /// <summary>A rate at or below this is a fraction (see <see cref="WorkRework.Rate"/>) and is shown as a percent.</summary>
    private const double LargestFraction = 1.0;

    /// <summary>The middle dot that joins a measure's parts: <c>median 18.5 h · p85 3 d · 11 items</c>. Reads the
    /// owner <see cref="HourlyCheckText.PartSeparator" />, so <see cref="WorkCostText" />, <see cref="WorkBotText" />
    /// and <see cref="Health.CostText" /> and the box, event and cluster lines all say the same dot.</summary>
    internal const string PartSeparator = HourlyCheckText.PartSeparator;

    /// <summary>
    /// A rate above one is shown as the file gave it, to two decimals. Reads the one
    /// <see cref="Shares.HundredthFormat" /> the whole dashboard stands on, so a rework rate and a count of cores
    /// can never drift apart.
    /// </summary>
    private const string KeptFormat = Shares.HundredthFormat;

    /// <summary>The lead word of a duration's median: <c>median 18.5 h</c>.</summary>
    private const string MedianLead = "median ";

    /// <summary>The lead word of a duration's 85th percentile: <c>p85 3 d</c>.</summary>
    private const string P85Lead = "p85 ";

    /// <summary>The counted noun of a duration: <c>11 items</c>.</summary>
    private const string ItemNoun = "item";

    /// <summary>The counted noun of a rework's functional-test failures: <c>2 functional-test failures</c>.</summary>
    private const string FailureNoun = "functional-test failure";

    /// <summary>The counted noun of a rework's reverts: <c>1 revert</c>.</summary>
    private const string RevertNoun = "revert";

    internal static string Duration(WorkDuration? duration)
    {
        if (duration is null)
        {
            return WorkItemsText.NotMetered;
        }

        var parts = new List<string>();
        if (duration.Median is { } median)
        {
            parts.Add($"{MedianLead}{DeliveryText.LeadTime(median)}");
        }

        if (duration.P85 is { } p85)
        {
            parts.Add($"{P85Lead}{DeliveryText.LeadTime(p85)}");
        }

        if (duration.N is { } counted)
        {
            parts.Add(Plural.Of(counted, ItemNoun));
        }

        return Joined(parts);
    }

    internal static string Rework(WorkRework? rework)
    {
        if (rework is null)
        {
            return WorkItemsText.NotMetered;
        }

        var parts = new List<string>();
        if (rework.FtFailures is { } failures)
        {
            parts.Add(Plural.Of(failures, FailureNoun));
        }

        if (rework.Reverts is { } reverts)
        {
            parts.Add(Plural.Of(reverts, RevertNoun));
        }

        if (rework.Rate is { } rate)
        {
            parts.Add(Rate(rate));
        }

        return Joined(parts);
    }

    /// <summary>The parts a measure has, joined by <see cref="PartSeparator"/>; <see cref="WorkItemsText.NotMetered"/> when it has none.</summary>
    private static string Joined(List<string> parts) => parts.Count == 0 ? WorkItemsText.NotMetered : string.Join(PartSeparator, parts);

    /// <summary>
    /// A fraction rate as a percent to a tenth, said by <see cref="Shares.TenthPercent" /> and ending with the
    /// <see cref="Shares.PercentSign" />: <c>12.5 %</c>; a rate above one as the file gave it.
    /// </summary>
    private static string Rate(double rate) =>
        rate <= LargestFraction
            ? Shares.TenthPercent(Shares.Of(rate, LargestFraction))
            : rate.ToString(KeptFormat, CultureInfo.InvariantCulture);
}
