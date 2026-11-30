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
    /// The one value object a probe send is described by: the <see cref="Address" /> the probe reads, the probe's own
    /// wait (<see cref="Timeout" />, absent where <see cref="NoWait" />), whether the body is read
    /// (<see cref="Completion" />), and the two optional courtesies: <see cref="Configure" /> shapes the request the
    /// shared send makes (absent where the plain no-store GET is asked for), and <see cref="OnLinkedToken" /> is
    /// handed the wait's linked token before the send is made, so a parallel read started there is bound to the same
    /// wait the send is (run only by the timed send, which is the one that links the wait). The courtesy it started
    /// is the caller's to await.
    /// </summary>
    internal sealed record ProbeRequest(Uri Address, HttpCompletionOption Completion = HttpCompletionOption.ResponseHeadersRead, TimeSpan? Timeout = null, Action<HttpRequestMessage>? Configure = null, Action<CancellationToken>? OnLinkedToken = null, bool NoWait = false);

    /// <summary>
    /// The one entry point that classifies the shared send: sends the no-store GET described by
    /// <paramref name="request" /> and hands back the <see cref="Outcome" />. Where <see cref="ProbeRequest.NoWait" />
    /// is true it creates no <see cref="CancellationTokenSource" />, takes no probe wait, and returns the shared
    /// no-answer word (<see cref="ProbeDefaults.NoAnswer" />) for any <see cref="OperationCanceledException" /> (the
    /// caller's included); otherwise it links the probe's own wait (<see cref="ProbeRequest.Timeout" />, required) to
    /// <paramref name="caller" /> on <paramref name="time" />, invokes <see cref="ProbeRequest.OnLinkedToken" /> with
    /// the linked token, re-throws the caller's own cancellation, and uses
    /// <see cref="ProbeDefaults.NoAnswerWithin" /> for the probe's own wait ending.
    /// </summary>
    static public async Task<Outcome> GetAsync(HttpClient http, ProbeRequest request, TimeProvider? time, CancellationToken caller)
    {
        var wait = PrepareWait(request, time, caller);
        using var _ = wait.Disposal;
        using var requestMessage = BuildRequest(request.Address, request.Configure);
        return await ReadOutcomeAsync(http, requestMessage, request.Completion,
            request.NoWait
                ? _ => ProbeDefaults.NoAnswer
                : oce => caller.IsCancellationRequested
                    ? throw oce
                    : ProbeDefaults.NoAnswerWithin(wait.Timeout!.Value),
            wait.Token);
    }

    /// <summary>
    /// The one entry point that hands the raw answer: sends the no-store GET described by
    /// <paramref name="request" /> and hands the caller the raw <see cref="HttpResponseMessage" /> and the raw
    /// exceptions to interpret. Where <see cref="ProbeRequest.NoWait" /> is true it delegates to the shared send with
    /// the <paramref name="caller" /> token (raw exceptions propagate); otherwise it links the probe's own wait
    /// (<see cref="ProbeRequest.Timeout" />, required) to <paramref name="caller" /> on <paramref name="time" />, invokes
    /// <see cref="ProbeRequest.OnLinkedToken" /> with the linked token, and delegates to the shared send with the
    /// linked token.
    /// </summary>
    static public async Task<HttpResponseMessage> SendAsync(HttpClient http, ProbeRequest request, TimeProvider? time, CancellationToken caller)
    {
        var wait = PrepareWait(request, time, caller);
        using var _ = wait.Disposal;
        return await SendCoreAsync(http, request.Address, request.Completion, request.Configure, wait.Token);
    }

    /// <summary>
    /// The impossible-combination guard of the wait: a no-wait send takes no probe wait, so a <see cref="ProbeRequest.Timeout" />
    /// set with <see cref="ProbeRequest.NoWait" /> is a contradiction and is thrown at the entry point rather than
    /// silently ignored.
    /// </summary>
    private static void ValidateWait(ProbeRequest request)
    {
        if (request is { NoWait: true, Timeout: not null })
            throw new ArgumentException("A no-wait probe takes no timeout.", nameof(request));
    }

    /// <summary>
    /// The one wait preamble both sends share: validates the wait (<see cref="ValidateWait" />) and, where the send is
    /// a <see cref="ProbeRequest.NoWait" /> one, hands back the <paramref name="caller" />'s own token with no timeout
    /// and no disposal; otherwise resolves the probe's own wait (<see cref="ProbeRequest.Timeout" />, required) and the
    /// <see cref="TimeProvider" /> (required), links the wait to <paramref name="caller" /> on it via
    /// <see cref="LinkTimeout" />, invokes <see cref="ProbeRequest.OnLinkedToken" /> with the linked token, and hands
    /// back the linked token, the resolved timeout, and the <see cref="LinkedWait" /> for the caller's own <c>using</c>.
    /// </summary>
    private static PreparedWait PrepareWait(ProbeRequest request, TimeProvider? time, CancellationToken caller)
    {
        ValidateWait(request);
        if (request.NoWait)
            return new PreparedWait(caller, null, null);

        var timeout = request.Timeout ?? throw new ArgumentException("A timed probe needs a timeout.", nameof(request));
        var timeProvider = time ?? throw new ArgumentNullException(nameof(time), "A timed probe needs a TimeProvider.");
        var linked = LinkTimeout(timeout, timeProvider, caller);
        request.OnLinkedToken?.Invoke(linked.Token);
        return new PreparedWait(linked.Token, timeout, linked);
    }

    /// <summary>The resolved wait of one send: the <see cref="Token" /> to send with (the caller's own for a no-wait
    /// send, the linked token for a timed one), the resolved <see cref="Timeout" /> (absent for a no-wait send), and
    /// the <see cref="Disposal" /> the caller owns (absent for a no-wait send).</summary>
#pragma warning disable CA1068 // The wait's token is the identity of the result and leads it; the analyzer wants it last.
    private sealed record PreparedWait(CancellationToken Token, TimeSpan? Timeout, IDisposable? Disposal);
#pragma warning restore CA1068

    /// <summary>A GET that the browser neither answers from its cache nor stores in it.</summary>
    internal static HttpRequestMessage NewRequest(Uri address)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, address);
        request.SetBrowserRequestCache(BrowserRequestCache.NoStore);
        return request;
    }

    /// <summary>
    /// The one no-store request the shared sends build: the no-store GET (<see cref="NewRequest" />), shaped by
    /// <paramref name="configure" /> where one was given.
    /// </summary>
    internal static HttpRequestMessage BuildRequest(Uri address, Action<HttpRequestMessage>? configure)
    {
        var request = NewRequest(address);
        configure?.Invoke(request);
        return request;
    }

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
        using var request = BuildRequest(address, configure);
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
    private static LinkedWait LinkTimeout(TimeSpan timeout, TimeProvider time, CancellationToken caller)
    {
        var timeoutCts = new CancellationTokenSource(timeout, time);
        var linked = CancellationTokenSource.CreateLinkedTokenSource(caller, timeoutCts.Token);
        return new LinkedWait(linked, timeoutCts);
    }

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
