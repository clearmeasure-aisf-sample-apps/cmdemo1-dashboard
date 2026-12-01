namespace Dashboard.Health;

/// <summary>
/// A deployment in the words of the page. The sentences are the fleet's dashboard's, word for word, so a person
/// reads the same on both walls: they name the project and the environment in full.
/// </summary>
public static class DeploymentText
{
    /// <summary>Where a mark's link goes, for its tooltip.</summary>
    public const string TaskTitle = "The deployment's task in Octopus Deploy" + LinkText.OctopusSuffix;

    /// <summary>An age is said in minutes below this many of them.</summary>
    private const int MinutesBeforeHours = (int)TimeSpan.MinutesPerHour;

    /// <summary>An age is said in hours below this many of them (two days), then in days: <see cref="TimeText" />'s boundary.</summary>
    private const double HoursBeforeDays = TimeText.HoursUntilDays;

    /// <summary>An age is never said as less than a minute.</summary>
    private const int FewestMinutes = 1;

    /// <summary>
    /// <c>deploying cmdemo2-ui 2.4.43 to uat</c>, <c>cmdemo2-ui 2.4.43 is queued for uat</c>, <c>cmdemo2-ui 2.4.43
    /// waits for a sign-off in uat</c>, <c>cmdemo2-ui 2.4.43 reached uat 5 min ago</c> (<c>failed in</c>, <c>was
    /// canceled in</c>); a state the page does not know in the file's own word (<c>cmdemo2-ui 2.4.43 in uat:
    /// paused</c>).
    /// </summary>
    public static string Sentence(Deployment deployment, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(deployment);
        var what = What(deployment.Project, deployment.Release);
        var where = deployment.Environment;
        var ago = deployment.Finished is { } ended ? $"{AgeLead}{Ago(now - ended)}" : string.Empty;
        return deployment.State switch
        {
            DeploymentState.Queued => $"{what}{QueuedForWords}{where}",
            DeploymentState.Executing => $"{DeployingLead}{what}{ToWords}{where}",
            DeploymentState.Waiting => DeploymentWait.Asks(deployment.WaitsFor, what, where),
            _ when Ended(deployment.State, what, where, ago) is { } sentence => sentence,
            _ => $"{what}{InWords}{where}{StateLead}{deployment.StateText}",
        };
    }

    /// <summary>
    /// The <c>project release</c> a deployment names: <c>cmdemo2-ui 2.4.43</c>.
    /// </summary>
    internal static string What(string project, string release) => $"{project} {release}";

    /// <summary>
    /// The sentence of a deployment that has ended: <c>cmdemo2-ui 2.4.43 reached uat 5 min ago</c>, <c>cmdemo2-ui 2.4.43
    /// failed in uat 5 min ago</c>, <c>cmdemo2-ui 2.4.43 was canceled in uat 5 min ago</c>. Null for a state the page
    /// does not know.
    /// </summary>
    internal static string? Ended(DeploymentState state, string what, string where, string ago) => state switch
    {
        DeploymentState.Succeeded => $"{what}{ReachedWords}{where}{ago}",
        DeploymentState.Failed => $"{what}{FailedInWords}{where}{ago}",
        DeploymentState.Canceled => $"{what}{CanceledInWords}{where}{ago}",
        _ => null,
    };

    /// <summary>
    /// <c>5 min</c> under an hour and never less than <c>1 min</c>, <c>5 h</c> under two days, then <c>3 d</c>. The
    /// minute boundaries are the deployment's own; the two-days boundary and the words of a count of whole units
    /// are <see cref="TimeText"/>'s.
    /// </summary>
    public static string Age(TimeSpan span)
    {
        if (span.TotalMinutes < MinutesBeforeHours)
        {
            return TimeText.Whole(Math.Max(FewestMinutes, span.TotalMinutes), TimeText.MinutesUnit);
        }

        return span.TotalHours < HoursBeforeDays
            ? TimeText.Whole(span.TotalHours, TimeText.HoursUnit)
            : TimeText.Whole(span.TotalDays, TimeText.DaysUnit);
    }

