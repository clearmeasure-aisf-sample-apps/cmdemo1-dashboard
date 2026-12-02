using System.Globalization;
using System.Text.Json;

namespace Dashboard.Health;

/// <summary>What a deployment that is stopped for a person waits for (<c>waitsFor</c> of an entry of the file).</summary>
/// <param name="Kind"><c>sign-off</c>, or <c>guided failure</c> for the question Octopus Deploy asks after a step failed; another word in the file's own.</param>
/// <param name="Title">Octopus Deploy's title of the question; null when the file gives none.</param>
/// <param name="Since">When it was asked; null when the file's time does not parse.</param>
/// <param name="Responsible">
/// Who is responsible: the person who took it, otherwise the teams Octopus Deploy names. Null when the file names
/// nobody (the system could not read the names).
/// </param>
public sealed record DeploymentWait(string Kind, string? Title, DateTimeOffset? Since, string? Responsible)
{
    public const string SignOff = "sign-off";
    public const string GuidedFailure = "guided failure";

    /// <summary>The word of what the deployment waits for: a kind the page knows, or the file's own word.</summary>
    private const string KindWord = "kind";

    /// <summary>The word of the title Octopus Deploy gives the question.</summary>
    private const string TitleWord = "title";

    /// <summary>The word of who is responsible: the person who took it, otherwise the teams Octopus Deploy names.</summary>
    private const string ResponsibleWord = "responsible";

    public bool IsSignOff => string.Equals(Kind, SignOff, StringComparison.OrdinalIgnoreCase);

    public bool IsGuidedFailure => string.Equals(Kind, GuidedFailure, StringComparison.OrdinalIgnoreCase);

