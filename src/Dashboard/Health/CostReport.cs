using System.Globalization;
using System.Text.Json;

namespace Dashboard.Health;

/// <summary>
/// What the system cost in Azure: the content of the file at <c>system.costUrl</c> of the topology (<c>cost.json</c>,
/// which a workflow of the system repository publishes from Azure Cost Management). Per environment, for what no
/// environment owns (<see cref="SharedName"/>) and for the whole system: the last complete day (in
/// <see cref="CostText.DayZone"/>), the seven days that end with it and its month so far. Every part is optional, and
/// nothing of it is live: the numbers are those of <see cref="AsOf"/>.
/// </summary>
/// <param name="Generated">When the file's content last changed. It is not the time of a check.</param>
/// <param name="Currency">The currency Azure bills in, such as <c>USD</c>.</param>
/// <param name="AsOf">The last complete day (in <see cref="CostText.DayZone"/>) the numbers include.</param>
/// <param name="System">The whole system; null when the file does not say.</param>
/// <param name="Entries">The environments, in the file's order, with the entry of what they share.</param>
public sealed record CostReport(DateTimeOffset? Generated, string? Currency, DateOnly? AsOf, CostAmounts? System, IReadOnlyList<CostEntry> Entries)
{
    /// <summary>The name of the entry of what carries no environment: the resources every environment shares.</summary>
    public const string SharedName = "shared";

    // The words of the cost file, named once here so a rename in the contract cannot silently read null
    // while the true word sits untyped elsewhere.

    /// <summary>The word of the array of environment entries.</summary>
    private const string EnvironmentsWord = "environments";

    /// <summary>The word of the whole-system sums.</summary>
    private const string SystemWord = "system";

    /// <summary>The word of the currency code.</summary>
    private const string CurrencyWord = "currency";

    /// <summary>The word of the last complete day the numbers include.</summary>
    private const string AsOfWord = "asOf";

    /// <summary>What no single environment owns; null when the file has no such entry.</summary>
    public CostEntry? Shared => Find(SharedName);

    public static bool IsShared(string name) => string.Equals(name, SharedName, StringComparison.OrdinalIgnoreCase);

