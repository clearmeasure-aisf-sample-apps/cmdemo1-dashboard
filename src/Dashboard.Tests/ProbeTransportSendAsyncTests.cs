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
/// <c>SendAsync(HttpClient, Uri, TimeSpan, TimeProvider, ProbeRequest, CancellationToken)</c>, links the
/// probe's own wait to the caller's cancellation.</item>
/// <item>The <em>untimed</em> overload,
/// <c>SendAsync(HttpClient, Uri, ProbeRequest, CancellationToken)</c>, ties the send only to the caller's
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
/// The timed and untimed pairs share one <see cref="SendFixture" /> builder: it produces the stub handler, the
/// probe request (with or without a wait), the time provider (real or null), and the caller token. Each test
/// method then names the one part it moves - the handler's answer, the wait linkage, the cancellation - and
/// asserts the response or exception it expects, keeping every assertion and wait span of the original.
/// </para>
/// </summary>
public class ProbeTransportSendAsyncTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly Uri Address = new("https://node.example.net/");

    /// <summary>
    /// The one fixture shape every send test stands on: the <see cref="StubHandler" /> wired into an
    /// <see cref="HttpClient" />, the <see cref="ProbeTransport.ProbeRequest" /> (timed or untimed), the
    /// <see cref="TimeProvider" /> (real or null for the untimed overload), and the caller's
    /// <see cref="CancellationTokenSource" />. The timed pair sets <c>timeout</c> and a real
    /// <c>time</c>; the untimed pair sets <c>NoWait: true</c> and a null time provider. The handler
    /// answer and the caller token are what the test moves.
    /// </summary>
    private sealed class SendFixture : IDisposable
    {
        private readonly HttpClient _http;

        /// <summary>Creates the fixture with the handler answer, the timed/untimed shape, the time provider and the caller.</summary>
        public SendFixture(
            Func<HttpRequestMessage, HttpResponseMessage> respond,
            bool timed,
            TimeProvider? time,
            CancellationTokenSource? caller)
            : this((request, _) => Task.FromResult(respond(request)), timed, time, caller)
        {
        }

        /// <summary>Creates the fixture with an async handler answer, the timed/untimed shape, the time provider and the caller.</summary>
        public SendFixture(
            Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond,
            bool timed,
            TimeProvider? time,
            CancellationTokenSource? caller)
        {
            _http = new HttpClient(new StubHandler(respond));
            Request = timed
                ? new ProbeTransport.ProbeRequest(Address, HttpCompletionOption.ResponseContentRead, Timeout)
                : new ProbeTransport.ProbeRequest(Address, HttpCompletionOption.ResponseContentRead, NoWait: true);
            Time = time;
            Caller = caller?.Token ?? CancellationToken.None;
        }

        /// <summary>The probe request: timed with the 5-second wait, or untimed with <c>NoWait</c>.</summary>
        private ProbeTransport.ProbeRequest Request { get; }

        /// <summary>The time provider the send links its wait to (real for timed, null for untimed).</summary>
        private TimeProvider? Time { get; }

        /// <summary>The caller's cancellation token (or <see cref="CancellationToken.None" />).</summary>
        private CancellationToken Caller { get; }

        /// <summary>Sends the request through <see cref="ProbeTransport.SendAsync" /> with this fixture's parts.</summary>
        public Task<HttpResponseMessage> Send() =>
            ProbeTransport.SendAsync(_http, Request, Time, Caller);

        public void Dispose() => _http.Dispose();
    }

    // ── Timed overload ──────────────────────────────────────────────────────────────────────

    /// <summary>A 200 answer, asked to read the body: the raw response comes back with its status OK and its body
    /// readable, no classification, no exception (timed overload).</summary>
    [Fact]
    public async Task A200AnswerReturnsAResponseWithOkStatusAndAReadableBody()
    {
        using var fixture = new SendFixture(
            _ => StubHandler.Answer(HttpStatusCode.OK, "ok, the node is here"),
            timed: true,
            time: new SignallingTimeProvider(),
            caller: null);

        var response = await fixture.Send();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("ok, the node is here", await response.Content.ReadAsStringAsync(CancellationToken.None));
    }

    /// <summary>A 404 answer, asked to read the body: the raw response comes back with its status NotFound and no
    /// exception - a status is an answer, whatever it says, and the primitive does not classify it (timed
    /// overload).</summary>
    [Fact]
    public async Task A404AnswerReturnsAResponseWithNotFoundStatusAndNoException()
    {
        using var fixture = new SendFixture(
            _ => StubHandler.Answer(HttpStatusCode.NotFound, "no such file"),
            timed: true,
            time: new SignallingTimeProvider(),
            caller: null);

        var response = await fixture.Send();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>A non-2xx other than 404 (500), asked to read the body: the raw response comes back with that status
    /// and no exception - the primitive hands back whatever the server said (timed overload).</summary>
    [Fact]
    public async Task A500AnswerReturnsAResponseWithThatStatusAndNoException()
    {
        using var fixture = new SendFixture(
            _ => StubHandler.Answer(HttpStatusCode.InternalServerError, "boom"),
            timed: true,
            time: new SignallingTimeProvider(),
            caller: null);

        var response = await fixture.Send();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
    }

    /// <summary>A handler that never answers, with the clock advanced past the wait: the call throws
    /// <see cref="OperationCanceledException" /> and the caller token is NOT cancelled - the probe's own wait ended
    /// first, which the caller distinguishes from its own cancellation via <c>caller.IsCancellationRequested</c>
    /// (timed overload).</summary>
    [Fact]
    public async Task ANeverAnsweringHandlerThrowsOperationCanceledWithoutCancellingTheCaller()
    {
        var time = new SignallingTimeProvider();
        var caller = new CancellationTokenSource();
        using var fixture = new SendFixture(
            (_, cancellation) => StubHandler.NeverAsync(cancellation),
            timed: true,
            time: time,
            caller: caller);

        var task = fixture.Send();
        await time.AwaitTimerAndAdvance(Timeout);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.False(caller.IsCancellationRequested);
        caller.Dispose();
    }

    /// <summary>A handler that throws <c>HttpRequestException</c>: the call does not swallow it into a
    /// classification - it surfaces the raw <see cref="HttpRequestException" /> with its message intact (timed
    /// overload).</summary>
    [Fact]
    public async Task ABrowserReadFailureSurfacesTheRawHttpRequestExceptionWithItsMessageIntact()
    {
        using var fixture = new SendFixture(
            (_, _) => throw new HttpRequestException("the network failed"),
            timed: true,
            time: new SignallingTimeProvider(),
            caller: null);

        var ex = await Assert.ThrowsAnyAsync<HttpRequestException>(fixture.Send);

        Assert.Equal("the network failed", ex.Message);
    }

    /// <summary>The caller's own cancellation is the one thing that cancels the caller token: a caller that cancels
    /// gets <see cref="OperationCanceledException" /> and the caller token IS cancelled (timed overload).</summary>
    [Fact]
    public async Task ACallerThatCancelsGetsOperationCanceledAndACancelledCallerToken()
    {
        var time = new SignallingTimeProvider();
        var caller = new CancellationTokenSource();
        using var fixture = new SendFixture(
            (_, cancellation) => StubHandler.NeverAsync(cancellation),
            timed: true,
            time: time,
            caller: caller);

        var task = fixture.Send();
        await time.TimerCreatedAsync();
        caller.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.True(caller.IsCancellationRequested);
        caller.Dispose();
    }

    // ── Untimed overload ────────────────────────────────────────────────────────────────────

    /// <summary>A 200 answer: the raw response comes back with its status OK, no probe wait involved, no exception
    /// (untimed overload).</summary>
    [Fact]
    public async Task UntimedA200AnswerReturnsAResponseWithOkStatusAndNoException()
    {
        using var fixture = new SendFixture(
            _ => StubHandler.Answer(HttpStatusCode.OK, "ok"),
            timed: false,
            time: null,
            caller: null);

        var response = await fixture.Send();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>A 404 answer: the raw response comes back with its status NotFound, no probe wait involved, no
    /// exception - a status is an answer, whatever it says (untimed overload).</summary>
    [Fact]
    public async Task UntimedA404AnswerReturnsAResponseWithNotFoundStatusAndNoException()
    {
        using var fixture = new SendFixture(
            _ => StubHandler.Answer(HttpStatusCode.NotFound),
            timed: false,
            time: null,
            caller: null);

        var response = await fixture.Send();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>A handler that throws <c>HttpRequestException</c>: the call surfaces the raw
    /// <see cref="HttpRequestException" /> with its message intact (untimed overload).</summary>
    [Fact]
    public async Task UntimedABrowserReadFailureSurfacesTheRawHttpRequestExceptionWithItsMessageIntact()
    {
        using var fixture = new SendFixture(
            (_, _) => throw new HttpRequestException("the network failed"),
            timed: false,
            time: null,
            caller: null);

        var ex = await Assert.ThrowsAnyAsync<HttpRequestException>(fixture.Send);

        Assert.Equal("the network failed", ex.Message);
    }

    /// <summary>A caller that cancels gets <see cref="OperationCanceledException" /> (untimed overload): the send is
    /// tied only to the caller's token, so the caller's own cancellation is the one thing that throws.</summary>
    [Fact]
    public async Task UntimedACallerThatCancelsGetsOperationCanceled()
    {
        var caller = new CancellationTokenSource();
        using var fixture = new SendFixture(
            (_, cancellation) => StubHandler.NeverAsync(cancellation),
            timed: false,
            time: null,
            caller: caller);

        var task = fixture.Send();
        caller.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        caller.Dispose();
    }
}