    /// <summary>True for a title that says no more than the kind does (<c>Sign-off</c> for a sign-off).</summary>
    public bool TitleIsTheKind => Title is null || string.Equals(Spelled(Title), Spelled(Kind), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// A kind word spelled with a hyphen instead of its space (<c>guided failure</c> / <c>guided-failure</c>,
    /// <c>Sign off</c> / <c>sign-off</c>): the same kind, in the letters the file writes it in.
    /// </summary>
    private static string Spelled(string word) => word.Replace(" ", "-", StringComparison.Ordinal);

    /// <summary>
    /// The kind as a noun: <c>the question after a failed step</c>, <c>the sign-off</c>, else the file's own word.
    /// With <see cref="Asks"/> and <see cref="Line"/>, the one place a kind of wait is put in words.
    /// </summary>
    public string Noun() => IsGuidedFailure ? "the question after a failed step" : IsSignOff ? "the sign-off" : Kind;

    /// <summary>The <see cref="Noun"/>, with Octopus Deploy's title quoted where it says more than the kind does.</summary>
    public string Question() => Title is { } title && !TitleIsTheKind ? $"{Noun()} \"{title}\"" : Noun();

    /// <summary>
    /// The sentence of a deployment that waits: <c>cmdemo2-ui 2.4.43 asks what to do after a failed step in uat</c>
    /// for a guided failure; <c>... waits for a sign-off in uat</c> for anything else, and where the file names no wait.
    /// </summary>
    public static string Asks(DeploymentWait? wait, string what, string where) =>
        wait is { IsGuidedFailure: true }
            ? $"{what} asks what to do after a failed step in {where}"
            : $"{what} waits for a sign-off in {where}";

    /// <summary>
    /// The line of a deployment that waits, on a node: <c>2.4.43 failed a step: ops decides</c>, <c>2.4.43 failed a
    /// step and waits</c>, <c>2.4.43 waits for ops</c>, else <c>2.4.43 waits for a sign-off</c> and the
    /// <paramref name="waited"/> words after it.
    /// </summary>
    public static string Line(DeploymentWait? wait, string release, string waited) =>
        (wait?.IsGuidedFailure ?? false, wait?.Responsible) switch
        {
            (true, { } who) => $"{release} failed a step: {who} decides",
            (true, null) => $"{release} failed a step and waits",
            (false, { } who) => $"{release} waits for {who}",
            _ => $"{release} waits for a sign-off{waited}",
        };

    /// <summary>Null for an entry without the field, or without a kind.</summary>
    internal static DeploymentWait? Read(JsonElement? element) =>
        element is { ValueKind: JsonValueKind.Object } && JsonRead.Text(element, KindWord) is { } kind
            ? new DeploymentWait(
                kind,
                JsonRead.Text(element, TitleWord),
                JsonRead.Time(element, Deployment.SinceWord),
                JsonRead.Text(element, ResponsibleWord))
            : null;
}

/// <summary>The last deployment of a project to an environment that ended (an entry of <c>recent</c>).</summary>
/// <param name="Result"><see cref="DeploymentState.Succeeded"/>, <see cref="DeploymentState.Failed"/> or <see cref="DeploymentState.Canceled"/>; <see cref="DeploymentState.Unknown"/> for another word.</param>
/// <param name="ResultText">The result in the file's own word.</param>
/// <param name="StartedBy">Who started it; null when the file does not say.</param>
/// <param name="Url">The task in Octopus Deploy; null when the file gives no address.</param>
public sealed record RecentDeployment(
    string Project,
    string Environment,
    string Release,
    DeploymentState Result,
    string ResultText,
    DateTimeOffset Finished,
    string? StartedBy,
    Uri? Url)
{
    /// <summary>
    /// The result a recent entry's word means: <see cref="DeploymentState.Succeeded"/>, <see cref="DeploymentState.Failed"/>
    /// or <see cref="DeploymentState.Canceled"/> - the three ways a deployment ends; <see cref="DeploymentState.Unknown"/>
    /// for any other word, a state of a deployment in flight included.
    /// </summary>
    private static DeploymentState ResultOf(DeploymentState meant) =>
        Deployment.Ended(meant) ? meant : DeploymentState.Unknown;

    /// <summary>The word of the result of the deployment, in the file's own word.</summary>
    private const string ResultWord = "result";

    /// <summary>
    /// An entry without a project, an environment, a release or a result is left out, as <see cref="Deployment"/>
    /// leaves one out (<see cref="DeploymentTaskParts.Read"/>); a recent entry is also left out without a time it ended
    /// at, since <see cref="Finished"/> is what the list is ordered by.
    /// </summary>
    internal static RecentDeployment? Read(JsonElement element) =>
        DeploymentTaskParts.Read(element, ResultWord) is { Finished: { } finished } parts
            ? new RecentDeployment(
                parts.Project,
                parts.Environment,
                parts.Release,
                ResultOf(parts.Meant),
                parts.Word,
                finished,
                parts.StartedBy,
                parts.Url)
            : null;
}

/// <summary>A deployment freeze of the Octopus Deploy instance that covers the system (an entry of <c>freezes</c>).</summary>
/// <remarks>
/// The two name lists are the caller's: the record keeps the very references it is handed, copies neither and
/// refuses neither being null. So what it <see cref="Covers"/> follows any change the caller makes to them, and its
/// equality and hash compare them as references, not by the names they hold. <see cref="Read"/> gives every entry
/// two lists of its own that nothing else holds; a caller that shares a list, or changes one after handing it over,
/// takes that on itself.
/// </remarks>
/// <param name="From">
/// When it begins; null when the file's time does not parse. A freeze that <see cref="ComesAt"/> a moment always has a
/// known start, and so does one <see cref="InForceAt"/> a moment unless the file's <c>active</c> decided it: so the
/// words that say a freeze from its start (<see cref="DeploymentActivity"/>) say it only of one that comes, and the
/// record itself never refuses a null.
/// </param>
/// <param name="To">When it ends.</param>
/// <param name="Active">Whether it was in force when the system read it: used only where <paramref name="From"/> is not known.</param>
/// <param name="Environments">The environments it covers, by name: the caller's list itself, never copied.</param>
/// <param name="Projects">The Octopus projects of the system it covers, by name: the caller's list itself, never copied.</param>
public sealed record DeploymentFreeze(
    string Name,
    DateTimeOffset? From,
    DateTimeOffset To,
    bool Active,
    IReadOnlyList<string> Environments,
    IReadOnlyList<string> Projects)
{
    /// <summary>
    /// How far ahead a freeze is named before it begins, by the browser's clock: what the system writes
    /// (<c>write-deployments.ps1 -FreezeHours</c>), so a file that is read late names no more than a fresh one.
    /// </summary>
    public static readonly TimeSpan Ahead = TimeSpan.FromHours(72);

    /// <summary>In force at <paramref name="now"/>, by the browser's clock: begun and not ended.</summary>
    public bool InForceAt(DateTimeOffset now) => now < To && (From is { } from ? from <= now : Active);

    /// <summary>Not begun at <paramref name="now"/>, and beginning within <see cref="Ahead"/>. True only where <see cref="From"/> is known.</summary>
    public bool ComesAt(DateTimeOffset now) => From is { } from && from > now && from - now <= Ahead && now < To;

    /// <summary>
    /// The moment the words say a freeze begins: its <see cref="From"/>, which a freeze that <see cref="ComesAt"/> a
    /// moment always has; a freeze whose start is not known is said to begin no earlier than its <see cref="To"/>.
    /// The record answers it, so no caller has to believe the start is there.
    /// </summary>
    internal DateTimeOffset Beginning => From ?? To;

    /// <summary>True when it covers the environment, and the project when one is asked for.</summary>
    public bool Covers(string environment, string? project = null) =>
        Environments.Contains(environment, StringComparer.OrdinalIgnoreCase)
        && (project is null || Projects.Contains(project, StringComparer.OrdinalIgnoreCase));

    /// <summary>The word of the name the freeze carries.</summary>
    private const string NameWord = "name";

    /// <summary>The word of the moment the freeze begins, when the file gives one.</summary>
    private const string FromWord = "from";

    /// <summary>The word of the moment the freeze ends.</summary>
    private const string ToWord = "to";

    /// <summary>The word of the flag that says the freeze was in force when the file was read.</summary>
    private const string ActiveWord = "active";

    /// <summary>The word of the environments the freeze covers.</summary>
    private const string EnvironmentsWord = "environments";

    /// <summary>The word of the projects the freeze covers.</summary>
    private const string ProjectsWord = "projects";

    /// <summary>An entry without a name or a time it ends at is left out.</summary>
    internal static DeploymentFreeze? Read(JsonElement element) =>
        JsonRead.Text(element, NameWord) is { } name && JsonRead.Time(element, ToWord) is { } to
            ? new DeploymentFreeze(
                name,
                JsonRead.Time(element, FromWord),
                to,
                JsonRead.Flag(element, ActiveWord) ?? false,
                JsonRead.Names(element, EnvironmentsWord),
                JsonRead.Names(element, ProjectsWord))
            : null;
}

/// <summary>
/// One line of what is happening, or just happened, to a deployable in an environment or to the environment: on a
/// node of the runtime view, and under an environment's name.
/// </summary>
/// <param name="Kind">
/// What the line is about, as the word its class and the runtime payload carry: <see cref="ActivityKind"/>. The most
/// urgent kinds come first.
/// </param>
/// <param name="Text">The line: short on a node, in full under an environment's name.</param>
/// <param name="Title">The same in a full sentence, with the times: the tooltip.</param>
/// <param name="Url">The task in Octopus Deploy; null for a freeze, and when the file gives no address.</param>
public sealed record ActivityLine(string Kind, string Text, string Title, Uri? Url = null);

/// <summary>The kinds of an <see cref="ActivityLine"/>, in the order of their urgency.</summary>
public static class ActivityKind
{
    /// <summary>A deployment is stopped for a person: somebody has to act.</summary>
    public const string Waiting = "waiting";

