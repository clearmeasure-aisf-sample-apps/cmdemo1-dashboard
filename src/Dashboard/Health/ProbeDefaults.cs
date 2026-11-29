using System.Globalization;
using System.Net;

namespace Dashboard.Health;

/// <summary>
/// The kind of a probe failure: the probe's own wait ended first (<see cref="ProbeFailureKind.Timeout" />) or the
/// browser could not read an answer (<see cref="ProbeFailureKind.NotReadable" />). Shared by the <see cref="ProbeTransport"/>
/// (which sets it when it classifies the send) and the <see cref="NodeProber" /> (which reads it straight from
/// <see cref="ProbeTransport.Outcome.FailureKind" />, never re-parsing the shared clause).
/// </summary>
internal enum ProbeFailureKind
{
    /// <summary>The probe's own wait ended before any answer came.</summary>
    Timeout,
    /// <summary>The browser could not read an answer (network or CORS).</summary>
    NotReadable,
}

/// <summary>
/// The defaults every probe of the dashboard shares: a node's check (<see cref="NodeProber" />), the pinned versions
/// (<see cref="PinnedVersionsReader" />) and the cluster reading (<see cref="Cluster.ClusterReader" />) all wait as long,
/// all say the same words when that wait ends with nothing (<see cref="NoAnswer" />, and in its timeout form
/// <see cref="NoAnswerWithin" />) and the same words when the browser could not read an answer at all (<see cref="NotReadable" />).
/// </summary>
internal static class ProbeDefaults
{
    /// <summary>
    /// The clause a reader reports when its request throws <c>HttpRequestException</c>: a network failure, or an origin
    /// that CORS refuses. The pinned versions and the cluster reading say it, and it is the one that keeps the version
    /// card and the cluster card describing the same failure in the same words.
    /// </summary>
    public const string NotReadable = "the browser could not read an answer (network or CORS)";

    /// <summary>
    /// The words a probe reports when the wait ends with nothing: <c>no answer</c>. Every place that names the silence
    /// of a probe reads them here, so a container-app tile, a web-app tile and the timeout clause
    /// (<see cref="NoAnswerWithin" />) describe the same silence in the same words.
    /// </summary>
    public const string NoAnswer = "no answer";

    /// <summary>
    /// The sentence a node's probe says when the browser could not read an answer at all: a network failure, or
    /// an origin the node refuses.
    /// </summary>
    public const string NodeNotReadable =
        "The browser could not read an answer: the network failed, or the node does not allow this origin (CORS).";

    /// <summary>
    /// The sentence a container app's probe says when the browser got no answer at all: a network failure, or
    /// nothing that answers at the address.
    /// </summary>
    public const string NothingAnswers =
        "The browser got no answer: the network failed, or nothing answers at the address.";

    /// <summary>
    /// The shared probe wait in its whole-second form: ten, the number <see cref="DefaultTimeout" /> is made of. A
    /// caller that cannot hold a <see cref="TimeSpan" /> reads the wait here - the words that say it
    /// (<see cref="NoAnswerWithin" /> says it in whole seconds too, rounded, in the invariant culture) and a browser
    /// call that takes whole seconds, as the traffic button's <see cref="TrafficRun.Values.AnswerWithinSeconds" /> does.
    /// </summary>
    public const int DefaultTimeoutSeconds = 10;

    /// <summary>How long a probe may take to answer before it counts as no answer: <see cref="DefaultTimeoutSeconds" /> seconds.</summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(DefaultTimeoutSeconds);

    /// <summary>
    /// The clause a probe reports when <paramref name="timeout" /> passed with no answer: <c>no answer within 10 s</c>.
    /// The timeout reads in whole seconds, rounded (2.5 s reads "3 s"), formatted in the invariant culture.
    /// </summary>
    public static string NoAnswerWithin(TimeSpan timeout) =>
        string.Create(CultureInfo.InvariantCulture, $"{NoAnswer} within {timeout.TotalSeconds:0} {TimeText.SecondsUnit}");

    /// <summary>
    /// The timeout clause (<see cref="NoAnswerWithin" />) as a sentence of its own, capitalised and full-stopped:
    /// <c>No answer within 10 s.</c> A tile that says the silence as a whole sentence reads it here, so no caller
    /// transforms the shared words.
    /// </summary>
    public static string NoAnswerSentence(TimeSpan timeout)
    {
        var clause = NoAnswerWithin(timeout);
        return $"{char.ToUpperInvariant(clause[0])}{clause[1..]}.";
    }

    /// <summary>
    /// The sentence the runtime reader says when the architecture's repository did not answer in time:
    /// <paramref name="address"/> did not answer in time. The runtime reader reads this here rather than
    /// typing the words inline, so the reader and the holder say the same silence.
    /// </summary>
    public static string DidNotAnswerInTime(Uri address) => $"{address} did not answer in time.";
}
