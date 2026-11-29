using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace Dashboard.Health;

/// <summary>The kind of a probe failure: the probe's own wait ended before any answer came, or the browser could not read an answer.</summary>
internal enum ProbeFailureKind
{
    /// <summary>The probe's own wait ended before any answer came.</summary>
    Timeout,
    /// <summary>The browser could not read an answer (network or CORS).</summary>
    NotReadable,
}

/// <summary>
/// The one shared HTTP send every probe of the dashboard uses: a GET the browser neither answers from its cache nor
/// stores in it (<see cref="NewRequest" />), sent with the probe's own wait linked to the caller's
/// cancellation. The answer comes back as the <see cref="Outcome" />: either an <see cref="Answer" /> - the status
/// code and, where the completion option read the body, the body - or, where no answer was usable, a <see cref="Failure" />
/// in the shared words: the probe's own wait ended first (<see cref="ProbeDefaults.NoAnswerWithin" />) or the browser
/// could not read one (<see cref="ProbeDefaults.NotReadable" />). The caller's own cancellation still throws.
/// </summary>
internal static class ProbeTransport
{
    /// <summary>
    /// The options of one shared send: <see cref="Completion" /> says whether the body is read, and the two
    /// optional courtesies that run beside the send: <see cref="Configure" /> shapes the request the shared send makes
    /// (absent where the plain no-store GET is asked for), and <see cref="OnLinkedToken" /> is handed the wait's linked
    /// token before the send is made, so a parallel read started there is bound to the same wait the send is (run
    /// only by the timed send, which is the one that links the wait). The courtesy it started is the caller's to
    /// await.
    /// </summary>
    internal sealed record ProbeSendOptions(HttpCompletionOption Completion, Action<HttpRequestMessage>? Configure = null, Action<CancellationToken>? OnLinkedToken = null);