    /// <summary>A deployment is running.</summary>
    public const string Deploying = "deploying";

    /// <summary>A deployment waits its turn.</summary>
    public const string Queued = "queued";

    /// <summary>A deployment freeze is in force.</summary>
    public const string Frozen = "frozen";

    /// <summary>A deployment freeze begins soon.</summary>
    public const string Freeze = "freeze";

    /// <summary>The last deployment that ended succeeded.</summary>
    public const string Deployed = "deployed";

    /// <summary>The last deployment that ended failed.</summary>
    public const string Failed = "failed";

    /// <summary>The last deployment that ended was canceled, or ended in a way the page does not know.</summary>
    public const string Canceled = "canceled";

    public static IReadOnlyList<string> All { get; } = [Waiting, Deploying, Queued, Frozen, Freeze, Deployed, Failed, Canceled];

    /// <summary>The kinds of a deployment in flight: said in the tile's title with the marks already.</summary>
    private static readonly string[] InFlightKinds = [Waiting, Deploying, Queued];

    /// <summary>Whether <paramref name="kind"/> is one of the eight words, letter for letter.</summary>
    internal static bool Knows(string? kind) => kind is not null && All.Contains(kind, StringComparer.Ordinal);

    /// <summary>Whether <paramref name="kind"/> is a deployment in flight: waiting, deploying or queued.</summary>
    internal static bool IsInFlight(string? kind) => kind is not null && InFlightKinds.Contains(kind, StringComparer.Ordinal);

