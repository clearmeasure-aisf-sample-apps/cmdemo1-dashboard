using System.Net;

namespace Dashboard.Tests;

/// <summary>
/// The new <c>ProbeTransport.SendAsync</c> send primitive: the raw <see cref="HttpResponseMessage" /> of the one
/// shared no-store GET, handed back unclassified. Two overloads share one private core that builds the same
/// request <see cref="ProbeTransportEdgeCaseTests" />'s <c>NewRequest</c> builds, links the wait to the caller's
/// cancellation, sends, and returns the raw response for the caller to interpret. Both take the same options shape
/// <see cref="ProbeTransportEdgeCaseTests" />'s <c>GetAsync</c> takes: the
/// <see cref="ProbeTransport.ProbeRequest" /> whose <c>Completion</c> says whether the body is read.
/// <list type="bullet">
/// <item>The <em>timed</em> overload,
/// <c>SendAsync(HttpClient, ProbeRequest, TimeProvider, CancellationToken)</c> with a
/// <see cref="ProbeTransport.ProbeRequest" /> that carries a <c>Timeout</c>, links the probe's own wait to the
/// caller's cancellation.</item>
/// <item>The <em>untimed</em> overload, the same
/// <c>SendAsync(HttpClient, ProbeRequest, TimeProvider, CancellationToken)</c> with a
/// <see cref="ProbeTransport.ProbeRequest" /> that has <c>NoWait</c> set, ties the send only to the caller's
/// token - for callers with no probe wait of their own.</item>
/// </list>
/// Neither overload classifies: a probe timeout surfaces as an <see cref="OperationCanceledException" /> the caller
/// distinguishes via <c>caller.IsCancellationRequested</c>; a browser read failure surfaces as the raw
/// <see cref="HttpRequestException" /> (message intact); a caller cancellation throws
/// <see cref="OperationCanceledException" />; a successful answer returns the response with its status code (including
/// 404) intact and the body readable.
/// <para>
/// The <c>ProbeTransport</c> class is internal, and the app declares <c>InternalsVisibleTo</c> for the test
/// assembly, so the tests reach <c>ProbeTransport</c> in <c>Dashboard.Health</c> directly (the way
/// <see cref="ProbeTransportEdgeCaseTests" /> does) and call the <c>SendAsync</c> overloads directly.
/// </para>
/// <para>
/// Every test stands on the shared <see cref="SendFixture" />: a StubHandler HttpClient, the signalling clock,
/// and the caller's token, wired once so a test names the behaviour it wants and the overload it tests, and
/// asserts the raw result - the timed and untimed pairs differ only in which send they call.
/// </para>
/// </summary>
public class ProbeTransportSendAsyncTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly Uri Address = new("https://node.example.net/");

    /// <summary>
    /// The one send fixture every <c>ProbeTransport.SendAsync</c> test stands on: the StubHandler HttpClient, the
    /// signalling clock, and the caller's token where one is named. A test names the behaviour it wants (an answer,
    /// a never-answer, a failure) through one of the factory methods, then calls the one send of the overload it
    /// tests - timed or untimed - and asserts the raw result. The fixture builds the HttpClient, wires the clock
    /// and the token, and holds the send call, so a test says what it asserts and nothing about how the handler,
    /// the clock or the token are constructed. The timed and untimed pairs that used to repeat the fixture shape
    /// across two private send helpers now differ only in which send they call on the one fixture.
    /// </summary>
    private sealed class SendFixture : IDisposable
    {
        private readonly HttpClient _http;

        /// <summary>The signalling clock; the timed overload's wait is linked through it, and a test advances it
        /// to fire the wait or observes timer creation.</summary>
        internal SignallingTimeProvider Time { get; }

        /// <summary>The caller's token: the one the send is tied to (the caller's own cancellation, where named;
        /// <see cref="CancellationToken.None" /> otherwise).</summary>
        private CancellationToken Caller { get; }

        private SendFixture(HttpClient http, SignallingTimeProvider time, CancellationToken caller)
        {
            _http = http;
            Time = time;
            Caller = caller;
        }

        /// <summary>An answered send: the handler returns the <paramref name="status" /> and, where named, the
        /// <paramref name="body" />.</summary>
        internal static SendFixture Answered(HttpStatusCode status, string body = "", CancellationToken caller = default) =>
            new(new HttpClient(new StubHandler(_ => StubHandler.Answer(status, body))), new SignallingTimeProvider(), caller);

        /// <summary>A never-answering send: the handler waits until it is cancelled.</summary>
        internal static SendFixture NeverAnswering(CancellationToken caller = default) =>
            new(new HttpClient(new StubHandler((_, cancellation) => StubHandler.NeverAsync(cancellation))), new SignallingTimeProvider(), caller);

        /// <summary>A failing send: the handler throws the <see cref="HttpRequestException" /> with the
        /// <paramref name="message" /> named.</summary>
        internal static SendFixture Failing(string message) =>
            new(new HttpClient(new StubHandler((_, _) => throw new HttpRequestException(message))), new SignallingTimeProvider(), CancellationToken.None);

        /// <summary>The one send of the timed overload: the wait and the completion option named, the caller's
        /// cancellation linked through the clock.</summary>
        internal Task<HttpResponseMessage> SendTimed(TimeSpan timeout, HttpCompletionOption completion) =>
            ProbeTransport.SendAsync(_http, new ProbeTransport.ProbeRequest(Address, completion, timeout), Time, Caller);

        /// <summary>The one send of the untimed overload: no probe wait, tied to the caller's token only.</summary>
        internal Task<HttpResponseMessage> SendUntimed(HttpCompletionOption completion) =>
            ProbeTransport.SendAsync(_http, new ProbeTransport.ProbeRequest(Address, completion, NoWait: true), null, Caller);

        public void Dispose() => _http.Dispose();
    }

    // ── Timed overload ──────────────────────────────────────────────────────────────────────

    /// <summary>A 200 answer, asked to read the body: the raw response comes back with its status OK and its body
    /// readable, no classification, no exception (timed overload).</summary>
    [Fact]
    public async Task A200AnswerReturnsAResponseWithOkStatusAndAReadableBody()
    {
        using var fixture = SendFixture.Answered(HttpStatusCode.OK, "ok, the node is here");

        var response = await fixture.SendTimed(Timeout, HttpCompletionOption.ResponseContentRead);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("ok, the node is here", await response.Content.ReadAsStringAsync(CancellationToken.None));
    }

    /// <summary>A 404 answer, asked to read the body: the raw response comes back with its status NotFound and no
    /// exception - a status is an answer, whatever it says, and the primitive does not classify it (timed
    /// overload).</summary>
    [Fact]
    public async Task A404AnswerReturnsAResponseWithNotFoundStatusAndNoException()
    {
        using var fixture = SendFixture.Answered(HttpStatusCode.NotFound, "no such file");

        var response = await fixture.SendTimed(Timeout, HttpCompletionOption.ResponseContentRead);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>A non-2xx other than 404 (500), asked to read the body: the raw response comes back with that status
    /// and no exception - the primitive hands back whatever the server said (timed overload).</summary>
    [Fact]
    public async Task A500AnswerReturnsAResponseWithThatStatusAndNoException()
    {
        using var fixture = SendFixture.Answered(HttpStatusCode.InternalServerError, "boom");

        var response = await fixture.SendTimed(Timeout, HttpCompletionOption.ResponseContentRead);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
    }

    /// <summary>A handler that never answers, with the clock advanced past the wait: the call throws
    /// <see cref="OperationCanceledException" /> and the caller token is NOT cancelled - the probe's own wait ended
    /// first, which the caller distinguishes from its own cancellation via <c>caller.IsCancellationRequested</c>
    /// (timed overload).</summary>
    [Fact]
    public async Task ANeverAnsweringHandlerThrowsOperationCanceledWithoutCancellingTheCaller()
    {
        using var caller = new CancellationTokenSource();
        using var fixture = SendFixture.NeverAnswering(caller.Token);

        var task = fixture.SendTimed(Timeout, HttpCompletionOption.ResponseContentRead);
        await fixture.Time.AwaitTimerAndAdvance(Timeout);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.False(caller.IsCancellationRequested);
    }

    /// <summary>A handler that throws <c>HttpRequestException</c>: the call does not swallow it into a
    /// classification - it surfaces the raw <see cref="HttpRequestException" /> with its message intact (timed
    /// overload).</summary>
    [Fact]
    public async Task ABrowserReadFailureSurfacesTheRawHttpRequestExceptionWithItsMessageIntact()
    {
        using var fixture = SendFixture.Failing("the network failed");

        var ex = await Assert.ThrowsAnyAsync<HttpRequestException>(
            () => fixture.SendTimed(Timeout, HttpCompletionOption.ResponseContentRead));

        Assert.Equal("the network failed", ex.Message);
    }

    /// <summary>The caller's own cancellation is the one thing that cancels the caller token: a caller that cancels
    /// gets <see cref="OperationCanceledException" /> and the caller token IS cancelled (timed overload).</summary>
    [Fact]
    public async Task ACallerThatCancelsGetsOperationCanceledAndACancelledCallerToken()
    {
        using var caller = new CancellationTokenSource();
        using var fixture = SendFixture.NeverAnswering(caller.Token);

        var task = fixture.SendTimed(Timeout, HttpCompletionOption.ResponseContentRead);
        await fixture.Time.TimerCreatedAsync();
        caller.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.True(caller.IsCancellationRequested);
    }

    // ── Untimed overload ────────────────────────────────────────────────────────────────────

    /// <summary>A 200 answer: the raw response comes back with its status OK, no probe wait involved, no exception
    /// (untimed overload).</summary>
    [Fact]
    public async Task UntimedA200AnswerReturnsAResponseWithOkStatusAndNoException()
    {
        using var fixture = SendFixture.Answered(HttpStatusCode.OK, "ok");

        var response = await fixture.SendUntimed(HttpCompletionOption.ResponseContentRead);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>A 404 answer: the raw response comes back with its status NotFound, no probe wait involved, no
    /// exception - a status is an answer, whatever it says (untimed overload).</summary>
    [Fact]
    public async Task UntimedA404AnswerReturnsAResponseWithNotFoundStatusAndNoException()
    {
        using var fixture = SendFixture.Answered(HttpStatusCode.NotFound);

        var response = await fixture.SendUntimed(HttpCompletionOption.ResponseContentRead);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>A handler that throws <c>HttpRequestException</c>: the call surfaces the raw
    /// <see cref="HttpRequestException" /> with its message intact (untimed overload).</summary>
    [Fact]
    public async Task UntimedABrowserReadFailureSurfacesTheRawHttpRequestExceptionWithItsMessageIntact()
    {
        using var fixture = SendFixture.Failing("the network failed");

        var ex = await Assert.ThrowsAnyAsync<HttpRequestException>(
            () => fixture.SendUntimed(HttpCompletionOption.ResponseContentRead));

        Assert.Equal("the network failed", ex.Message);
    }

    /// <summary>A caller that cancels gets <see cref="OperationCanceledException" /> (untimed overload): the send is
    /// tied only to the caller's token, so the caller's own cancellation is the one thing that throws.</summary>
    [Fact]
    public async Task UntimedACallerThatCancelsGetsOperationCanceled()
    {
        using var caller = new CancellationTokenSource();
        using var fixture = SendFixture.NeverAnswering(caller.Token);

        var task = fixture.SendUntimed(HttpCompletionOption.ResponseContentRead);
        caller.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }
}