    /// <summary>A GET that the browser neither answers from its cache nor stores in it.</summary>
    internal static HttpRequestMessage NewRequest(Uri address)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, address);
        request.SetBrowserRequestCache(BrowserRequestCache.NoStore);
        return request;
    }

    /// <summary>
    /// The shared send: one no-store GET to <paramref name="address" /> with <paramref name="timeout" /> linked to
    /// <paramref name="caller" />: the wait is held on <paramref name="time" />, and <paramref name="options" />
    /// carries the options of the send: <see cref="ProbeSendOptions.Completion" /> says whether the body is read, and
    /// the two optional courtesies that run beside the send: <see cref="ProbeSendOptions.Configure" /> shapes the
    /// request the shared send makes (absent where the plain no-store GET is asked for), and
    /// <see cref="ProbeSendOptions.OnLinkedToken" /> is handed the wait's linked token - the caller's cancellation and
    /// the probe's own wait held on <paramref name="time" /> - before the send is made, so a parallel read started
    /// there is bound to the same wait the send is. Never throws for the wait ending or the browser failing to read
    /// an answer: both come back as a failure outcome in the shared words. Only the caller's own cancellation throws
    /// <see cref="OperationCanceledException" />.
    /// </summary>
    static public async Task<Outcome> GetAsync(
        HttpClient http,
        Uri address,
        TimeSpan timeout,
        TimeProvider time,
        ProbeSendOptions options,
        CancellationToken caller)
    {
        using var linked = LinkTimeout(caller, timeout, time);
        options.OnLinkedToken?.Invoke(linked.Token);
        using var request = NewRequest(address);
        options.Configure?.Invoke(request);
        // The caller's own cancellation still throws: where it is the cancellation, the clause re-throws the caught
        // exception; only the probe's own wait ending comes back as the failure in the shared words.
        return await ReadOutcomeAsync(http, request, options.Completion,
            oce => caller.IsCancellationRequested
                ? throw oce
                : ProbeDefaults.NoAnswerWithin(timeout),
            linked.Token);
    }

    /// <summary>
    /// The shared send with the raw answer: unlike <see cref="GetAsync" /> (which classifies into the
    /// <see cref="Outcome" />), this hands the caller the raw <see cref="HttpResponseMessage" /> and the raw
    /// exceptions to interpret, so a caller needing a 404-versus-other split or the raw
    /// <see cref="HttpRequestException" /> reason can still share exactly one no-store construction and
    /// timeout-linking. The wait is held on <paramref name="time" /> and linked to <paramref name="caller" />;
    /// <paramref name="options" /> carries the send's shape: <see cref="ProbeSendOptions.Completion" /> says
    /// whether the body is read, <see cref="ProbeSendOptions.Configure" /> shapes the request the send makes,
    /// and <see cref="ProbeSendOptions.OnLinkedToken" /> is handed the wait's linked token before the send is
    /// made, so a parallel read started there is bound to the same wait the send is. Both the wait ending
    /// (<see cref="OperationCanceledException" />) and the browser failing to read an answer
    /// (<see cref="HttpRequestException" />) propagate to the caller, as does the caller's own cancellation.
    /// </summary>
    static public async Task<HttpResponseMessage> SendAsync(
        HttpClient http,
        Uri address,
        TimeSpan timeout,
        TimeProvider time,
        ProbeSendOptions options,
        CancellationToken caller)
    {
        using var linked = LinkTimeout(caller, timeout, time);
        options.OnLinkedToken?.Invoke(linked.Token);
        return await SendCoreAsync(http, address, options.Completion, options.Configure, linked.Token);
    }

    /// <summary>
    /// The shared send with the classified answer and no probe wait: unlike <see cref="SendAsync" /> (which hands the
    /// caller the raw <see cref="HttpResponseMessage" /> and the raw exceptions to interpret), this classifies the
    /// answer into the <see cref="Outcome" /> - the status and, where the completion option read the body, the body -
    /// or, where no answer was usable, the shared word for why (<see cref="ProbeDefaults.NoAnswer" /> or
    /// <see cref="ProbeDefaults.NotReadable" />). It creates no <see cref="CancellationTokenSource" /> and takes no
    /// <see cref="TimeProvider" />: the <paramref name="caller" /> token already carries the probe's wait - it is the
    /// probe's linked token - so creating a second <see cref="TimeProvider" /> wait would add a second timeout to the
    /// same node. No cancellation throws, whatever it is - the wait's or the caller's: it comes back as the shared no-
    /// answer word, and a browser that cannot read an answer comes back as the shared not-readable word.
    /// </summary>
    static public async Task<Outcome> GetAsync(
        HttpClient http,
        Uri address,
        HttpCompletionOption completion,
        CancellationToken caller)
    {
        using var request = NewRequest(address);
        return await ReadOutcomeAsync(http, request, completion, _ => ProbeDefaults.NoAnswer, caller);
    }

    /// <summary>
    /// The shared send with the raw answer and no probe wait: unlike <see cref="GetAsync" /> (which classifies into
    /// the <see cref="Outcome" />), this hands the caller the raw <see cref="HttpResponseMessage" /> and the raw
    /// exceptions to interpret, so a caller needing a 404-versus-other split or the raw
    /// <see cref="HttpRequestException" /> reason can still share exactly one no-store construction. The
    /// <paramref name="options" /> carries the send's shape: <see cref="ProbeSendOptions.Completion" /> says
    /// whether the body is read, and <see cref="ProbeSendOptions.Configure" /> shapes the request; the send makes
    /// no probe wait, so <see cref="ProbeSendOptions.OnLinkedToken" /> is not run. The
    /// <paramref name="caller" />'s own cancellation propagates, as do the wait ending
    /// (<see cref="OperationCanceledException" />) and the browser failing to read an answer
    /// (<see cref="HttpRequestException" />).
    /// </summary>
    static public Task<HttpResponseMessage> SendAsync(
        HttpClient http,
        Uri address,
        ProbeSendOptions options,
        CancellationToken caller)
        => SendCoreAsync(http, address, options.Completion, options.Configure, caller);

    /// <summary>
    /// The one no-store construction the shared sends make: builds the no-store GET
    /// (<see cref="NewRequest" />), runs <paramref name="configure" /> where one was given, and sends it with
    /// <paramref name="token" />, handing the caller the raw
    /// <see cref="HttpResponseMessage" /> and letting the raw exceptions (<see cref="OperationCanceledException" />,
    /// <see cref="HttpRequestException" />) propagate.
    /// </summary>
    static async Task<HttpResponseMessage> SendCoreAsync(
        HttpClient http,
        Uri address,
        HttpCompletionOption completion,
        Action<HttpRequestMessage>? configure,
        CancellationToken token)
    {
        using var request = NewRequest(address);
        configure?.Invoke(request);
        return await http.SendAsync(request, completion, token);
    }

    /// <summary>
    /// The one send-and-classify the shared sends make: sends <paramref name="request" /> with <paramref name="token" />,
    /// reads the status and, where the completion option asked for it, the body, and hands back the
    /// <see cref="Outcome" /> - an <see cref="Answer" />, or, where no answer was usable, a failure in the shared
    /// words: <paramref name="noAnswerClause" /> where <see cref="OperationCanceledException" /> came, and
    /// <see cref="ProbeDefaults.NotReadable" /> where the browser could not read an answer
    /// (<see cref="HttpRequestException" />).
    /// </summary>
    static async Task<Outcome> ReadOutcomeAsync(
        HttpClient http,
        HttpRequestMessage request,
        HttpCompletionOption completion,
        Func<OperationCanceledException, string> noAnswerClause,
        CancellationToken token)
    {
        try
        {
            using var response = await http.SendAsync(request, completion, token);
            var status = (int)response.StatusCode;
            var body = completion == HttpCompletionOption.ResponseContentRead
                ? await response.Content.ReadAsStringAsync(token)
                : null;
            return Outcome.Answer(status, body);
        }
        catch (OperationCanceledException oce)
        {
            return Outcome.OfFailure(ProbeFailureKind.Timeout, noAnswerClause(oce));
        }
        catch (HttpRequestException)
        {
            return Outcome.OfFailure(ProbeFailureKind.NotReadable, ProbeDefaults.NotReadable);
        }
    }

    /// <summary>
    /// The one linked wait both timed sends use: the caller's cancellation linked to the probe's own wait held on the
    /// given <see cref="TimeProvider" />. Disposing the returned wait disposes both the linked source and the wait's
    /// own <see cref="CancellationTokenSource" /> (and its timer), whether the wait fired or the caller just moved
    /// on; the returned wait is disposed by its own <c>using</c>.
    /// </summary>