    /// <summary>
    /// The kind of the last deployment that ended, by its result: <see cref="Deployed"/> and <see cref="Failed"/>
    /// for those, and <see cref="Canceled"/> for a canceled one and - the one decision the page makes about it - for
    /// a result it does not know (or a state that is no end), which is drawn as a deployment that did not finish.
    /// </summary>
    internal static string OfResult(DeploymentState result) => result switch
    {
        DeploymentState.Succeeded => Deployed,
        DeploymentState.Failed => Failed,
        DeploymentState.Canceled => Canceled,
        _ => Canceled,
    };
}

/// <summary>
/// What is happening and what just happened, in words, from the system's deployments file
/// (<see cref="DeploymentsReport"/>): what waits for a person and who is responsible, what is deploying or queued, a
/// deployment freeze in force or coming, and the last deployment that ended. Minutes old, as the file is.
/// </summary>
public static class DeploymentActivity
{
    /// <summary>How many lines a node of the runtime view carries, and how many follow the marks under an environment's name.</summary>
    public const int MostLines = 2;

    /// <summary>How many characters a line on a node holds: the tile is 232 px wide and the line has an icon.</summary>
    public const int NodeLength = 36;

    /// <summary>
    /// The lines of one deployable in one environment, the most urgent first and <see cref="MostLines"/> at most: a
    /// deployment that waits for a person, one that is executing, one that is queued, a freeze in force, a freeze
    /// that comes, and the last deployment that ended. They do not name the deployable or the environment: the node
    /// they stand on is both. Empty where the file has nothing about it, and for a file from before the lists
    /// (<see cref="DeploymentsReport.SaysActivity"/>): such a file is drawn as it was, with the dot alone.
    /// </summary>
    /// <param name="subject">The system's slug and the environment the node stands in: the deployable's Octopus project is <c>&lt;slug&gt;-&lt;deployable&gt;</c>.</param>
    public static IReadOnlyList<ActivityLine> OfNode(DeploymentsReport report, DeploymentSubject subject, string deployable, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(zone);
        if (!report.SaysActivity)
        {
            return [];
        }

        var project = subject.ProjectOf(deployable);

        // The order of the lines, said once: what is in flight (a wait first), then the freezes, then the last that ended.
        return OnNode([
            .. MarkLines(report, subject.Environment, project, now),
            .. FreezeLines(report, subject.Environment, project, now, zone),
            .. LastLines(report, subject.Environment, project, now, zone),
        ]);
    }

    /// <summary>The lines in the order they are given, <see cref="MostLines"/> at most, each cut to <see cref="NodeLength"/>.</summary>
    private static List<ActivityLine> OnNode(IEnumerable<ActivityLine> lines) =>
        [.. lines.Take(MostLines).Select(line => line with { Text = Cut(line.Text, NodeLength) })];

