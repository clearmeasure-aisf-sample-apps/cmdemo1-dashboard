using System.Net;
using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The new <c>ProbeTransport.SendAsync</c> send primitive: the raw <see cref="HttpResponseMessage" /> of the one
/// shared no-store GET, handed back unclassified. Two overloads share one private core that builds the same
/// request <see cref="ProbeTransportEdgeCaseTests" />'s <c>NewRequest</c> builds, links the wait to the caller's
/// cancellation, sends, and returns the raw response for the caller to interpret.
/// <list type="bullet">
/// <item>The <em>timed</em> overload,
/// <c>SendAsync(HttpClient, Uri, TimeSpan, TimeProvider, HttpCompletionOption, CancellationToken)</c>, links the
/// probe's own wait to the caller's cancellation.</item>
/// <item>The <em>untimed</em> overload,
/// <c>SendAsync(HttpClient, Uri, HttpCompletionOption, CancellationToken)</c>, ties the send only to the caller's
/// token - for callers with no probe wait of their own.</item>
/// </list>
/// Neither overload classifies: a probe timeout surfaces as an <see cref="OperationCanceledException" /> the caller
/// distinguishes via <c>caller.IsCancellationRequested</c>; a browser read failure surfaces as the raw
/// <see cref="HttpRequestException" /> (message intact); a caller cancellation throws
/// <see cref="OperationCanceledException" />; a successful answer returns the response with its status code (including
/// 404) intact and the body readable.
/// <para>
/// The <c>ProbeTransport</c> class is internal to an app that declares no <c>InternalsVisibleTo</c>, so the test
/// finds it by name in the <see cref="NodeProber" /> assembly - the way <see cref="ProbeTransportEdgeCaseTests" />
/// finds it - and calls the new <c>SendAsync</c> overloads by reflection. The <c>SendAsync</c> the tests call does
/// not exist yet: these are the tests it must turn green.
/// </summary>
public class ProbeTransportSendAsyncTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly Uri Address = new("https://node.example.net/");

    private static Type TransportType =>
        typeof(NodeProber).Assembly.GetType("Dashboard.Health.ProbeTransport", throwOnError: true)!;

    /// <summary>
    /// The timed overload, called by name: the address, the wait, the clock and the completion option named, the
    /// caller's cancellation linked. The call's own task is awaited, and the raw
    /// <see cref="HttpResponseMessage" /> it holds is what comes back. The caller's cancellation still throws out of
    /// the call, and a probe timeout (with the caller not cancelled) also throws
    /// <see cref="OperationCanceledException" /> - the caller distinguishes the two via
    /// <c>caller.IsCancellationRequested</c>.
    /// </summary>
    private static async Task<HttpResponseMessage> SendTimedAsync(
        HttpClient http,
        Uri address,
        TimeSpan timeout,
        TimeProvider time,
        HttpCompletionOption completionOption,
        CancellationToken cancellationToken)
    {
        var method = TransportType.GetMethod(
            "SendAsync",
            BindingFlags.Public | BindingFlags.Static,
            [typeof(HttpClient), typeof(Uri), typeof(TimeSpan), typeof(TimeProvider), typeof(HttpCompletionOption), typeof(CancellationToken)]);
        Assert.NotNull(method);
        var task = (Task<HttpResponseMessage>)method.Invoke(null, [http, address, timeout, time, completionOption, cancellationToken])!;
        return await task;
    }

    /// <summary>
    /// The untimed overload, called by name: the address, the completion option named, the caller's cancellation
    /// tied in. The send is bound only to the caller's token - no probe wait - so a caller cancellation throws
    /// <see cref="OperationCanceledException" /> and a browser read failure surfaces as the raw
    /// <see cref="HttpRequestException" />, but there is no probe timeout of its own to surface. The raw
    /// <see cref="HttpResponseMessage" /> is what comes back.
    /// </summary>
    private static async Task<HttpResponseMessage> SendUntimedAsync(
        HttpClient http,
        Uri address,
        HttpCompletionOption completionOption,
        CancellationToken cancellationToken)
    {
        var method = TransportType.GetMethod(
            "SendAsync",
            BindingFlags.Public | BindingFlags.Static,
            [typeof(HttpClient), typeof(Uri), typeof(HttpCompletionOption), typeof(CancellationToken)]);
        Assert.NotNull(method);
        var task = (Task<HttpResponseMessage>)method.Invoke(null, [http, address, completionOption, cancellationToken])!;
        return await task;
    }

    // ── Timed overload ──────────────────────────────────────────────────────────────────────

    /// <summary>A 200 answer, asked to read the body: the raw response comes back with its status OK and its body
    /// readable, no classification, no exception (timed overload).</summary>
    [Fact]
    public async Task A200AnswerReturnsAResponseWithOkStatusAndAReadableBody()
    {
        using var http = new HttpClient(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, "ok, the node is here")));

        var response = await SendTimedAsync(http, Address, Timeout, new SignallingTimeProvider(), HttpCompletionOption.ResponseContentRead, CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("ok, the node is here", await response.Content.ReadAsStringAsync(CancellationToken.None));
    }

    /// <summary>A 404 answer, asked to read the body: the raw response comes back with its status NotFound and no
    /// exception - a status is an answer, whatever it says, and the primitive does not classify it (timed
    /// overload).</summary>
    [Fact]
    public async Task A404AnswerReturnsAResponseWithNotFoundStatusAndNoException()
    {
        using var http = new HttpClient(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.NotFound, "no such file")));

        var response = await SendTimedAsync(http, Address, Timeout, new SignallingTimeProvider(), HttpCompletionOption.ResponseContentRead, CancellationToken.None);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>A non-2xx other than 404 (500), asked to read the body: the raw response comes back with that status
    /// and no exception - the primitive hands back whatever the server said (timed overload).</summary>
    [Fact]
    public async Task A500AnswerReturnsAResponseWithThatStatusAndNoException()
    {
        using var http = new HttpClient(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.InternalServerError, "boom")));

        var response = await SendTimedAsync(http, Address, Timeout, new SignallingTimeProvider(), HttpCompletionOption.ResponseContentRead, CancellationToken.None);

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
        using var http = new HttpClient(new StubHandler((_, cancellation) => StubHandler.NeverAsync(cancellation)));
        using var caller = new CancellationTokenSource();

        var task = SendTimedAsync(http, Address, Timeout, time, HttpCompletionOption.ResponseContentRead, caller.Token);
        await time.TimerCreatedAsync();
        time.Advance(Timeout);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.False(caller.IsCancellationRequested);
    }

    /// <summary>A handler that throws <c>HttpRequestException</c>: the call does not swallow it into a
    /// classification - it surfaces the raw <see cref="HttpRequestException" /> with its message intact (timed
    /// overload).</summary>
    [Fact]
    public async Task ABrowserReadFailureSurfacesTheRawHttpRequestExceptionWithItsMessageIntact()
    {
        using var http = new HttpClient(new StubHandler((_, _) => throw new HttpRequestException("the network failed")));

        var ex = await Assert.ThrowsAnyAsync<HttpRequestException>(
            () => SendTimedAsync(http, Address, Timeout, new SignallingTimeProvider(), HttpCompletionOption.ResponseContentRead, CancellationToken.None));

        Assert.Equal("the network failed", ex.Message);
    }

    /// <summary>The caller's own cancellation is the one thing that cancels the caller token: a caller that cancels
    /// gets <see cref="OperationCanceledException" /> and the caller token IS cancelled (timed overload).</summary>
    [Fact]
    public async Task ACallerThatCancelsGetsOperationCanceledAndACancelledCallerToken()
    {
        var time = new SignallingTimeProvider();
        using var http = new HttpClient(new StubHandler((_, cancellation) => StubHandler.NeverAsync(cancellation)));
        using var caller = new CancellationTokenSource();

        var task = SendTimedAsync(http, Address, Timeout, time, HttpCompletionOption.ResponseContentRead, caller.Token);
        await time.TimerCreatedAsync();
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
        using var http = new HttpClient(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, "ok")));

        var response = await SendUntimedAsync(http, Address, HttpCompletionOption.ResponseContentRead, CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>A 404 answer: the raw response comes back with its status NotFound, no probe wait involved, no
    /// exception - a status is an answer, whatever it says (untimed overload).</summary>
    [Fact]
    public async Task UntimedA404AnswerReturnsAResponseWithNotFoundStatusAndNoException()
    {
        using var http = new HttpClient(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.NotFound)));

        var response = await SendUntimedAsync(http, Address, HttpCompletionOption.ResponseContentRead, CancellationToken.None);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>A handler that throws <c>HttpRequestException</c>: the call surfaces the raw
    /// <see cref="HttpRequestException" /> with its message intact (untimed overload).</summary>
    [Fact]
    public async Task UntimedABrowserReadFailureSurfacesTheRawHttpRequestExceptionWithItsMessageIntact()
    {
        using var http = new HttpClient(new StubHandler((_, _) => throw new HttpRequestException("the network failed")));

        var ex = await Assert.ThrowsAnyAsync<HttpRequestException>(
            () => SendUntimedAsync(http, Address, HttpCompletionOption.ResponseContentRead, CancellationToken.None));

        Assert.Equal("the network failed", ex.Message);
    }

    /// <summary>A caller that cancels gets <see cref="OperationCanceledException" /> (untimed overload): the send is
    /// tied only to the caller's token, so the caller's own cancellation is the one thing that throws.</summary>
    [Fact]
    public async Task UntimedACallerThatCancelsGetsOperationCanceled()
    {
        using var http = new HttpClient(new StubHandler((_, cancellation) => StubHandler.NeverAsync(cancellation)));
        using var caller = new CancellationTokenSource();

        var task = SendUntimedAsync(http, Address, HttpCompletionOption.ResponseContentRead, caller.Token);
        caller.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }
}