    /// <summary>An age that has ended: <c>5 min ago</c>.</summary>
    public static string Ago(TimeSpan span) => TimeText.Before(Age(span));

    /// <summary>An age still running, for a deployment in flight: <c>3 min so far</c>.</summary>
    public static string SoFar(int minutes) => $"{Age(TimeSpan.FromMinutes(minutes))}{SoFarTail}";

    /// <summary>
    /// The sentence, and for a deployment in flight for how long it has been so (<c>deploying cmdemo2-ui 2.4.43 to
    /// uat (3 min so far)</c>): a mark's tooltip. Where the file says more (<see cref="DeploymentMark.Detail"/>), that
    /// follows on a line of its own.
    /// </summary>
    public static string Title(DeploymentMark mark)
    {
        ArgumentNullException.ThrowIfNull(mark);
        var sentence = mark is { InFlight: true, Minutes: { } minutes } ? $"{mark.Sentence}{InFlightOpenParen}{SoFar(minutes)}{InFlightCloseParen}" : mark.Sentence;
        return mark.Detail is { } detail ? $"{sentence}{DetailSeparator}{detail}" : sentence;
    }

    /// <summary>The separator between the titles of a list of marks: one per line.</summary>
    private const char TitleSeparator = '\n';

    /// <summary>
    /// The separator between the sentences of a list of marks: the shared tooltip clause separator,
    /// <see cref="TooltipClauses.ClauseSeparator"/> of <see cref="TooltipClauses"/>, so it cannot drift from the way
    /// every tooltip joins its clauses.
    /// </summary>
    private const string SentenceSeparator = TooltipClauses.ClauseSeparator;

    /// <summary>
    /// The titles of a list of marks, one per line (<see cref="TitleSeparator"/>), for a tooltip of more than one of
    /// them - <c>null</c> when there are none, since a tooltip with no mark says nothing. The list's counterpart of
    /// <see cref="Title(DeploymentMark)"/>.
    /// </summary>
    public static string? Titles(IReadOnlyCollection<DeploymentMark> marks)
    {
        ArgumentNullException.ThrowIfNull(marks);
        return marks.Count == 0 ? null : string.Join(TitleSeparator, marks.Select(Title));
    }

    /// <summary>
    /// The sentences of a list of marks joined with <see cref="SentenceSeparator"/>, the shared tooltip clause
    /// separator - what a screen reader hears of more than one of them - and the empty string when there are none.
    /// </summary>
    public static string Sentences(IReadOnlyCollection<DeploymentMark> marks)
    {
        ArgumentNullException.ThrowIfNull(marks);
        return string.Join(SentenceSeparator, marks.Select(mark => mark.Sentence));
    }

    /// <summary>
    /// The words that lead to who is responsible for a question: <c>the sign-off</c> <c>is with</c> <c>cmdemo2
    /// approvers</c>.
    /// </summary>
    private const string WithWords = " is with ";

    /// <summary>The words that lead to where a deployment is queued: <c>is queued for</c>.</summary>
    private const string QueuedForWords = " is queued for ";

    /// <summary>The lead of a deployment that is executing: <c>deploying</c>.</summary>
    private const string DeployingLead = "deploying ";

    /// <summary>The words that lead to the environment of a deployment: <c>to</c>.</summary>
    private const string ToWords = " to ";

    /// <summary>The words that lead to the environment of a deployment in an unknown state: <c>in</c>.</summary>
    private const string InWords = " in ";

    /// <summary>The lead before the file's own state word: <c>:</c>.</summary>
    private const string StateLead = ": ";

    /// <summary>The space that leads to an age that has ended.</summary>
    private const string AgeLead = " ";