    /// <summary>True for an entry of the deployable's own project in its own environment, in any case.</summary>
    private static bool Owns(string project, string environment, string entryProject, string entryEnvironment) =>
        string.Equals(entryProject, project, StringComparison.OrdinalIgnoreCase) && string.Equals(entryEnvironment, environment, StringComparison.OrdinalIgnoreCase);

    /// <summary>The deployments of the project in flight in the environment, the most urgent first (<see cref="DeploymentsReport.Rank"/>).</summary>
    private static IEnumerable<ActivityLine> MarkLines(DeploymentsReport report, string environment, string project, DateTimeOffset now) =>
        report.Deployments
            .Where(deployment => deployment.InFlight && Owns(project, environment, deployment.Project, deployment.Environment))
            .OrderBy(DeploymentsReport.Rank)
            .Select(deployment => InFlight(deployment, now));

    /// <summary>The freezes that cover the project in the environment, briefly: in force first, then by their start.</summary>
    private static IEnumerable<ActivityLine> FreezeLines(DeploymentsReport report, string environment, string project, DateTimeOffset now, TimeZoneInfo zone) =>
        Freezes(report, environment, project, now).Select(freeze => OfFreeze(freeze, now, zone, FreezeText.Brief(freeze, now, zone)));

    /// <summary>The last deployment of the project to the environment that ended, briefly; none when the file names none.</summary>
    private static IEnumerable<ActivityLine> LastLines(DeploymentsReport report, string environment, string project, DateTimeOffset now, TimeZoneInfo zone) =>
        report.Recent.FirstOrDefault(recent => Owns(project, environment, recent.Project, recent.Environment)) is { } last
            ? [Last(last, now, zone, Brief(last, now))]
            : [];

    /// <summary>
    /// What follows the marks under an environment's name, <see cref="MostLines"/> at most: the freeze that covers
    /// the environment (the one in force before the one that comes; the tooltip names every one), and the last
    /// deployment to it that ended, unless a mark already says that one. The lines name the project. Empty where the
    /// file has neither.
    /// </summary>
    /// <param name="subject">The system's slug and the environment the lines follow under.</param>
    /// <param name="marks">The marks shown above the lines (<see cref="DeploymentsReport.Marks"/>).</param>
    public static IReadOnlyList<ActivityLine> OfEnvironment(DeploymentsReport report, DeploymentSubject subject, IReadOnlyList<DeploymentMark> marks, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(marks);
        ArgumentNullException.ThrowIfNull(zone);
        var environment = subject.Environment;
        var lines = new List<ActivityLine>();
        var freezes = Freezes(report, environment, null, now);
        if (freezes.Count > 0)
        {
            var first = freezes[0];
            lines.Add(OfFreeze(first, now, zone, FreezeText.Sentence(first, freezes.Count, now, zone)) with { Title = string.Join('\n', freezes.Select(freeze => FreezeText.Title(freeze, now, zone))) });
        }

        var last = report.Recent.FirstOrDefault(recent => string.Equals(recent.Environment, environment, StringComparison.OrdinalIgnoreCase));
        if (last is not null && !marks.Any(mark => !mark.InFlight && string.Equals(mark.Project, last.Project, StringComparison.OrdinalIgnoreCase) && mark.Release == last.Release))
        {
            lines.Add(Last(last, now, zone, $"{LastLead}{Sentence(last, now)}{By(last.StartedBy, StartedByLead)}"));
        }

        return lines;
    }

    /// <summary>The freezes that cover the environment (and the project, when one is asked for) and are in force or coming: in force first, then by their start.</summary>
    private static List<DeploymentFreeze> Freezes(DeploymentsReport report, string environment, string? project, DateTimeOffset now) =>
        [.. report.Freezes
            .Where(freeze => freeze.Covers(environment, project) && (freeze.InForceAt(now) || freeze.ComesAt(now)))
            .OrderBy(freeze => freeze.InForceAt(now) ? 0 : 1)
            .ThenBy(freeze => freeze.From ?? DateTimeOffset.MinValue)];