#pragma warning disable CA1068 // The shared waits take the caller's token first, so the helper keeps the same order.
    private static LinkedWait LinkTimeout(CancellationToken caller, TimeSpan timeout, TimeProvider time)
    {
        var timeoutCts = new CancellationTokenSource(timeout, time);
        var linked = CancellationTokenSource.CreateLinkedTokenSource(caller, timeoutCts.Token);
        return new LinkedWait(linked, timeoutCts);
    }
#pragma warning restore CA1068

    /// <summary>The paired linked source and wait's own <see cref="CancellationTokenSource" /> both disposed together,
    /// so the wait's timer is released whether its token fired or the caller just moved on.</summary>
    private sealed class LinkedWait : IDisposable
    {
        private readonly CancellationTokenSource linked;
        private readonly CancellationTokenSource timeout;

        internal LinkedWait(CancellationTokenSource linked, CancellationTokenSource timeout)
        {
            this.linked = linked;
            this.timeout = timeout;
        }

        /// <summary>The linked token - the caller's cancellation and the probe's own wait held on the
        /// <see cref="TimeProvider" />.</summary>
        internal CancellationToken Token => linked.Token;

        /// <summary>Disposes the linked source and the wait's own <see cref="CancellationTokenSource" />.</summary>
        public void Dispose()
        {
            linked.Dispose();
            timeout.Dispose();
        }
    }

    /// <summary>
    /// The answer of one shared send, as a record hierarchy: either <see cref="AnswerOutcome" /> - a non-null
    /// <see cref="Status" /> and, where the completion option read it, the <see cref="Body" /> - or
    /// <see cref="FailureOutcome" /> - the shared <see cref="Failure" /> clause saying why no answer was usable.
    /// The two shapes are mutually exclusive: the outcome is one or the other, never both, never neither.
    /// The four exposed read-only properties (<see cref="Status" />, <see cref="Body" />, <see cref="Failure" />, <see cref="FailureKind" />)
    /// are the same names the callers and the reflection-based tests read, and each concrete record sets only the
    /// properties of its own shape, so the impossible combinations are unconstructible.
    /// </summary>
    internal abstract record Outcome
    {
        /// <summary>The status of the answer (absent where the outcome is a failure).</summary>
        public virtual int? Status => null;

        /// <summary>The body read where the completion option asked for it (absent where not read, or where the outcome is a failure).</summary>
        public virtual string? Body => null;

        /// <summary>The clause saying why no answer was usable (absent where an answer came).</summary>
        public virtual string? Failure => null;

        /// <summary>The kind of the failure (<see cref="ProbeFailureKind.Timeout" /> or <see cref="ProbeFailureKind.NotReadable" />), absent where an answer came.</summary>
        public virtual ProbeFailureKind? FailureKind => null;

        /// <summary>
        /// The answer shape: a non-null <paramref name="status" /> and an optional <paramref name="body" />
        /// (absent where the completion option did not read one). No failure.
        /// </summary>
        internal static Outcome Answer(int status, string? body) => new AnswerOutcome(status, body);

        /// <summary>
        /// The failure shape: the <paramref name="kind" /> and the shared <paramref name="clause" /> saying why no answer was
        /// usable - the probe's own wait ended first or the browser could not read one. No status, no body.
        /// </summary>
        internal static Outcome OfFailure(ProbeFailureKind kind, string clause) => new FailureOutcome(kind, clause);

        /// <summary>
        /// The answer shape of the <see cref="Outcome" /> hierarchy: the non-null <paramref name="status" /> and, where
        /// the completion option read it, the <paramref name="body" />. No failure.
        /// </summary>
        internal sealed record AnswerOutcome(int status, string? body) : Outcome
        {
            public override int? Status => status;

            public override string? Body => body;
        }

        /// <summary>
        /// The failure shape of the <see cref="Outcome" /> hierarchy: the shared <paramref name="clause" /> saying why no
        /// answer was usable - the probe's own wait ended first or the browser could not read one. No status, no body.
        /// </summary>
        internal sealed record FailureOutcome(ProbeFailureKind kind, string clause) : Outcome
        {
            public override string? Failure => clause;

            public override ProbeFailureKind? FailureKind => kind;
        }

    }
}
