using System.Globalization;

namespace Dashboard.Health;

/// <summary>Times as the dashboard shows them, in the time zone of the viewer.</summary>
public static class TimeText
{
    /// <summary>The number of one unit the page says before it rolls up to the next: a unit is used until two of
    /// the next, the rule <see cref="Span" /> documents.</summary>
    private const double UnitsBeforeRollUp = 2;

    /// <summary>Seconds before the unit rolls up to a minute: the BCL's <see cref="TimeSpan.SecondsPerMinute" />.</summary>
    private const double SecondsUntilMinutes = TimeSpan.SecondsPerMinute;

    /// <summary>
    /// Minutes (two hours) before the unit rolls up to an hour: <see cref="UnitsBeforeRollUp" /> of the BCL's
    /// <see cref="TimeSpan.MinutesPerHour" />.
    /// </summary>
    private const double MinutesUntilHours = UnitsBeforeRollUp * TimeSpan.MinutesPerHour;

    /// <summary>
    /// Hours (two days) before the unit rolls up to a day, <see cref="UnitsBeforeRollUp" /> of the BCL's
    /// <see cref="TimeSpan.HoursPerDay" />: the one home of the two-days boundary, for
    /// <see cref="Span" />, <see cref="DeploymentText.Age" /> and <see cref="DeliveryText.LeadTime" />.
    /// </summary>
    internal const double HoursUntilDays = UnitsBeforeRollUp * TimeSpan.HoursPerDay;

    /// <summary>Moments newer than this are "just now".</summary>
    private static readonly TimeSpan JustNow = TimeSpan.FromMinutes(1);

    /// <summary>The time of day: <c>15:04:05</c>.</summary>
    private const string ClockFormat = "HH:mm:ss";

    /// <summary>The calendar date as the dashboard writes it: <c>2026-10-04</c>.</summary>
    public const string DateFormat = "yyyy-MM-dd";

    /// <summary>Date and time to the minute with the offset from UTC: <c>2026-10-04 17:00 -05:00</c>.</summary>
    private const string DateAndTimeFormat = $"{DateFormat} HH:mm zzz";

    /// <summary>
    /// The UTC machine-readable form for a <c>time</c> element's <c>datetime</c> attribute: <c>2026-10-04T22:00:00Z</c>.
    /// </summary>
    private const string IsoFormat = $"{DateFormat}'T'HH:mm:ss'Z'";

    /// <summary>The word a length in milliseconds is said in: <c>85 ms</c>, <c>42.1 ms</c>.</summary>
    public const string MillisecondsUnit = "ms";

    /// <summary>The word a length in seconds is said in: <c>45 s</c>.</summary>
    public const string SecondsUnit = "s";

    /// <summary>The word a length in minutes is said in: <c>3 min</c>.</summary>
    public const string MinutesUnit = "min";

    /// <summary>The word a length in hours is said in: <c>2 h</c>, <c>5.2 h</c>.</summary>
    public const string HoursUnit = "h";

    /// <summary>The word a length in days is said in: <c>4 d</c>, <c>3.5 d</c>.</summary>
    public const string DaysUnit = "d";

    /// <summary>The word that turns a length into a moment in the past: <c>3 min</c> → <c>3 min ago</c>.</summary>
    private const string AgoSuffix = " ago";

    /// <summary>
    /// A length in one whole unit, truncated and in the invariant culture: <c>45 s</c>, <c>3 min</c>, <c>2 h</c>,
    /// <c>4 d</c> (<c>5 h</c> for five and a half hours). The one home of how a count of whole units is said, for
    /// <see cref="Span"/> and for <see cref="DeploymentText.Age"/>, each of which keeps its own unit boundaries. Its
    /// one-decimal sibling is <see cref="Tenth"/>, which keeps the tenth rather than truncating to the whole unit,
    /// and its rounded sibling is <see cref="Rounded"/>, which rounds to the even whole instead of truncating. The
    /// unit words themselves live here too (<see cref="MillisecondsUnit"/>, <see cref="SecondsUnit"/>,
    /// <see cref="MinutesUnit"/>, <see cref="HoursUnit"/>, <see cref="DaysUnit"/>), shared with
    /// <see cref="DeliveryText.LeadTime"/>, <see cref="HealthDetailText.Duration"/> and
    /// <see cref="HistoryText.Milliseconds"/>.
    /// </summary>
    internal static string Whole(double amount, string unit) =>
        string.Create(CultureInfo.InvariantCulture, $"{(int)amount} {unit}");

    /// <summary>
    /// The format of a length rounded to its whole unit: no decimal, in the invariant culture: <c>60</c>, <c>0</c>.
    /// Reads the one <see cref="Dashboard.Shares.WholeFormat" /> the whole dashboard stands on, so a rounded length
    /// and a whole percent can never drift apart.
    /// </summary>
    private const string WholeFormat = Shares.WholeFormat;

    /// <summary>
    /// The format of a length said to its tenth: at most one decimal, and a whole number is written without it
    /// (<c>5.2</c>, <c>2</c>), in the invariant culture. The one <see cref="Dashboard.Shares.TenthFormat" /> reads it,
    /// so the tenth word of a length and the tenth word of a percent can never drift apart.
    /// </summary>
    private const string TenthFormat = Shares.TenthFormat;

