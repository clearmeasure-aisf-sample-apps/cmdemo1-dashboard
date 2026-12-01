using System.Text.Json;

namespace Dashboard.Health;

/// <summary>
/// A container app the runtime view draws, as this page probes it: its public address and the health path of its
/// deployable (or <see cref="DefaultHealthPath"/> when none is named). The page asks that path, never the root: a
/// readable healthy answer is Healthy; a 404 (including Azure's deleted-app page) is Not responding; a 5xx is Unhealthy.
/// </summary>
public sealed record ContainerAppTarget(Uri Url, string? HealthPath = null)
{
    /// <summary>The default the page asks when no deployable names one: <see cref="HealthPaths.DefaultHealthPath" />.</summary>
    public const string DefaultHealthPath = HealthPaths.DefaultHealthPath;

    /// <summary>The path a probe asks: the app's health path, or <see cref="DefaultHealthPath"/>. Never the root.</summary>
    /// <remarks>Unlike <see cref="DeployableInfo.PathFor(ProbeKind)"/>, which varies by kind, a container app is
    /// always asked at its health path, so no probe kind takes part.</remarks>
    public string PathFor() => EffectiveHealthPath;

    /// <summary>True: every probe of a container app reads its health endpoint, never the root page.</summary>
    public bool ReadsHealth() => EffectiveHealthPath.Length > 0;

    /// <summary>The health path the page asks: the deployable's, or <see cref="DefaultHealthPath"/>.</summary>
    public string EffectiveHealthPath => HealthPath ?? DefaultHealthPath;

    /// <summary>
    /// One rule decides which app a target is: its address and the path a probe asks. The unnamed path and the default
    /// spelled out are one target, so a diagram that names the default on one node and omits it on another watches one
    /// app with one probe, and the two spellings are interchangeable wherever targets are compared or keyed.
    /// </summary>
    public bool Equals(ContainerAppTarget? other) =>
        other is not null
        && string.Equals(Url.AbsoluteUri, other.Url.AbsoluteUri, StringComparison.Ordinal)
        && string.Equals(EffectiveHealthPath, other.EffectiveHealthPath, StringComparison.Ordinal);

    /// <summary>Follows <see cref="Equals(ContainerAppTarget?)"/>: the address and the path a probe asks.</summary>
    public override int GetHashCode() =>
        HashCode.Combine(StringComparer.Ordinal.GetHashCode(Url.AbsoluteUri), StringComparer.Ordinal.GetHashCode(EffectiveHealthPath));
}

/// <summary>What the runtime view and the page's checks need to know about the container apps it shows.</summary>
/// <param name="Apps">The container apps the page probes while it shows them.</param>
/// <param name="ResourceHealth">True when a box of the diagram shows what Resource Health said of its resources.</param>
public sealed record RuntimeWatch(IReadOnlyList<ContainerAppTarget> Apps, bool ResourceHealth)
{
    public static RuntimeWatch None { get; } = new([], false);
}

public enum ContainerAppState
{
    /// <summary>Not asked yet.</summary>
    Probing,

    /// <summary>No answer yet, within <see cref="ContainerAppProbe.Grace"/> of the first probe: an app that scaled to zero starts.</summary>
    Waking,

    /// <summary>It answered, and the page cannot tell its health: the app does not allow this page's origin (CORS).</summary>
    Responding,

    /// <summary>Its health path answered 2xx with a healthy payload.</summary>
    Healthy,

    /// <summary>Its health path answered another status, or 2xx without a healthy payload.</summary>
    Unhealthy,

    /// <summary>No answer, after the grace or after it had answered; or a 404 (the app is gone or unavailable).</summary>
    NotResponding,
}

