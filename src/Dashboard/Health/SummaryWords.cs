namespace Dashboard.Health;

/// <summary>
/// What a <see cref="SummaryLevel" /> says: the sentence shown to the reader, the badge's health state and the
/// summary's CSS class. Every per-level saying lives here and nowhere else, so the four levels carry one meaning
/// each rather than three copies that drift apart. Each switch names every level and nothing else: a level the
/// enum does not name is refused by the <see cref="Enum.IsDefined(Enum)" /> guard first, and a new member of
/// <see cref="SummaryLevel" /> is a build error (CS8509, and warnings are errors) until its saying is added.
/// </summary>
public static class SummaryWords
{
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
        var noun = Plural.Noun(total, "node");

        return level switch
        {
            SummaryLevel.Empty => $"No {noun} in the topology",
            SummaryLevel.Problems => $"{notHealthy} of {total} {noun} not healthy",
            SummaryLevel.Pending => healthy == 0
                ? $"Checking {total} {noun}"
                : $"{healthy} of {total} {noun} healthy, {pending} being checked",
            SummaryLevel.AllHealthy => Plural.Noun(total, $"The only {noun} is healthy", $"All {total} {noun} healthy"),
            _ => throw new ArgumentOutOfRangeException(nameof(summary)),
        };
    }

    /// <summary>
    /// The <see cref="HealthState" /> the header's badge shows for the given level. Healthy is the level's own word and
    /// holds even while the topology could not be read (<paramref name="hasErrors" />): that level is only ever read
    /// from a monitor that counted the nodes healthy. A problem, or a topology that could not be read, is unhealthy;
    /// while the checks run and nothing is known, the badge is pending.
    /// </summary>
    public static HealthState BadgeState(SummaryLevel level, bool hasErrors)
    {
        if (!Enum.IsDefined(level))
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, null);
        }

#pragma warning disable CS8524 // Every named level has its arm below; the guard refused every value that is not one.
        return level switch
        {
            SummaryLevel.AllHealthy => HealthState.Healthy,
            SummaryLevel.Problems => HealthState.Unhealthy,
            SummaryLevel.Empty when hasErrors => HealthState.Unhealthy,
            SummaryLevel.Empty => HealthState.Pending,
            SummaryLevel.Pending when hasErrors => HealthState.Unhealthy,
            SummaryLevel.Pending => HealthState.Pending,
        };
#pragma warning restore CS8524
    }

    /// <summary>
    /// The CSS class name the summary element carries, the part after <c>summary--</c>. The four are fixed words, named
    /// here and not derived from <see cref="SummaryLevel.ToString" />, so renaming a level never changes the markup.
    /// The style sheet gives them no rule today (the icon and the sentence carry the state); they are a stable hook,
    /// and any <c>.summary--*</c> rule <c>app.css</c> adds must name one of these words (pinned by
    /// <c>SummaryClassGuardTests</c>).
    /// </summary>
    public static string CssClass(SummaryLevel level)
    {
        if (!Enum.IsDefined(level))
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, null);
        }

#pragma warning disable CS8524 // Every named level has its arm below; the guard refused every value that is not one.
        return level switch
        {
            SummaryLevel.Empty => "empty",
            SummaryLevel.Pending => "pending",
            SummaryLevel.AllHealthy => "allhealthy",
            SummaryLevel.Problems => "problems",
        };
#pragma warning restore CS8524
    }
}
