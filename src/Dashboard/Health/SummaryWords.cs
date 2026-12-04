using System.Globalization;

namespace Dashboard.Health;

/// <summary>
/// What a <see cref="SummaryLevel" /> says: the sentence shown to the reader, the badge's health state and the
/// summary's CSS class. Every per-level saying lives here and nowhere else, so the four levels carry one meaning
/// each rather than three copies that drift apart. The level is always read from a validated
/// <see cref="HealthSummary" />, whose <see cref="HealthSummary.Level" /> can only fall on the four named members;
/// a new member of <see cref="SummaryLevel" /> is a build error (CS8509, and warnings are errors) until its saying
/// is added.
/// </summary>
public static class SummaryWords
{
    /// <summary>
    /// The noun the header's sentences count: <c>node</c> for one, <c>nodes</c> for every other total. Named once here so the
    /// sentences that weave it between their own other words move together if the word moves.
    /// </summary>
    private const string NodeNoun = "node";

    /// <summary>The tail words of the counted not-healthy sentence: <c>not healthy</c>.</summary>
    private const string NotHealthyTail = "not healthy";

    /// <summary>The space between two words the sentences join: a count and its noun, or the noun and a tail.</summary>
    private const string WordGap = " ";

    /// <summary>The join between the part and the total of a counted sentence: <c> of </c>.</summary>
    private const string OfJoin = " of ";

    /// <summary>The lead words of the empty sentence: <c>No </c>.</summary>
    private const string NoneLead = "No ";

    /// <summary>The tail words of the empty sentence: <c> in the topology</c>.</summary>
    private const string InTheTopologyTail = " in the topology";

    /// <summary>The lead word of the pending sentence while nothing is healthy yet: <c>Checking </c>.</summary>
    private const string CheckingLead = "Checking ";

    /// <summary>The join of the pending sentence between the healthy noun and the pending count: <c> healthy, </c>.</summary>
    private const string HealthyBeingCheckedJoin = " healthy, ";

    /// <summary>The tail words of the pending sentence once some are healthy: <c> being checked</c>.</summary>
    private const string BeingCheckedTail = " being checked";

    /// <summary>The lead words of the all-healthy sentence for one node: <c>The only </c>.</summary>
    private const string TheOnlyLead = "The only ";

    /// <summary>The tail words of the all-healthy sentence for one node: <c> is healthy</c>.</summary>
    private const string IsHealthyTail = " is healthy";

    /// <summary>The lead word of the all-healthy sentence for every other total: <c>All </c>.</summary>
    private const string AllLead = "All ";

    /// <summary>The tail word of the all-healthy sentence for every other total: <c> healthy</c>.</summary>
    private const string HealthyTail = " healthy";

    /// <summary>
    /// The counted not-healthy sentence, <c>N of M &lt;noun&gt; not healthy</c>, said once here and read from both the
    /// header summary and the per-target detailed-health line, so the two cannot drift apart. The noun is
    /// pluralized on the total, and the counts are written in the invariant culture, so neither the digits nor the
    /// words change with whoever looks.
    /// </summary>
    /// <param name="notHealthy">How many are not healthy.</param>
    /// <param name="total">The total the counts fall against.</param>
    /// <param name="singularNoun">The noun of the one: <c>node</c> or <c>check</c>.</param>
    internal static string NotHealthyOf(int notHealthy, int total, string singularNoun) =>
        string.Create(CultureInfo.InvariantCulture, $"{notHealthy}{OfJoin}{total}{WordGap}{Plural.Noun(total, singularNoun)}{WordGap}{NotHealthyTail}");

    /// <summary>
    /// The sentence the header announces for the summary's counts: <see cref="HealthSummary.Total" /> is every node
    /// (Front Door endpoints and web apps), <see cref="HealthSummary.Healthy" /> is how many answered HTTP 200, and
    /// <see cref="HealthSummary.Pending" /> is how many are still being checked. The not-healthy count is
    /// <see cref="HealthSummary.NotHealthy" />, the rest, and the level the counts fall on is
    /// <see cref="HealthSummary.Level" />. Every arm takes its noun from
    /// <see cref="Plural.Noun(int, string, string?)" />, so a count of one says "node" and any other count says
    /// "nodes" in every sentence.
    /// </summary>
    public static string Text(HealthSummary summary)
    {
        var level = summary.Level;
        var total = summary.Total;
        var healthy = summary.Healthy;
        var pending = summary.Pending;
        var notHealthy = summary.NotHealthy;
        var noun = Plural.Noun(total, NodeNoun);

        return level switch
        {
            SummaryLevel.Empty => NoneLead + noun + InTheTopologyTail,
            SummaryLevel.Problems => NotHealthyOf(notHealthy, total, NodeNoun),
            SummaryLevel.Pending => healthy == 0
                ? string.Create(CultureInfo.InvariantCulture, $"{CheckingLead}{total}{WordGap}{noun}")
                : string.Create(
                    CultureInfo.InvariantCulture,
                    $"{healthy}{OfJoin}{total}{WordGap}{noun}{HealthyBeingCheckedJoin}{pending}{BeingCheckedTail}"),
            SummaryLevel.AllHealthy => Plural.Noun(
                total,
                TheOnlyLead + noun + IsHealthyTail,
                string.Create(CultureInfo.InvariantCulture, $"{AllLead}{total}{WordGap}{noun}{HealthyTail}")),
            _ => throw new ArgumentOutOfRangeException(nameof(summary)),
        };
    }

    /// <summary>
    /// The <see cref="HealthState" /> the header's badge shows for the summary's level. Healthy is the level's own word and
    /// holds even while the topology could not be read (<paramref name="hasErrors" />): that level is only ever read
    /// from a monitor that counted the nodes healthy. A problem, or a topology that could not be read, is unhealthy;
    /// while the checks run and nothing is known, the badge is pending.
    /// </summary>
    public static HealthState BadgeState(HealthSummary summary, bool hasErrors)
    {
        var level = summary.Level;
        return level switch
        {
            SummaryLevel.AllHealthy => HealthState.Healthy,
            SummaryLevel.Problems => HealthState.Unhealthy,
            SummaryLevel.Empty when hasErrors => HealthState.Unhealthy,
            SummaryLevel.Empty => HealthState.Pending,
            SummaryLevel.Pending when hasErrors => HealthState.Unhealthy,
            SummaryLevel.Pending => HealthState.Pending,
            _ => throw new ArgumentOutOfRangeException(nameof(summary)),
        };
    }

    /// <summary>
    /// The CSS class name the summary element carries, the part after <c>summary--</c>. The four are fixed words, named
    /// here and not derived from <see cref="SummaryLevel.ToString" />, so renaming a level never changes the markup.
    /// The style sheet gives them no rule today (the icon and the sentence carry the state); they are a stable hook,
    /// and any <c>.summary--*</c> rule <c>app.css</c> adds must name one of these words (pinned by
    /// <c>SummaryClassGuardTests</c>).
    /// </summary>
    public static string CssClass(HealthSummary summary)
    {
        var level = summary.Level;
        return level switch
        {
            SummaryLevel.Empty => "empty",
            SummaryLevel.Pending => "pending",
            SummaryLevel.AllHealthy => "allhealthy",
            SummaryLevel.Problems => "problems",
            _ => throw new ArgumentOutOfRangeException(nameof(summary)),
        };
    }
}