    /// <summary>
    /// A length in one unit said to its tenth, in the invariant culture: <c>5.2 h</c>, <c>3.5 d</c>, <c>2 h</c>,
    /// <c>1.5 s</c> - the number in <see cref="TenthFormat"/>, a space, then the unit. The one home of how a length is
    /// said to its tenth, the one-decimal counterpart of <see cref="Whole"/>, for <see cref="DeliveryText.LeadTime"/>
    /// (its hours and days arms), the standby seconds of <see cref="DeliveryText.Failover"/>, and
    /// <see cref="HealthDetailText.Duration"/> (its milliseconds and seconds arms), each of which keeps its own unit
    /// boundaries. Its rounded sibling is <see cref="Rounded"/>, which rounds to the even whole instead
    /// of keeping the tenth. The unit words are the shared words (<see cref="MillisecondsUnit"/>,
    /// <see cref="SecondsUnit"/>, <see cref="MinutesUnit"/>, <see cref="HoursUnit"/>, <see cref="DaysUnit"/>).
    /// </summary>
    internal static string Tenth(double amount, string unit) =>
        string.Create(CultureInfo.InvariantCulture, $"{amount.ToString(TenthFormat, CultureInfo.InvariantCulture)} {unit}");

    /// <summary>
    /// A length rounded to whole units (<see cref="Math.Round" />, to even) in the invariant culture: <c>40 min</c>,
    /// <c>60 min</c> for 0.9999 h, <c>-150 min</c> for -2.5 h, <c>-0 min</c> for a tiny negative, and <c>0 min</c> for
    /// <see cref="double.Epsilon" /> - the number in <see cref="WholeFormat"/>, a space, then the unit. The one home of
    /// how a length is rounded to its whole unit, the third sibling of <see cref="Whole"/> and <see cref="Tenth"/>, for
    /// the minutes arm of <see cref="DeliveryText.LeadTime"/>, which keeps its own unit boundaries.
    /// </summary>
    internal static string Rounded(double amount, string unit) =>
        string.Create(CultureInfo.InvariantCulture, $"{Math.Round(amount).ToString(WholeFormat, CultureInfo.InvariantCulture)} {unit}");

    /// <summary>
    /// A length said as a moment in the past: <c>3 min</c> → <c>3 min ago</c>. The one home of the <see cref="AgoSuffix"/>
    /// suffix, for <see cref="Ago"/>, <see cref="DeploymentText.Ago"/> and <see cref="VitalsText.Uptime"/>.
    /// </summary>
    internal static string Before(string length) => length + AgoSuffix;

    /// <summary>The time of day: <c>15:04:05</c>.</summary>
    public static string Clock(DateTimeOffset time, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTime(time, zone).ToString(ClockFormat, CultureInfo.InvariantCulture);

    /// <summary>Date and time to the minute with the offset from UTC: <c>2026-10-04 17:00 -05:00</c>.</summary>
    public static string DateAndTime(DateTimeOffset time, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTime(time, zone).ToString(DateAndTimeFormat, CultureInfo.InvariantCulture);

    /// <summary>
    /// A moment as its date and time followed by how long ago it was, in brackets:
    /// <c>2026-10-04 17:00 -05:00 (3 min ago)</c>. The one home of how <see cref="DateAndTime" /> and
    /// <see cref="Ago" /> are paired, for the resource-health tooltip (<c>ResourceHealthText.Describe</c> in <see cref="ResourceHealthText" />) and
    /// the hourly-report tooltip (<see cref="HourlyCheckText.Title" />).
    /// </summary>
    internal static string DateAndTimeAndAgo(DateTimeOffset time, DateTimeOffset now, TimeZoneInfo zone) =>
        $"{DateAndTime(time, zone)} ({Ago(time, now)})";

    /// <summary>The machine-readable form for the <c>datetime</c> attribute of a <c>time</c> element.</summary>
    public static string Iso(DateTimeOffset time) =>
        time.ToUniversalTime().ToString(IsoFormat, CultureInfo.InvariantCulture);

    /// <summary>
    /// A length of time in whole units: <c>45 s</c>, <c>3 min</c>, <c>2 h</c>, <c>4 d</c>. A unit is used until two of
    /// the next: minutes up to two hours, hours up to two days.
    /// </summary>
    public static string Span(TimeSpan span)
    {
        if (span < TimeSpan.Zero)
        {
            span = TimeSpan.Zero;
        }

        return span.TotalSeconds < SecondsUntilMinutes ? Whole(span.TotalSeconds, SecondsUnit)
            : span.TotalMinutes < MinutesUntilHours ? Whole(span.TotalMinutes, MinutesUnit)
            : span.TotalHours < HoursUntilDays ? Whole(span.TotalHours, HoursUnit)
            : Whole(span.TotalDays, DaysUnit);
    }

    /// <summary>How long ago a moment was: <c>just now</c> within a minute (and for a moment ahead of the clock), then <c>3 min ago</c>.</summary>
    public static string Ago(DateTimeOffset then, DateTimeOffset now) =>
        now - then < JustNow ? "just now" : Before(Span(now - then));
}
