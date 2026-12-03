using System.Text.Json;

namespace Dashboard.Health;

/// <summary>The state of one entry of a detailed health check, as ASP.NET Core's health checks name them.</summary>
public enum CheckState
{
    Healthy,

    /// <summary>It works, with a reservation: the app answers its health check with HTTP 200 all the same.</summary>
    Degraded,

    Unhealthy,

    /// <summary>A status this dashboard does not know.</summary>
    Unknown,
}

/// <summary>One entry of a detailed health check: one thing the app depends on and checks.</summary>
/// <param name="Name">The entry's name, as the app registered the check (<c>DataAccess</c>).</param>
/// <param name="State">What the check found.</param>
/// <param name="Description">The check's own words; null when it gave none.</param>
/// <param name="DurationMs">How long the check took, in milliseconds.</param>
public sealed record HealthCheckEntry(string Name, CheckState State, string? Description = null, double? DurationMs = null)
{
    public bool IsHealthy => State == CheckState.Healthy;
}

/// <summary>
/// What a node's health check found, entry by entry: the answer of its detailed health check
/// (<c>deployables[].healthDetailPath</c> of the topology, for example <c>/_healthcheck/detailed</c>). The health
/// check itself answers with a status only; this says which dependency is the reason.
/// </summary>
/// <param name="Entries">The entries, in the order of the answer.</param>
/// <param name="ReadAt">When the dashboard read it.</param>
public sealed record HealthDetail(IReadOnlyList<HealthCheckEntry> Entries, DateTimeOffset ReadAt)
{
    /// <summary>The answer's word of the list of checks.</summary>
    private const string EntriesField = "entries";

    /// <summary>The word of an entry's name; an entry without it is left out.</summary>
    private const string NameField = "name";

    /// <summary>The word of an entry's status, matched against the <c>Said*</c> words.</summary>
    private const string StatusField = "status";

    /// <summary>The word of the check's own words.</summary>
    private const string DescriptionField = "description";

    /// <summary>The word of how long the check took, in milliseconds.</summary>
    private const string DurationField = "durationMs";

    /// <summary>The status ASP.NET Core writes for <see cref="CheckState.Healthy" />, compared after <c>ToLowerInvariant()</c>.</summary>
    private const string SaidHealthy = "healthy";

    /// <summary>The status ASP.NET Core writes for <see cref="CheckState.Degraded" />, compared after <c>ToLowerInvariant()</c>.</summary>
    private const string SaidDegraded = "degraded";

    /// <summary>The status ASP.NET Core writes for <see cref="CheckState.Unhealthy" />, compared after <c>ToLowerInvariant()</c>.</summary>
    private const string SaidUnhealthy = "unhealthy";

    /// <summary>The entries that are not healthy, the worst first (unhealthy, degraded, unknown), then in the answer's order.</summary>
    public IReadOnlyList<HealthCheckEntry> NotHealthy =>
        [.. Entries.Where(entry => !entry.IsHealthy).OrderBy(entry => HealthDetailText.Severity(entry.State))];

    /// <summary>The entry of that name, whatever its case; null when the answer has none.</summary>
    public HealthCheckEntry? Find(string? name) =>
        name is null ? null : Entries.FirstOrDefault(entry => string.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The endpoint's answer; null when it is not a JSON object with <c>entries</c> that name at least one check (an
    /// older app, an error page). An entry without a name is left out; a status that is absent or not known is
    /// <see cref="CheckState.Unknown"/>.
    /// </summary>
    public static HealthDetail? Parse(string? json, DateTimeOffset readAt)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var entries = JsonRead.Items(document.RootElement, EntriesField)
                .Select(entry => (Name: JsonRead.Text(entry, NameField), Element: entry))
                .Where(entry => entry.Name is not null)
                .Select(entry => new HealthCheckEntry(
                    entry.Name!,
                    StateOf(JsonRead.Text(entry.Element, StatusField)),
                    JsonRead.Text(entry.Element, DescriptionField),
                    JsonRead.Number(entry.Element, DurationField)))
                .ToList();
            return entries.Count == 0 ? null : new HealthDetail(entries, readAt);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static CheckState StateOf(string? status) => status?.ToLowerInvariant() switch
    {
        SaidHealthy => CheckState.Healthy,
        SaidDegraded => CheckState.Degraded,
        SaidUnhealthy => CheckState.Unhealthy,
        _ => CheckState.Unknown,
    };
}

/// <summary>The entries of a detailed health check in the words of the tiles.</summary>
public static class HealthDetailText
{
    /// <summary>The milliseconds in one second (the BCL's <see cref="TimeSpan.MillisecondsPerSecond"/>): the boundary and the divisor are the same fact.</summary>
    private const double MillisecondsPerSecond = TimeSpan.MillisecondsPerSecond;