    /// <summary>The entry of an environment; null when the file has none.</summary>
    public CostEntry? Find(string name) =>
        Entries.FirstOrDefault(entry => string.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The entries that are neither an environment the page shows nor <see cref="SharedName"/>: what Azure still
    /// bills under the name of an environment the topology no longer has.
    /// </summary>
    public IReadOnlyList<CostEntry> Others(IEnumerable<string> environments)
    {
        ArgumentNullException.ThrowIfNull(environments);
        var shown = environments.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return [.. Entries.Where(entry => !IsShared(entry.Name) && !shown.Contains(entry.Name))];
    }

    /// <summary>
    /// The entries the cost page shows after the environments: what Azure still bills under the name of an
    /// environment the topology no longer has, then the entry of what the environments share
    /// (<see cref="Shared"/>), skipped when the file has none. Nothing else.
    /// </summary>
    public IReadOnlyList<CostEntry> DisplayEntries(IEnumerable<string> environmentNames)
    {
        ArgumentNullException.ThrowIfNull(environmentNames);
        return [.. Others(environmentNames).Append(Shared).OfType<CostEntry>()];
    }

    /// <summary>The file's content; null when it is not a JSON object with <c>system</c> or <c>environments</c>.</summary>
    public static CostReport? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var entries = JsonRead.Items(root, EnvironmentsWord).Select(CostEntry.Read).OfType<CostEntry>().ToList();
            var system = JsonRead.Section(root, SystemWord) is { } total ? CostAmounts.Read(total) : null;
            var asOf = ReadDay(root);
            return entries.Count == 0 && system is null
                ? null
                : new CostReport(JsonRead.Generated(root), JsonRead.Text(root, CurrencyWord), asOf, system, entries);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The <c>asOf</c> of the file as a day, in exactly <see cref="CostText.DayFormat"/>; null otherwise.</summary>
    private static DateOnly? ReadDay(JsonElement root) =>
        DateOnly.TryParseExact(JsonRead.Text(root, AsOfWord), CostText.DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day
            : null;
}

/// <summary>
/// Three sums of complete days in <see cref="CostText.DayZone"/>; one that Azure did not give is null, and the page
/// shows a dash.
/// </summary>
/// <param name="Yesterday">The last complete day (<see cref="CostReport.AsOf"/>).</param>
/// <param name="Last7Days">The seven days that end with it.</param>
/// <param name="MonthToDate">The first of its month up to it.</param>
public sealed record CostAmounts(double? Yesterday, double? Last7Days, double? MonthToDate)
{
    /// <summary>The word of the last complete day.</summary>
    internal const string YesterdayWord = "yesterday";

    /// <summary>The word of the seven days that end with it.</summary>
    internal const string Last7DaysWord = "last7Days";

    /// <summary>The word of the first of its month up to it.</summary>
    internal const string MonthToDateWord = "monthToDate";

    internal static CostAmounts Read(JsonElement element) =>
        new(JsonRead.Signed(element, YesterdayWord), JsonRead.Signed(element, Last7DaysWord), JsonRead.Signed(element, MonthToDateWord));
}

/// <summary>The cost of one environment, or of what the environments share.</summary>
/// <param name="TopServices">The services that cost most this month, the most expensive first.</param>
/// <param name="Estimate">
/// The environment's estimated part of what the environments share (a cluster that runs them all); null when the file
/// gives none. It is not added to <paramref name="Amounts"/>: the shared entry still holds the whole.
/// </param>
public sealed record CostEntry(string Name, CostAmounts Amounts, IReadOnlyList<CostService> TopServices, CostEstimate? Estimate = null)
{
    /// <summary>The word of the entry's name and of every service's name.</summary>
    private const string NameWord = "name";

    /// <summary>The word of the array of the services that cost most.</summary>
    private const string TopServicesWord = "topServices";

    /// <summary>The word of the environment's estimated part of the shared cost.</summary>
    private const string EstimateWord = "estimate";

    internal static CostEntry? Read(JsonElement element) =>
        JsonRead.Text(element, NameWord) is { } name
            ? new CostEntry(
                name,
                CostAmounts.Read(element),
                [.. JsonRead.Items(element, TopServicesWord)
                    .Select(service => (Name: JsonRead.Text(service, NameWord), Amount: JsonRead.Signed(service, CostAmounts.MonthToDateWord)))
                    .Where(service => service.Name is not null)
                    .Select(service => new CostService(service.Name!, service.Amount))],
                JsonRead.Section(element, EstimateWord) is { } estimate ? CostEstimate.Read(estimate) : null)
            : null;
}

/// <summary>
/// An environment's part of a cost the environments share, estimated by the file's publisher: the shared cost times
/// the share of CPU and memory the environment's pods request of what all pods request.
/// </summary>
/// <param name="Share">The share, 0 to 1; null when the file does not say.</param>
public sealed record CostEstimate(double? Share, CostAmounts Amounts)
{
    /// <summary>The word of the share, 0 to 1.</summary>
    private const string ShareWord = "share";

    internal static CostEstimate? Read(JsonElement element)
    {
        var amounts = CostAmounts.Read(element);
        var share = JsonRead.Signed(element, ShareWord) is { } value and >= 0 and <= 1 ? value : (double?)null;
        return amounts is { Yesterday: null, Last7Days: null, MonthToDate: null } ? null : new CostEstimate(share, amounts);
    }
}

/// <summary>An Azure service (as Cost Management names it) and what it cost in the month so far.</summary>
public sealed record CostService(string Name, double? MonthToDate);

/// <summary>An amount with the days it covers: <c>$1.52</c> and <c>yesterday</c>.</summary>
/// <remarks>
/// The words are the caller's: a part is a value object built by its one producer, <see cref="CostText.Parts" />.
/// <see cref="Amount" /> and <see cref="Period" /> are never null by contract, and the record
/// does not refuse a null on purpose - the same decision as <see cref="AvailabilityPart" />.
/// </remarks>
/// <param name="Amount">The amount in words, or <see cref="CostText.NoNumber" />. Never null.</param>
/// <param name="Period">The days the amount covers. Never null.</param>
public sealed record CostPart(string Amount, string Period);

/// <summary>The cost in the words of the page. Nothing here says "now": every wording names the days it covers.</summary>
public static class CostText
{
    /// <summary>
    /// What stands for a number Azure did not give: the dashboard's one empty-cell mark, reading the one
    /// <see cref="TargetStatus.NotGiven" /> the whole dashboard stands on.
    /// </summary>
    public const string NoNumber = TargetStatus.NotGiven;

    /// <summary>The currency code said with a leading $ instead of after the number.</summary>
    public const string Dollars = "USD";

    /// <summary>
    /// <c>$1.52</c>, <c>$1,204.00</c>, <c>-$0.30</c>; another currency by its code (<c>1.52 EUR</c>); a dash for no
    /// number.
    /// </summary>
    public static string Money(double? amount, string? currency)
    {
        if (amount is not { } value)
        {
            return NoNumber;
        }

        // An amount that rounds to nothing has no sign.
        var rounded = Math.Round(Math.Abs(value), CentsDigits, MidpointRounding.AwayFromZero);
        var sign = value < 0 && rounded > 0 ? "-" : string.Empty;
        var number = rounded.ToString(MoneyFormat, CultureInfo.InvariantCulture);
        return currency switch
        {
            null => $"{sign}{number}",
            _ when string.Equals(currency, Dollars, StringComparison.OrdinalIgnoreCase) => $"{sign}${number}",
            _ => $"{sign}{number} {currency}",
        };
    }

    /// <summary>
    /// The day the first number covers: <c>yesterday</c> only while it is the day before <paramref name="now"/> in
    /// <see cref="DayZone"/>, else the date (<c>on 2026-10-03</c>), so a file that was not renewed never reads as recent.
    /// </summary>
    public static string Day(DateOnly? asOf, DateTimeOffset now)
    {
        var yesterday = UtcDay(now).AddDays(-1);
        return asOf switch
        {
            null => NoDayOfItsOwn(),
            DateOnly day when day == yesterday => Yesterday(),
            DateOnly day => OnDay(day),
        };
    }

    /// <summary>
    /// The month the last number covers: <c>this month</c> while <paramref name="now"/> is in it (in <see cref="DayZone"/>),
    /// else its name (<c>in September</c>, on the first of a month and for an old file), with the year when that differs too.
    /// </summary>
    public static string Month(DateOnly? asOf, DateTimeOffset now)
    {
        var today = UtcDay(now);
        return asOf switch
        {
            null => ThisMonth(),
            DateOnly day when IsSameMonth(day, today) => ThisMonth(),
            DateOnly day when IsSameYear(day, today) => InMonth(day),
            DateOnly day => InMonthOfYear(day),
        };
    }

    /// <summary>The three amounts with their days: <c>$1.52 yesterday</c>, <c>$9.80 in 7 days</c>, <c>$11.02 this month</c>.</summary>
    public static IReadOnlyList<CostPart> Parts(CostAmounts amounts, string? currency, DateOnly? asOf, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(amounts);
        return
        [
            new CostPart(Money(amounts.Yesterday, currency), Day(asOf, now)),
            new CostPart(Money(amounts.Last7Days, currency), LastSevenDays()),
            new CostPart(Money(amounts.MonthToDate, currency), Month(asOf, now)),
        ];
    }

    /// <summary><c>$1.52 yesterday · $9.80 in 7 days · $11.02 this month · as of 2026-10-06 (UTC)</c>.</summary>
    public static string Line(CostAmounts amounts, CostReport report, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(report);
        var parts = Parts(amounts, report.Currency, report.AsOf, now).Select(part => $"{part.Amount} {part.Period}");
        return string.Join(PartSeparator, AsOf(report.AsOf) is { } asOf ? parts.Append(asOf) : parts);
    }

    /// <summary>
    /// <c>as of 2026-10-06 (UTC)</c>: the last day the numbers include; null when the file does not say. The days of a
    /// cost are days in <see cref="DayZone"/>, on a page whose times are the viewer's: the line says so where it names the day.
    /// </summary>
    public static string? AsOf(DateOnly? asOf) => asOf is { } day ? $"{AsOfLead}{Date(day)}{BracketOpen}{DayZone}{BracketClose}" : null;

    /// <summary>The time zone of every day of a cost.</summary>
    public const string DayZone = "UTC";

    /// <summary>
    /// The format of every day of a cost: the <c>asOf</c> of the file, and every date the page prints. The value is
    /// read from its owner, <see cref="TimeText.DateFormat" />, so the cost day never drifts from the work chart's
    /// week label.
    /// </summary>
    public const string DayFormat = TimeText.DateFormat;

    /// <summary>The separator of the parts of a cost line: <c> · </c>. The value is read from its owner,
    /// <see cref="Work.WorkMeasureText.PartSeparator" />, so the cost line never drifts from the measure line.</summary>
    private const string PartSeparator = Work.WorkMeasureText.PartSeparator;

    /// <summary>
    /// The separator of the services of a cost's <see cref="Services"/>: <c>SQL Database $0.97, Azure Container Apps
    /// $0.62</c>. The value is read from the owner <see cref="CardParts.PartSeparator" />, the one separator for comma
    /// lists in the Health namespace, so the services line never drifts from the card lines beside it.
    /// </summary>
    private const string ServiceSeparator = CardParts.PartSeparator;

    /// <summary>The format of a month named for a viewer of a different month: <c>September</c>.</summary>
    private const string MonthName = "MMMM";

    /// <summary>The format of a month named for a viewer of a different year: <c>September 2025</c>.</summary>
    private const string MonthNameAndYear = "MMMM yyyy";

    /// <summary>The digits after the point an amount is rounded to and said with: cents.</summary>
    private const int CentsDigits = 2;

    /// <summary>The format of an amount: thousands grouped, exactly <see cref="CentsDigits"/> digits after the point (<c>1,204.00</c>).</summary>
    private const string MoneyFormat = "#,0.00";

    /// <summary>The whole a <see cref="CostEstimate.Share"/> is a fraction of: the share is 0 to 1, so the whole is 1.</summary>
    private const double EstimateWhole = 1d;

    /// <summary>
    /// The format of the whole number the estimate's share is rounded to and said with: a whole percent (<c>20</c>).
    /// Reads the one <see cref="Dashboard.Shares.WholeFormat" /> the whole dashboard stands on, so the estimate's
    /// percent and every other whole percent can never drift apart.
    /// </summary>
    private const string EstimatePercentFormat = Shares.WholeFormat;

    /// <summary>The tail of the estimate's share clause: <c> of what all pods request</c>.</summary>
    private const string EstimateShareTail = " of what all pods request";

    /// <summary>The lead of the <see cref="AsOf"/> clause: <c>as of </c>.</summary>
    private const string AsOfLead = "as of ";

    /// <summary>The opening bracket of a parenthesised clause, shared by <see cref="AsOf"/> and <see cref="EstimateShare"/>: <c> (</c>.</summary>
    private const string BracketOpen = " (";

    /// <summary>The closing bracket of a parenthesised clause, shared by <see cref="AsOf"/> and <see cref="EstimateShare"/>: <c>)</c>.</summary>
    private const string BracketClose = ")";

    /// <summary>The lead of the <see cref="Services"/> sentence: <c>Most </c>.</summary>
    private const string ServicesLead = "Most ";

    /// <summary>The label lead of the <see cref="Services"/> sentence, between the month and the list: <c>: </c>.</summary>
    private const string ServicesLabelLead = ": ";

    /// <summary>The lead of the <see cref="Estimate"/> sentence: <c>plus about </c>.</summary>
    private const string EstimateLead = "plus about ";

    /// <summary>The subject of the <see cref="Estimate"/> sentence, between the month and the share clause: <c> of what the environments share</c>.</summary>
    private const string EstimateSubject = " of what the environments share";

    public static string Date(DateOnly day) => day.ToString(DayFormat, CultureInfo.InvariantCulture);

    /// <summary>A month of the file named for a viewer who stands in another one: <c>in September</c>,
    /// <c>in September 2025</c>. Its name is the invariant one, whatever the reader's culture, as is every day
    /// of a cost.</summary>
    private static string In(string format, DateOnly day) => $"in {day.ToString(format, CultureInfo.InvariantCulture)}";

    /// <summary>The calendar day of <paramref name="now"/> in <see cref="DayZone"/>, whatever zone its moment carries: the one day every period word of a cost is counted from.</summary>
    private static DateOnly UtcDay(DateTimeOffset now) => DateOnly.FromDateTime(now.UtcDateTime);

    /// <summary>The word of a file that names no day: its sums cover the last full day, and nothing else is said of them.</summary>
    private static string NoDayOfItsOwn() => "in the last full day";

    /// <summary>The word of the one day that is the UTC day before the rendering.</summary>
    private static string Yesterday() => "yesterday";

    /// <summary>The word of the middle amount: the seven days the file's <c>last7Days</c> sum covers, whatever day the rendering stands on.</summary>
    private static string LastSevenDays() => "in 7 days";

    /// <summary>The date a day is said by when it is not the UTC day before the rendering.</summary>
    private static string OnDay(DateOnly day) => $"on {Date(day)}";

    /// <summary>Whether <paramref name="day"/> stands in the month <paramref name="today"/> is in.</summary>
    private static bool IsSameMonth(DateOnly day, DateOnly today) => day.Year == today.Year && day.Month == today.Month;

    /// <summary>Whether <paramref name="day"/> stands in the year <paramref name="today"/> is in.</summary>
    private static bool IsSameYear(DateOnly day, DateOnly today) => day.Year == today.Year;

    /// <summary>The word of the month the rendering stands in, and of a file that names no day at all.</summary>
    private static string ThisMonth() => "this month";

    /// <summary>The month's name alone, in the other months of the year the rendering stands in.</summary>
    private static string InMonth(DateOnly day) => In(MonthName, day);

    /// <summary>The month's name with its year, in every year the rendering does not stand in.</summary>
    private static string InMonthOfYear(DateOnly day) => In(MonthNameAndYear, day);

    /// <summary>
    /// <c>Most this month: Azure Container Apps $6.10, SQL Database $2.00</c>; null when the file names no service.
    /// </summary>
    public static string? Services(IReadOnlyList<CostService>? services, CostReport report, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(report);
        return services is { Count: > 0 }
            ? $"{ServicesLead}{Month(report.AsOf, now)}{ServicesLabelLead}{string.Join(ServiceSeparator, services.Select(service => ServiceAmount(service, report.Currency)))}"
            : null;
    }

    /// <summary>One service of <see cref="Services"/>: its name and its month-to-date amount, <c>SQL Database $0.97</c>, a dash when it has no amount.</summary>
    private static string ServiceAmount(CostService service, string? currency) =>
        $"{service.Name} {Money(service.MonthToDate, currency)}";

    /// <summary>
    /// The estimate's share as a whole percent, rounded half away from zero (<c>12.5</c> -> <c>13</c>), unlike the
    /// half-to-even <see cref="Shares.WholePercent" />: the estimate is the one place the dashboard says a percent
    /// rounded that way, and the rounding is named beside the words it rounds so a reader sees the rule without
    /// parsing the line that says the words.
    /// </summary>
    private static double EstimatePercent(double share) =>
        Math.Round(Shares.Of(share, EstimateWhole), MidpointRounding.AwayFromZero);

    /// <summary>
    /// <c>(20 % of what all pods request)</c>: the estimate's share of what all pods request, rounded away from zero
    /// to the whole percent it stands on, in the invariant culture.
    /// </summary>
    internal static string EstimateShare(double share) =>
        $"{BracketOpen}{EstimatePercent(share).ToString(EstimatePercentFormat, CultureInfo.InvariantCulture)}{Shares.PercentSign}{EstimateShareTail}{BracketClose}";

    /// <summary>
    /// <c>plus about $2.69 this month of what the environments share (20 % of what all pods request)</c>; null when
    /// the estimate has no amount for the month.
    /// </summary>
    public static string? Estimate(CostEstimate? estimate, CostReport report, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(report);
        if (estimate?.Amounts.MonthToDate is not { } amount)
        {
            return null;
        }

        var share = estimate.Share is { } part ? EstimateShare(part) : string.Empty;
        return $"{EstimateLead}{Money(amount, report.Currency)} {Month(report.AsOf, now)}{EstimateSubject}{share}";
    }

    /// <summary>What an estimate is, for its tooltip.</summary>
    public const string EstimateHelp =
        "An estimate, not a bill: the cost of the cluster that no environment's tag claims, times the share of CPU and memory "
        + "this environment's pods request of what all running pods request now. It stays part of what the environments share.";

    /// <summary>What the numbers are and how old, for the tooltip of every cost line.</summary>
    public static string Help(CostReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        var upTo = report.AsOf is { } day ? $" up to {Date(day)}" : string.Empty;
        var days = $"complete {DayZone} days{upTo}";
        return $"Not live: what Azure Cost Management reported for {days}, by the tag \"environment\" of the resources. "
            + "Azure's cost arrives hours late and is amended for a day or two; a workflow of the system repository reads it hourly until the day is complete, then every six hours.";
    }

    /// <summary>What the entry <see cref="CostReport.SharedName"/> holds.</summary>
    public const string SharedHelp =
        "What carries no tag \"environment\": the resources the environments share, such as the Front Door profile, the registry "
        + "and the Terraform state, and what Azure bills without tags.";

    /// <summary>What an entry is that belongs to no environment of the page and is not the shared one.</summary>
    public static string OtherHelp(string name) =>
        $"Azure bills resources with the tag \"environment\" = \"{name}\", which is no environment of this topology.";
}
