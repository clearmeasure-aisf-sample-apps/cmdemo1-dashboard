namespace Dashboard.Health;

/// <summary>The words and the icon of the events strip: what an event says about where it is, its level and its mark.</summary>
public static class EventText
{
    /// <summary>The word an event of the page itself is said to be at: <c>page</c>.</summary>
    private const string PageWord = "page";

    /// <summary>The separator between the environment and the node of an event's place: the runtime box's one separator,
    /// <see cref="HourlyCheckText.PartSeparator" />, so the event's place never drifts from the box lines.</summary>
    private const string Separator = HourlyCheckText.PartSeparator;

    /// <summary>The tooltip word of a <see cref="EventLevel.Good" /> mark: <c>Good news</c>.</summary>
    private const string GoodWord = "Good news";

    /// <summary>The tooltip word of a <see cref="EventLevel.Warning" /> mark: <c>Worth a look</c>.</summary>
    private const string WarningWord = "Worth a look";

    /// <summary>The tooltip word of a <see cref="EventLevel.Problem" /> mark: <c>A problem</c>.</summary>
    private const string ProblemWord = "A problem";

    /// <summary>The tooltip word of an <see cref="EventLevel.Info" /> mark, and of a level the detectors do not hand out: <c>For information</c>.</summary>
    private const string InformationWord = "For information";

    /// <summary>
    /// Where the event is, in words: both parts joined by a separator, the one that is there on its own, and the
    /// page's own word when an event is of the page itself - the <c>null</c> <see cref="DashboardEvent.Environment" />
    /// and <c>null</c> <see cref="DashboardEvent.Node" /> that the record's contract says mean "no place but the page".
    /// </summary>
    public static string Where(DashboardEvent entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return (entry.Environment, entry.Node) switch
        {
            ({ } environment, { } node) => $"{environment}{Separator}{node}",
            ({ } environment, null) => environment,
            (null, { } node) => node,
            _ => PageWord,
        };
    }

    /// <summary>
    /// The tooltip word of the event's mark: <c>Good news</c>, <c>Worth a look</c>, <c>A problem</c>, and
    /// <c>For information</c> for an <see cref="EventLevel" /> the detectors do not hand out.
    /// </summary>
    public static string LevelWord(EventLevel level) => level switch
    {
        EventLevel.Good => GoodWord,
        EventLevel.Warning => WarningWord,
        EventLevel.Problem => ProblemWord,
        _ => InformationWord,
    };

    /// <summary>
    /// The icon state of the event's mark: <see cref="EventLevel.Good" /> stands on
    /// <see cref="HealthState.Healthy" />, <see cref="EventLevel.Warning" /> on <see cref="HealthState.Unhealthy" />,
    /// <see cref="EventLevel.Problem" /> on <see cref="HealthState.Unreachable" />, and every other level on
    /// <see cref="HealthState.Pending" />.
    /// </summary>
    public static HealthState Icon(EventLevel level) => level switch
    {
        EventLevel.Good => HealthState.Healthy,
        EventLevel.Warning => HealthState.Unhealthy,
        EventLevel.Problem => HealthState.Unreachable,
        _ => HealthState.Pending,
    };
}