/// <summary>One probe of a container app.</summary>
/// <param name="Path">The path it asked.</param>
/// <param name="ReadsHealth">True when that path is the app's health path.</param>
/// <param name="StatusCode">The HTTP status, when the browser could read the answer.</param>
/// <param name="Opaque">
/// True when the app answered and the browser could not read the answer: the app does not allow this page's origin
/// (CORS), so the page asked without reading it.
/// </param>
/// <param name="LatencyMs">Time to the answer.</param>
/// <param name="CheckedAt">When the probe started.</param>
/// <param name="Detail">Why there is no answer.</param>
/// <param name="HealthyPayload">
/// True when the readable body is a healthy health-check answer (plain <c>Healthy</c>, or JSON with
/// <c>status: Healthy</c>).
/// </param>
public sealed record ContainerAppAnswer(
    string Path,
    bool ReadsHealth,
    int? StatusCode,
    bool Opaque,
    int? LatencyMs,
    DateTimeOffset CheckedAt,
    string? Detail = null,
    bool HealthyPayload = false)
{
    private const string PartSeparator = HourlyCheckText.PartSeparator;

    private const string AnsweredWord = "answered";

    /// <summary>The follow-up <see cref="CannotTell" /> gives for an answer from a path that is not a health check.</summary>
    private const string NotHealthCheckSentence = "The page could not classify the answer as a health check.";

    /// <summary>
    /// The rest of <see cref="CannotTell" />'s follow-up for a 404 at the health path, after the
    /// <see cref="HistoryText.Status" /> of <see cref="ContainerAppProbe.NotFound" />.
    /// </summary>
    private const string DownAtHealthPathTail = " at the health path (including Azure's \"Container App - Unavailable\" page for a deleted app) means the app is down, not that it is responding.";

    public bool Answered => StatusCode is not null || Opaque;

    private string Lead(string when) => $"Last probe {when}: {Path}";

    /// <summary>
    /// What the answer heard, next to the badge: <c>HTTP 200 · 85 ms</c>, <c>answered · 85 ms</c>, or for silence
    /// <c>no answer yet</c> while <paramref name="waking"/> and <c>no answer</c> after.
    /// </summary>
    public string SaidShort(bool waking) => this switch
    {
        { StatusCode: { } code, LatencyMs: { } ms } => $"{HistoryText.Status(code)}{PartSeparator}{HistoryText.Milliseconds(ms)}",
        { StatusCode: { } code } => HistoryText.Status(code),
        { Opaque: true, LatencyMs: { } ms } => $"{AnsweredWord}{PartSeparator}{HistoryText.Milliseconds(ms)}",
        { Opaque: true } => AnsweredWord,
        _ when waking => $"{ProbeDefaults.NoAnswer} yet",
        _ => ProbeDefaults.NoAnswer,
    };

    /// <summary>What the answer heard, as the tooltip's sentence about the probe made at <paramref name="when"/>.</summary>
    public string SaidIn(string when) => this switch
    {
        { StatusCode: { } code } => $"{Lead(when)} {AnsweredWord} {HistoryText.Status(code)}.",
        { Opaque: true } => $"{Lead(when)} {AnsweredWord}. The app does not allow this page's origin (CORS), so the page cannot read its answer or its health; it asks without reading the answer.",
        _ => $"{Lead(when)}, {ProbeDefaults.NoAnswer}. {Detail}".TrimEnd(),
    };

    /// <summary>
    /// What the page cannot tell from the answer, or null: an answer from a path that is not a health check, or a
    /// 404 at the health path, which means the app is down rather than responding.
    /// </summary>
    public string? CannotTell() =>
        Answered && !ReadsHealth ? NotHealthCheckSentence
        : StatusCode is ContainerAppProbe.NotFound ? HistoryText.Status(ContainerAppProbe.NotFound) + DownAtHealthPathTail
        : null;
}

/// <summary>A container app's state as the page last saw it.</summary>
/// <param name="Last">The last probe; null before the first.</param>
/// <param name="CorsRefused">True once the app answered without allowing this page's origin.</param>
public sealed record ContainerAppStatus(ContainerAppState State, ContainerAppAnswer? Last = null, bool CorsRefused = false)
{
    public static ContainerAppStatus NotYet { get; } = new(ContainerAppState.Probing);
}