    /// <summary>
    /// The smallest duration shown in digits: below this <see cref="TimeText.Tenth" /> rounds to 0.1, so these
    /// durations are said as <see cref="UnderSmallestShown" /> instead - half of the last digit <see cref="TimeText.Tenth" />
    /// shows, the tie to the format and the word in the text is explicit here.
    /// </summary>
    private const double SmallestShown = 0.05;

    /// <summary>
    /// What <see cref="Duration" /> says below <see cref="SmallestShown" />: the floor phrase is built from
    /// <see cref="TimeText.MillisecondsUnit" />, so the words move together with the unit.
    /// </summary>
    private const string UnderSmallestShown = "under 0.1 " + TimeText.MillisecondsUnit;

    /// <summary>How many characters of a failing entry's name the one-line summary holds.</summary>
    private const int NameLength = 20;

    /// <summary>
    /// The word for a state the checks say nothing about: <c>CheckState.Unknown</c> and any status the dashboard
    /// does not know. Owned by <see cref="HealthDetailText" /> so that <c>ResourceHealthText</c> and
    /// <c>RuntimePayloadBuilder</c> read it from here instead of writing their own copy (#2055).
    /// </summary>
    internal const string NotKnown = "Not known";

    /// <summary>
    /// The word for <see cref="CheckState.Degraded" />: <c>Degraded</c>. Owned by <see cref="HealthDetailText" /> so
    /// that <c>ResourceHealthText</c> reads it from here instead of writing its own copy (#2430), the way
    /// <see cref="NotKnown" /> is shared since #2055, so a degraded box on the Resource Health line and a degraded check
    /// on the health tile cannot drift apart.
    /// </summary>
    internal const string DegradedWord = "Degraded";

    /// <summary>The order of the states, the worst first: unhealthy, degraded, unknown. Healthy and any state the enum does not name rank just after it.</summary>
    private static readonly CheckState[] WorstFirst = [CheckState.Unhealthy, CheckState.Degraded, CheckState.Unknown];

    /// <summary>The lead words of <see cref="Failed" />'s sentence, before the list of the entries that failed.</summary>
    private const string NotHealthyLead = "Not healthy: ";

    /// <summary>The lead word of <see cref="Title" />'s duration sentence, before the duration: <c>Took 42.1 ms.</c></summary>
    private const string TookLead = "Took ";

    /// <summary>
    /// The stop that ends each of <see cref="Title" />'s sentences - the headline, the check's own words (when they do
    /// not already end in it) and the duration sentence: <c>DataAccess: Healthy.</c>
    /// </summary>
    private const char SentenceEnd = '.';

    /// <summary>
    /// The separator between <see cref="Title" />'s sentences: the one <see cref="TooltipClauses.SentenceSeparator" />
    /// holds, so a mark's tooltip joins its sentences the way every other tooltip does.
    /// </summary>
    private const char SentenceSeparator = TooltipClauses.SentenceSeparator;

    /// <summary>The separator between the entries in <see cref="Failed" />'s list: the one <see cref="CardParts.PartSeparator" /> holds.</summary>
    private const string ListSeparator = CardParts.PartSeparator;

    /// <summary>
    /// The noun of the checks a detailed health check counts, asked of <see cref="Plural" /> by
    /// <see cref="Summary" />: <c>check</c> for one, <c>checks</c> for every other count. Named once here, so the
    /// three places the summary says it move together if the word moves.
    /// </summary>
    private const string CheckNoun = "check";

    /// <summary>The tail word of <see cref="Summary" />'s every-entry-healthy sentence: <c>4 checks healthy</c>.</summary>
    private const string HealthyTail = "healthy";

    /// <summary>
    /// The state's word: a mark is never colour alone. The mark's <c>Healthy</c> reads <see cref="HealthClassifier.HealthyWord" />,
    /// but the mark is its own vocabulary: its wire word is the lowercase <c>healthy</c> that ASP.NET Core's health checks write and
    /// <see cref="HealthDetail.Parse" /> reads (<c>SaidHealthy</c>), a different spelling and a different format from the page's badge word
    /// and from <see cref="ContainerAppProbe.HealthyWord" /> (the container app's payload word), deliberately free to differ from both.
    /// </summary>
    public static string Label(CheckState state) => state switch
    {
        CheckState.Healthy => HealthClassifier.HealthyWord,
        CheckState.Degraded => DegradedWord,
        CheckState.Unhealthy => HealthClassifier.UnhealthyWord,
        _ => NotKnown,
    };