    private static ActivityLine InFlight(Deployment deployment, DateTimeOffset now)
    {
        var age = deployment.CountsFrom is { } since ? DeploymentText.Age(now - since) : null;
        var sentence = DeploymentText.Sentence(deployment, now);
        var title = DeploymentText.Detail(deployment, now) is { } detail ? $"{sentence} ({detail})" : sentence;
        switch (deployment.State)
        {
            case DeploymentState.Waiting:
                return OfWait(deployment, now, age, title);

            case DeploymentState.Executing:
                return new ActivityLine(ActivityKind.Deploying, $"{DeployingLead}{deployment.Release}{After(age)}{By(deployment.StartedBy, ByLead)}", title, deployment.Url);

            case DeploymentState.Queued:
                return new ActivityLine(ActivityKind.Queued, $"{deployment.Release}{QueuedTail}{After(age)}", title, deployment.Url);

            default:
                return new ActivityLine(ActivityKind.Queued, $"{deployment.Release}{StateTextLead}{deployment.StateText}", title, deployment.Url);
        }
    }

    /// <summary>
    /// The line of a deployment stopped for a person: what it waits for and who is responsible, with the age of the
    /// question when the file gives one, else the age of the deployment.
    /// </summary>
    private static ActivityLine OfWait(Deployment deployment, DateTimeOffset now, string? age, string title)
    {
        var wait = deployment.WaitsFor;
        var waited = After(wait?.Since is { } asked ? DeploymentText.Age(now - asked) : age);
        return new ActivityLine(ActivityKind.Waiting, DeploymentWait.Line(wait, deployment.Release, waited), title, deployment.Url);
    }

    private static ActivityLine OfFreeze(DeploymentFreeze freeze, DateTimeOffset now, TimeZoneInfo zone, string words) =>
        new(freeze.InForceAt(now) ? ActivityKind.Frozen : ActivityKind.Freeze, words, FreezeText.Title(freeze, now, zone));

    private static ActivityLine Last(RecentDeployment last, DateTimeOffset now, TimeZoneInfo zone, string words) =>
        new(
            ActivityKind.OfResult(last.Result),
            words,
            $"The last deployment of {last.Project} to {last.Environment} that ended: {Sentence(last, now)} ({TimeText.DateAndTime(last.Finished, zone)}){By(last.StartedBy, StartedByLead)}.",
            last.Url);

    /// <summary>
    /// <c>2.4.43 deployed 5 h ago by ai-ops</c>, <c>2.4.43 failed 5 h ago by ai-ops</c>, <c>2.4.43 canceled 5 h ago</c>.
    /// The word is the mark's kind (<see cref="ActivityKind.OfResult"/>); the file's own word for a result the page
    /// does not know.
    /// </summary>
    private static string Brief(RecentDeployment last, DateTimeOffset now)
    {
        var result = Deployment.Ended(last.Result) ? ActivityKind.OfResult(last.Result) : last.ResultText;
        return $"{last.Release} {result} {DeploymentText.Ago(now - last.Finished)}{By(last.StartedBy, BriefByLead)}";
    }

    /// <summary>The lead to who started a deployment, on the last ended deployment's line and its tooltip (<c>, started by ai-ops</c>).</summary>
    private const string StartedByLead = CardParts.PartSeparator + DeploymentText.StartedByWords;

    /// <summary>The lead to who started a deployment, on the line of a deployment that is executing (<c>, by ai-ops</c>).</summary>
    private const string ByLead = CardParts.PartSeparator + "by ";

    /// <summary>The lead to who started a deployment, on a mark's brief words (<c> by ai-ops</c>).</summary>
    private const string BriefByLead = " by ";

    /// <summary>The lead of the last ended deployment's line, under an environment's name (<c>last: demo-ui 2.4.43 reached uat 5 h ago</c>).</summary>
    private const string LastLead = "last: ";