    /// <summary>The words that say a deployment reached its environment: <c>reached</c>.</summary>
    private const string ReachedWords = " reached ";

    /// <summary>The words that say a deployment failed in its environment: <c>failed in</c>.</summary>
    private const string FailedInWords = " failed in ";

    /// <summary>The words that say a deployment was canceled in its environment: <c>was canceled in</c>.</summary>
    private const string CanceledInWords = " was canceled in ";

    /// <summary>The tail of an age still running: <c>so far</c>.</summary>
    private const string SoFarTail = " so far";

    /// <summary>The open parenthesis around an in-flight age: <c> (</c>.</summary>
    private const string InFlightOpenParen = " (";

    /// <summary>The close parenthesis after an in-flight age: <c>)</c>.</summary>
    private const string InFlightCloseParen = ")";

    /// <summary>The separator that puts a mark's detail on its own line: a line break.</summary>
    private const char DetailSeparator = '\n';

    /// <summary>
    /// The words that lead to the age of a question: <c>asked</c> <c>2 h ago</c>.
    /// </summary>
    private const string AskedWords = "asked ";

    /// <summary>
    /// The words that lead to who started a deployment: <c>started by</c> <c>jeffrey</c>.
    /// </summary>
    internal const string StartedByWords = "started by ";

    /// <summary>
    /// What the file says about a deployment beyond its state: <c>the sign-off is with cmdemo2 approvers; asked 2 h
    /// ago; started by jeffrey</c>. A title Octopus Deploy gives the question is quoted when it says more than the
    /// kind does. Null when the file says none of it.
    /// </summary>
    public static string? Detail(Deployment deployment, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(deployment);
        var parts = new List<string>();
        if (deployment is { State: DeploymentState.Waiting, WaitsFor: { } wait })
        {
            if (wait.Responsible is { } responsible)
            {
                parts.Add($"{wait.Question()}{WithWords}{responsible}");
            }
            else if (!wait.TitleIsTheKind)
            {
                parts.Add(wait.Question());
            }

            if (wait.Since is { } asked)
            {
                parts.Add($"{AskedWords}{Ago(now - asked)}");
            }
        }

        if (deployment.StartedBy is { } startedBy)
        {
            parts.Add($"{StartedByWords}{startedBy}");
        }

        return TooltipClauses.Join(parts);
    }

    /// <summary>The shape of a mark's dot that is executing: filled, and pulsing where motion is welcome.</summary>
    public const string ExecutingShape = "executing";

    /// <summary>The shape of a mark's dot that is queued: hollow.</summary>
    public const string QueuedShape = "queued";

    /// <summary>The shape of a mark's dot that is waiting for a person: a dot in a ring.</summary>
    public const string WaitingShape = "waiting";

    /// <summary>
    /// The shape of a mark's dot that ended: small and still; also the shape of a state the page does not know.
    /// </summary>
    public const string EndedShape = "ended";

    /// <summary>
    /// The shape of a mark's dot, as the word its class and the runtime payload carry: <see cref="ExecutingShape"/>,
    /// <see cref="QueuedShape"/>, <see cref="WaitingShape"/> and <see cref="EndedShape"/>.
    /// </summary>
    public static string Shape(DeploymentState state) => state switch
    {
        DeploymentState.Executing => ExecutingShape,
        DeploymentState.Queued => QueuedShape,
        DeploymentState.Waiting => WaitingShape,
        _ => EndedShape,
    };

    /// <summary>What the marks are and how old, for the tooltip of a list of them.</summary>
    public static string Help(DateTimeOffset? generated, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var asOf = generated is { } at ? $", as of {TimeText.DateAndTime(at, zone)}" : string.Empty;
        return $"Not live: what the system itself read from Octopus Deploy{asOf}. A deployment that started shows within about one to six minutes "
            + "and its end as soon, one that is only queued within half an hour; one that ended stays marked for ten minutes.";
    }
}