    /// <summary>The state's position in <see cref="WorstFirst" />; every other state ranks just after it.</summary>
    public static int Severity(CheckState state) =>
        Array.IndexOf(WorstFirst, state) is var rank and >= 0 ? rank : WorstFirst.Length;

    /// <summary>The icon of a mark, by shape: check, warning triangle, cross, dots.</summary>
    public static HealthState Icon(CheckState state) => state switch
    {
        CheckState.Healthy => HealthState.Healthy,
        CheckState.Degraded => HealthState.Unhealthy,
        CheckState.Unhealthy => HealthState.Unreachable,
        _ => HealthState.Pending,
    };

    /// <summary>A mark's tooltip: <c>DataAccess: Healthy. Database connection successful. Took 42.1 ms.</c></summary>
    public static string Title(HealthCheckEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var parts = new List<string> { $"{entry.Name}: {Label(entry.State)}{SentenceEnd}" };
        if (entry.Description is { } description)
        {
            parts.Add(description.EndsWith(SentenceEnd) ? description : $"{description}{SentenceEnd}");
        }

        if (entry.DurationMs is { } duration)
        {
            parts.Add($"{TookLead}{Duration(duration)}{SentenceEnd}");
        }

        return string.Join(SentenceSeparator, parts);
    }

    /// <summary><c>42.1 ms</c>; under a tenth of a millisecond <c>under 0.1 ms</c>; from a second on <c>1.2 s</c>.</summary>
    public static string Duration(double milliseconds) =>
        milliseconds < SmallestShown ? UnderSmallestShown
        : milliseconds < MillisecondsPerSecond ? TimeText.Tenth(milliseconds, TimeText.MillisecondsUnit)
        : TimeText.Tenth(milliseconds / MillisecondsPerSecond, TimeText.SecondsUnit);

    /// <summary>
    /// One short line for all entries: <c>4 checks healthy</c>; the one that is not, by name, <c>DataAccess
    /// unhealthy</c>; or how many are not, <c>2 of 4 checks not healthy</c> (the marks' tooltips name them).
    /// </summary>
    public static string Summary(HealthDetail detail)
    {
        ArgumentNullException.ThrowIfNull(detail);
        var failing = detail.NotHealthy;
        var count = detail.Entries.Count;
        return failing.Count switch
        {
            0 => $"{Plural.Of(count, CheckNoun)} {HealthyTail}",
            1 => $"{Brief(failing[0].Name, NameLength)} {Label(failing[0].State).ToLowerInvariant()}",
            _ => SummaryWords.NotHealthyOf(failing.Count, count, CheckNoun),
        };
    }

    /// <summary>
    /// Words cut to what a line of the diagram holds: the first sentence when that fits, otherwise the start with an
    /// ellipsis. The tooltip has them in full.
    /// </summary>
    public static string Brief(string text, int length)
    {
        ArgumentNullException.ThrowIfNull(text);
        var sentence = text.IndexOf(". ", StringComparison.Ordinal) is var end and >= 0 ? text[..end] : text.TrimEnd('.');
        return sentence.Length <= length ? sentence : Ellipsis.Cut(text, length);
    }

    /// <summary>
    /// One entry's phrase in <see cref="Failed" />'s list: its name in brackets with its state and its own words:
    /// <c>DataAccess (Unhealthy: Login failed)</c>.
    /// </summary>
    public static string Failing(HealthCheckEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return $"{entry.Name} ({Label(entry.State)}{TextReason.Reason(entry.Description)})";
    }

    /// <summary>
    /// Which entries are the reason a node's health check fails, each with its state and its own words:
    /// <c>Not healthy: DataAccess (Unhealthy: Login failed), LlmGateway (Degraded)</c>. Null when every entry is healthy.
    /// </summary>
    public static string? Failed(HealthDetail? detail)
    {
        if (detail is null || detail.NotHealthy is not { Count: > 0 } failing)
        {
            return null;
        }

        return NotHealthyLead + string.Join(ListSeparator, failing.Select(Failing));
    }
}