/// <summary>
/// The page's probes of one container app: one every <see cref="Interval"/> while the runtime view shows it, never
/// while no page is open. A probe after <see cref="Asleep"/> without one (the page was hidden, paused or closed) starts
/// a new run: the app may have scaled to zero, and it is <see cref="ContainerAppState.Waking"/> until it answers or
/// <see cref="Grace"/> has passed since the run's first probe.
/// </summary>
public sealed class ContainerAppProbe(ContainerAppTarget target)
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(60);

    public static readonly TimeSpan Grace = TimeSpan.FromSeconds(90);

    /// <summary>The default time a container app waits without a request before it scales to zero.</summary>
    public static readonly TimeSpan Asleep = TimeSpan.FromMinutes(5);

    /// <summary>The first status the probe reads as a success: the 2xx window starts here.</summary>
    private const int FirstSuccess = 200;

    /// <summary>The first status the probe reads as no success: the 2xx window ends just before here.</summary>
    private const int PastSuccess = 300;

    /// <summary>
    /// The status that says the app is gone: a 404 at the health path (Azure's deleted-app page included). Internal,
    /// so the answer's words in <see cref="ContainerAppAnswer.CannotTell" /> read the same rule as
    /// <see cref="GoneAtHealthPath" />.
    /// </summary>
    internal const int NotFound = 404;

    /// <summary>
    /// The word a healthy health-check body says, in plain text or in its JSON <c>status</c>. Internal, so the
    /// badge's word for a healthy app in <see cref="ContainerAppText.Label" /> reads the same word: the app is
    /// healthy exactly when the body says it, so the badge says the word the body said, and the two spell one
    /// word by construction rather than by agreement.
    /// </summary>
    internal const string HealthyWord = "Healthy";

    private DateTimeOffset? _runStartedAt;
    private DateTimeOffset? _lastProbeAt;
    private bool _answeredInRun;

    public ContainerAppTarget Target { get; } = target;

    public ContainerAppStatus Status { get; private set; } = ContainerAppStatus.NotYet;

    /// <summary>
    /// How the next probe asks: <see cref="ContainerAppAskMode.Opaque" /> once the app has refused this page's origin
    /// (<see cref="ContainerAppStatus.CorsRefused" />), otherwise <see cref="ContainerAppAskMode.Readable" />.
    /// </summary>
    public ContainerAppAskMode AskMode => Status.CorsRefused ? ContainerAppAskMode.Opaque : ContainerAppAskMode.Readable;

    /// <summary>True before the first probe.</summary>
    public bool IsNew => _lastProbeAt is null;

    /// <summary>When the probe asks again: the one interval rule (<see cref="IntervalDue" />) with the probe's <see cref="Interval"/>.</summary>
    public bool IsDue(DateTimeOffset now) => IntervalDue.IsDue(_lastProbeAt, now, Interval);

    /// <summary>
    /// True when a probe started at <paramref name="now"/> starts a new run: nothing was probed yet, or the app has
    /// been without a probe for <see cref="Asleep"/>. The one interval rule (<see cref="IntervalDue" />) with the
    /// probe's <see cref="Asleep"/>.
    /// </summary>
    private bool StartsNewRun(DateTimeOffset now) => IntervalDue.IsDue(_lastProbeAt, now, Asleep);

    /// <summary>Marks a probe as started, so the next round does not ask again before the interval.</summary>
    public void Start(DateTimeOffset now)
    {
        if (StartsNewRun(now))
        {
            _runStartedAt = now;
            _answeredInRun = false;
        }

        _lastProbeAt = now;
    }

    public void Record(ContainerAppAnswer answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        _answeredInRun |= answer.Answered;
        Status = new ContainerAppStatus(StateOf(answer), answer, Status.CorsRefused || answer.Opaque);
    }

    /// <summary>
    /// The rules, in the order they are asked; the first that holds names the state. Order matters: a 404 at the
    /// health path is asked before any other status there, or a deleted app would read as merely unhealthy.
    /// </summary>
    private ContainerAppState StateOf(ContainerAppAnswer answer) =>
        HealthyAtHealthPath(answer) ? ContainerAppState.Healthy
        : GoneAtHealthPath(answer) ? ContainerAppState.NotResponding
        : UnhealthyAtHealthPath(answer) ? ContainerAppState.Unhealthy
        : answer.Answered ? ContainerAppState.Responding
        : StillWaking(answer) ? ContainerAppState.Waking
        : ContainerAppState.NotResponding;

    /// <summary>
    /// The 2xx window, the one the probe reads as a success: from <see cref="FirstSuccess" /> up to, not including,
    /// <see cref="PastSuccess" />. Wider than <see cref="HealthClassifier.FromStatusCode(int)" />'s one status: a
    /// node is healthy on 200 alone, a container app on any 2xx with a healthy payload.
    /// Internal, so <see cref="OptionalRead.StatusGated{T}" />, <see cref="PinnedVersionsReader" /> and
    /// <see cref="Dashboard.Runtime.RuntimeLoader.ReadLiveDatabaseAsync(Uri, CancellationToken)" /> read the
    /// same window: the 2xx rule lives here, and the three read it rather than retype it.
    /// </summary>
    internal static bool IsSuccess(int statusCode) => statusCode is >= FirstSuccess and < PastSuccess;

    /// <summary>The health path answered 2xx with a healthy payload.</summary>
    private static bool HealthyAtHealthPath(ContainerAppAnswer answer) =>
        answer is { ReadsHealth: true, HealthyPayload: true, StatusCode: { } code } && IsSuccess(code);

    /// <summary>The health path answered 404: the app is gone or unavailable (Azure's deleted-app page included).</summary>
    private static bool GoneAtHealthPath(ContainerAppAnswer answer) =>
        answer is { ReadsHealth: true, StatusCode: NotFound };

    /// <summary>The health path answered any other status (a 5xx, or a 2xx without a healthy payload).</summary>
    private static bool UnhealthyAtHealthPath(ContainerAppAnswer answer) =>
        answer is { ReadsHealth: true, StatusCode: not null };

    /// <summary>No answer yet in this run, and the run is still inside <see cref="Grace"/> of its first probe.</summary>
    private bool StillWaking(ContainerAppAnswer answer) =>
        !_answeredInRun && answer.CheckedAt - (_runStartedAt ?? answer.CheckedAt) < Grace;

    /// <summary>
    /// True when a 2xx health-check body is healthy: the plain word <c>Healthy</c>, or a JSON object whose
    /// <c>status</c> is <c>Healthy</c>. An HTML error page, an empty body and any other text are not.
    /// </summary>
    public static bool IsHealthyPayload(int statusCode, string? body)
    {
        if (!IsSuccess(statusCode) || string.IsNullOrWhiteSpace(body))
        {
            return false;
        }

        var text = body.Trim();
        if (text.Equals(HealthyWord, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (text[0] != '{')
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(text);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("status", out var status)
                && status.ValueKind == JsonValueKind.String
                && status.GetString() is { } value
                && value.Equals(HealthyWord, StringComparison.OrdinalIgnoreCase);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}

/// <summary>A container app's probe in words: the badge, the facts next to it and the tooltip.</summary>
public static class ContainerAppText
{
    /// <summary>The badge's word for the state the app has not answered yet, and the page has asked it.</summary>
    private const string ProbingWord = "Probing";

    /// <summary>The badge's word for the app that has not answered yet, within the grace of its first probe.</summary>
    private const string WakingWord = "Waking";

    /// <summary>The badge's word for the app that answered without letting the page read the answer.</summary>
    private const string RespondingWord = "Responding";

    /// <summary>The badge's word for the app that is gone or unavailable, or that never answered after the grace.</summary>
    private const string NotRespondingWord = "Not responding";

    /// <summary>The word for a status with no probe at all: nothing has asked the app yet.</summary>
    private const string NotProbedYet = "not probed yet";

    /// <summary>
    /// The badge's word for each state. The healthy arm reads <see cref="ContainerAppProbe.HealthyWord" />: the
    /// app is healthy exactly when the health-check body says the word, so the badge says the word the body said,
    /// and the two stand or fall together; a change to the server's word changes the badge with it. The other
    /// words are the consts beside this switch, so the badge and the sentence about the badge
    /// (<see cref="WakeCost" />) read one word by construction rather than by agreement.
    /// </summary>
    public static string Label(ContainerAppState state) => state switch
    {
        ContainerAppState.Waking => WakingWord,
        ContainerAppState.Responding => RespondingWord,
        ContainerAppState.Healthy => ContainerAppProbe.HealthyWord,
        ContainerAppState.Unhealthy => HealthClassifier.UnhealthyWord,
        ContainerAppState.NotResponding => NotRespondingWord,
        _ => ProbingWord,
    };

    /// <summary>Next to the badge: <c>HTTP 200 · 85 ms</c>, <c>answered · 85 ms</c>, or why there is no answer.</summary>
    public static string Facts(ContainerAppStatus status)
    {
        ArgumentNullException.ThrowIfNull(status);
        return status.Last?.SaidShort(status.State == ContainerAppState.Waking) ?? NotProbedYet;
    }

    /// <summary>
    /// The tooltip: who it is, how often it is asked, what was last heard, what the page cannot tell, and what a
    /// scale-to-zero costs.
    /// </summary>
    public static string Title(string name, ContainerAppTarget target, ContainerAppStatus status, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(status);
        ArgumentNullException.ThrowIfNull(zone);
        string?[] words =
        [
            $"{name} ({target.Url.Host}): {Label(status.State)}.",
            AskedSentence,
            status.Last?.SaidIn(TimeText.Clock(status.Last.CheckedAt, zone)),
            status.Last?.CannotTell(),
            WakeCost(status.State),
        ];
        return string.Join(TooltipClauses.SentenceSeparator, words.OfType<string>());
    }

    /// <summary>
    /// The sentence about the asking: how often the page asks, and that nothing asks from here while no page is
    /// open, so the app can scale to zero.
    /// </summary>
    private const string AskedSentence =
        "This page asks it once a minute while it shows this diagram, and not while it is paused or hidden; nothing asks it from here while no page is open, so it can scale to zero.";

    /// <summary>The grace an app that scaled to zero gets, while it has not answered yet; null once it has.</summary>
    private static string? WakeCost(ContainerAppState state) =>
        state is ContainerAppState.Probing or ContainerAppState.Waking
            ? $"An app that scaled to zero starts on the first request: the page waits up to {ContainerAppProbe.Grace.TotalSeconds:0} seconds for its first answer before it says {NotRespondingWord}."
            : null;
}