    /// <summary>The lead of the line of a deployment that is executing (<c>deploying 2.4.44</c>).</summary>
    private const string DeployingLead = "deploying ";

    /// <summary>The tail of the line of a deployment that is queued (<c>2.4.44 queued</c>).</summary>
    private const string QueuedTail = " queued";

    /// <summary>The lead before the state word of a deployment in an unknown state (<c>2.4.44: paused</c>).</summary>
    private const string StateTextLead = ": ";

    /// <summary>The lead before the age of a line (<c>, 3 min</c>).</summary>
    private const string AgeLead = CardParts.PartSeparator;

    /// <summary>
    /// Who started a deployment, after the <paramref name="words"/> that lead to the name
    /// (<see cref="StartedByLead"/>, <see cref="ByLead"/>, <see cref="BriefByLead"/>; <c>, started by ai-ops</c>);
    /// nothing when the file does not say.
    /// </summary>
    private static string By(string? startedBy, string words) => startedBy is { } who ? $"{words}{who}" : string.Empty;

    /// <summary>An age after the words of a line (<c>, 3 min</c>); nothing when there is no age to say.</summary>
    private static string After(string? age) => age is null ? string.Empty : $"{AgeLead}{age}";

    /// <summary>The words of a mark that ended, for the last deployment: <c>cmdemo2-ui 2.4.43 reached uat 5 h ago</c>.</summary>
    private static string Sentence(RecentDeployment last, DateTimeOffset now)
    {
        var what = DeploymentText.What(last.Project, last.Release);
        var ago = DeploymentText.Ago(now - last.Finished);
        return DeploymentText.Ended(last.Result, what, last.Environment, $" {ago}")
            ?? $"{what} in {last.Environment}: {last.ResultText}, {ago}";
    }

    /// <summary>
    /// A moment near now, short: the time of day on the same day (<c>19:00</c>), the day of the week within a week
    /// (<c>Sun 19:00</c>), then the date (<c>12 Oct 19:00</c>); in the viewer's time zone.
    /// </summary>
    public static string When(DateTimeOffset time, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var local = TimeZoneInfo.ConvertTime(time, zone);
        var today = TimeZoneInfo.ConvertTime(now, zone);
        var days = Math.Abs((local.Date - today.Date).TotalDays);
        var format = days switch
        {
            < DaysBeforeWeekday => TimeOfDayFormat,
            < DaysBeforeDate => WeekdayFormat,
            _ => DateFormat,
        };
        return local.ToString(format, CultureInfo.InvariantCulture);
    }

    /// <summary>A moment is said by its time of day below this many calendar days away: the same day.</summary>
    private const double DaysBeforeWeekday = 1;

    /// <summary>A moment is said by its day of the week below this many calendar days away (a weekday name still
    /// points to one day), then by its date.</summary>
    private const double DaysBeforeDate = 7;

    /// <summary>The time of day: <c>19:00</c>.</summary>
    private const string TimeOfDayFormat = TimeText.MinuteClockFormat;

    /// <summary>The day of the week and the time: <c>Sun 19:00</c>.</summary>
    private const string WeekdayFormat = $"ddd {TimeText.MinuteClockFormat}";

    /// <summary>The date and the time: <c>12 Oct 19:00</c>.</summary>
    private const string DateFormat = $"d MMM {TimeText.MinuteClockFormat}";

    /// <summary>
    /// The words cut to what a line of a node holds, with an ellipsis; the tooltip has them in full. A
    /// <paramref name="length"/> below 1 is refused: no line holds nothing, and even an ellipsis alone needs one character.
    /// </summary>
    /// <param name="length">How many characters the line holds; at least 1.</param>
    /// <exception cref="ArgumentOutOfRangeException">When <paramref name="length"/> is below 1.</exception>
    public static string Cut(string text, int length)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfLessThan(length, 1);
        return text.Length <= length ? text : Ellipsis.Cut(text, length);
    }
}
