namespace Dashboard.Health;

/// <summary>
/// How the page says a state of a deployment has not ended: it has not, whatever the file's end says
/// (queued, executing, waiting); it has, whatever the file's end says (succeeded, failed, canceled); or the page
/// answers it by whether the file gives it an end (the state the page does not name).
/// </summary>
internal enum DeploymentFlight
{
    /// <summary>It has not ended, whatever the file's end says.</summary>
    Always,

    /// <summary>It has ended, whatever the file's end says.</summary>
    Never,

    /// <summary>It has not ended while the file gives it no end, and has ended once the file does.</summary>
    ByEnd
}

/// <summary>
/// The kind of sentence the page says of a state of a deployment: the words of the one it is
/// (<c>... is queued for uat</c>, <c>deploying ... to uat</c>, <c>... waits for a sign-off in uat</c>), the words of
/// the one that ended (<c>... reached uat</c>, <c>... failed in uat</c>, <c>... was canceled in uat</c>), or the file's
/// own word for a state the page does not name (<c>... in uat: paused</c>).
/// </summary>
internal enum DeploymentSentenceKind
{
    /// <summary>The words of a deployment waiting behind another task of the environment.</summary>
    Queued,

    /// <summary>The words of a deployment running now.</summary>
    Executing,

    /// <summary>The words of a deployment stopped for a person.</summary>
    Waiting,

    /// <summary>The words of a deployment that ended: succeeded, failed or canceled.</summary>
    Ended,

    /// <summary>The file's own word, for a state the page does not name.</summary>
    FileWord
}

/// <summary>
/// The four answers a state of a deployment carries, said together in one row: whether it has not ended
/// (<see cref="Flight"/>), where it stands among the marks (<see cref="Place"/>), the word of its dot
/// (<see cref="Shape"/>) and the kind of sentence the page says of it (<see cref="Sentence"/>).
/// <para>
/// The one home the page answers all four from: adding a state of Octopus Deploy is one row in <see cref="Of"/>, and
/// every place the page used to answer one of the four on its own now asks this instead. The six named states and the
/// one the page does not name each stand in their own row, and the numbers the page does not name stand in the row of
/// the one it does not name with an end, since a number the page has no word for is a deployment that ended.
/// </para>
/// </summary>
/// <param name="Flight">Whether it has not ended, by <see cref="DeploymentFlight"/>.</param>
/// <param name="Place">
/// Where it stands among the marks (<see cref="MarkPlace"/>), or null for the state the page does not name: its place
/// then depends on its flight, <see cref="MarkPlace.UnknownInFlight"/> while the file gives it no end,
/// <see cref="MarkPlace.UnknownEnded"/> once it does.
/// </param>
/// <param name="Shape">The word of its dot, as its class and the runtime payload carry it.</param>
/// <param name="Sentence">The kind of sentence the page says of it, by <see cref="DeploymentSentenceKind"/>.</param>
internal sealed record DeploymentStateInfo(DeploymentFlight Flight, MarkPlace? Place, string Shape, DeploymentSentenceKind Sentence)
{
    /// <summary>The row for a deployment waiting behind another task of the environment, or for the instance's task limit.</summary>
    public static readonly DeploymentStateInfo Queued =
        new(DeploymentFlight.Always, MarkPlace.Queued, DeploymentText.QueuedShape, DeploymentSentenceKind.Queued);

    /// <summary>The row for a deployment running now.</summary>
    public static readonly DeploymentStateInfo Executing =
        new(DeploymentFlight.Always, MarkPlace.Executing, DeploymentText.ExecutingShape, DeploymentSentenceKind.Executing);

    /// <summary>The row for a deployment stopped for a person: the sign-off, or a question of a guided failure.</summary>
    public static readonly DeploymentStateInfo Waiting =
        new(DeploymentFlight.Always, MarkPlace.Waiting, DeploymentText.WaitingShape, DeploymentSentenceKind.Waiting);

    /// <summary>The row for a deployment that succeeded.</summary>
    public static readonly DeploymentStateInfo Succeeded =
        new(DeploymentFlight.Never, MarkPlace.Succeeded, DeploymentText.EndedShape, DeploymentSentenceKind.Ended);

    /// <summary>The row for a deployment that failed.</summary>
    public static readonly DeploymentStateInfo Failed =
        new(DeploymentFlight.Never, MarkPlace.Failed, DeploymentText.EndedShape, DeploymentSentenceKind.Ended);

    /// <summary>The row for a deployment that was canceled.</summary>
    public static readonly DeploymentStateInfo Canceled =
        new(DeploymentFlight.Never, MarkPlace.Canceled, DeploymentText.EndedShape, DeploymentSentenceKind.Ended);

    /// <summary>
    /// The row for the state the page does not name: its place depends on its flight (in flight while the file gives
    /// it no end, ended once it does), its dot is the dot of what ended, and its sentence is the file's own word.
    /// </summary>
    public static readonly DeploymentStateInfo Unknown =
        new(DeploymentFlight.ByEnd, null, DeploymentText.EndedShape, DeploymentSentenceKind.FileWord);

    /// <summary>
    /// The row for a number the page has no word for: it is a deployment that ended, so it never flies, it stands
    /// where the unknown one ends, its dot is the dot of what ended, and its sentence is the file's own word.
    /// </summary>
    public static readonly DeploymentStateInfo EndedUnknown =
        new(DeploymentFlight.Never, null, DeploymentText.EndedShape, DeploymentSentenceKind.FileWord);

    /// <summary>
    /// The row a state of a deployment stands in: the six named states and the one the page does not name each in their
    /// own row, and a number the page has no word for in the row of the one it does not name with an end.
    /// </summary>
    public static DeploymentStateInfo Of(DeploymentState state) => state switch
    {
        DeploymentState.Queued => Queued,
        DeploymentState.Executing => Executing,
        DeploymentState.Waiting => Waiting,
        DeploymentState.Succeeded => Succeeded,
        DeploymentState.Failed => Failed,
        DeploymentState.Canceled => Canceled,
        DeploymentState.Unknown => Unknown,
        _ => EndedUnknown
    };

    /// <summary>
    /// Whether a state of a deployment has not ended at the <paramref name="finished"/> the file gives it: it has,
    /// whatever the end says, while it is queued, executing or waiting; it has ended, whatever the end says, for the
    /// three that ended and for a number the page has no word for; and for the state the page does not name it answers
    /// by whether the file gives it an end.
    /// </summary>
    public static bool InFlight(DeploymentState state, DateTimeOffset? finished) => Of(state).Flight switch
    {
        DeploymentFlight.Always => true,
        DeploymentFlight.Never => false,
        DeploymentFlight.ByEnd => finished is null,
        _ => false
    };
}
