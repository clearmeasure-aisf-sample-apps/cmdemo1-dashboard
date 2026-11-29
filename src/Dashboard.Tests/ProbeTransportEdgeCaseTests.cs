using System.Net;
using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The new internal transport contract: the one shared GET that either answers - the status code and, when the
/// completion option reads it, the full body - or says, in the shared words, why no answer was usable. The class
/// that holds it, <c>ProbeTransport</c>, is internal to an app that declares no <c>InternalsVisibleTo</c>, so the
/// test finds it by name in the <see cref="NodeProber" /> assembly - the way <see cref="ProbeDefaultsEdgeCaseTests" />
/// finds <c>ProbeDefaults</c> - and reads the answer's <c>Status</c>, <c>Body</c> and <c>Failure</c> by reflection.
/// The <c>GetAsync</c> the tests call does not exist yet: these are the tests it must turn green.
/// </summary>
public class ProbeTransportEdgeCaseTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly Uri Address = new("https://node.example.net/");

    private static Type TransportType =>
        typeof(NodeProber).Assembly.GetType("Dashboard.Health.ProbeTransport", throwOnError: true)!;

    /// <summary>
    /// The shared GET, called by name: the address, the wait, the clock and the completion option named,
    /// the caller's cancellation linked. The call's own task is awaited, and the answer it holds - the
    /// <c>Result</c> of the contract's own <c>Task&lt;Outcome&gt;</c> - is what comes back, to be read in
    /// <see cref="Read(object)" />. The caller's cancellation still throws out of the call.
    /// </summary>
    private static async Task<object> GetAsync(
        HttpClient http,
        Uri address,
        TimeSpan timeout,
        TimeProvider time,
        HttpCompletionOption completionOption,
        CancellationToken cancellationToken)
    {
        var method = TransportType.GetMethod(
            "GetAsync",
            BindingFlags.Public | BindingFlags.Static,
            [typeof(HttpClient), typeof(Uri), typeof(TimeSpan), typeof(TimeProvider), typeof(HttpCompletionOption), typeof(CancellationToken)]);
        Assert.NotNull(method);
        var task = (Task)method.Invoke(null, [http, address, timeout, time, completionOption, cancellationToken])!;
        await task;
        return (object)task.GetType().GetProperty("Result", BindingFlags.Public | BindingFlags.Instance)!.GetValue(task)!;
    }

    /// <summary>
    /// The answer of one GET, read by the names the contract gives its parts: the <c>Status</c> (absent where no
    /// answer came), the <c>Body</c> (absent where the completion option did not read one) and the <c>Failure</c>
    /// (absent where an answer came).
    /// </summary>
    private static (int? Status, string? Body, string? Failure) Read(object outcome)
    {
        var type = outcome.GetType();
        return (
            (int?)type.GetProperty("Status", BindingFlags.Public | BindingFlags.Instance)!.GetValue(outcome),
            (string?)type.GetProperty("Body", BindingFlags.Public | BindingFlags.Instance)!.GetValue(outcome),
            (string?)type.GetProperty("Failure", BindingFlags.Public | BindingFlags.Instance)!.GetValue(outcome));
    }

    /// <summary>The internal <c>Dashboard.Health.ProbeDefaults</c>, reached by reflection under its own name, so the
    /// tests below write <c>ProbeDefaults.NoAnswerWithin(...)</c> and <c>ProbeDefaults.NotReadable</c> as the app does.</summary>
    private static class ProbeDefaults
    {
        private static Type Type =>
            typeof(NodeProber).Assembly.GetType("Dashboard.Health.ProbeDefaults", throwOnError: true)!;

        public static string NoAnswerWithin(TimeSpan timeout)
        {
            var method = Type.GetMethod("NoAnswerWithin", BindingFlags.Public | BindingFlags.Static, [typeof(TimeSpan)]);
            Assert.NotNull(method);
            return (string)method.Invoke(null, [timeout])!;
        }

        public static string NotReadable =>
            (string)Type.GetField("NotReadable", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
    }

    /// <summary>A GET that answers 200 says the status and the full body, and no word for why: an answer is not a failure.</summary>
    [Fact]
    public async Task ASuccessfulGetSurfacesTheStatusAndTheFullBodyWithNoFailure()
    {
        using var http = new HttpClient(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, "ok, the node is here")));

        var outcome = await GetAsync(http, Address, Timeout, new SignallingTimeProvider(), HttpCompletionOption.ResponseContentRead, CancellationToken.None);
        var (status, body, failure) = Read(outcome);

        Assert.Equal(200, status);
        Assert.Equal("ok, the node is here", body);
        Assert.Null(failure);
    }

    /// <summary>A 404 answered with no body, asked headers-only: the status is surfaced, the body is absent, and no
    /// word for why: a status is an answer, whatever it says.</summary>
    [Fact]
    public async Task ANotFoundAnsweredHeadersOnlySurfacesTheStatusWithNoBodyAndNoFailure()
    {
        using var http = new HttpClient(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.NotFound)));

        var outcome = await GetAsync(http, Address, Timeout, new SignallingTimeProvider(), HttpCompletionOption.ResponseHeadersRead, CancellationToken.None);
        var (status, body, failure) = Read(outcome);

        Assert.Equal(404, status);
        Assert.Null(body);
        Assert.Null(failure);
    }

    /// <summary>A 404 answered with a body, asked to read it: the status and the body are both surfaced, and no
    /// word for why.</summary>
    [Fact]
    public async Task ANotFoundAnswerWithABodySurfacesTheStatusAndTheBodyWhenAskedToRead()
    {
        using var http = new HttpClient(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.NotFound, "no such file")));

        var outcome = await GetAsync(http, Address, Timeout, new SignallingTimeProvider(), HttpCompletionOption.ResponseContentRead, CancellationToken.None);
        var (status, body, failure) = Read(outcome);

        Assert.Equal(404, status);
        Assert.Equal("no such file", body);
        Assert.Null(failure);
    }

    /// <summary>A handler that never answers, with the clock advanced past the wait: the call does not throw and
    /// says the shared no-answer clause for the wait it was given.</summary>
    [Fact]
    public async Task ANeverAnsweringHandlerReturnsTheSharedNoAnswerClauseWithoutThrowing()
    {
        var time = new SignallingTimeProvider();
        using var http = new HttpClient(new StubHandler((_, cancellation) => StubHandler.NeverAsync(cancellation)));

        var task = GetAsync(http, Address, Timeout, time, HttpCompletionOption.ResponseContentRead, CancellationToken.None);
        await time.TimerCreatedAsync();
        time.Advance(Timeout);
        var outcome = await task;
        var (status, body, failure) = Read(outcome);

        Assert.Null(status);
        Assert.Null(body);
        Assert.Equal(ProbeDefaults.NoAnswerWithin(Timeout), failure);
    }

    /// <summary>A handler that throws <c>HttpRequestException</c>: the call does not throw and says the shared
    /// not-readable clause, the same words the readers say of the same failure.</summary>
    [Fact]
    public async Task ARequestTheBrowserCannotReadReturnsTheSharedNotReadableClauseWithoutThrowing()
    {
        using var http = new HttpClient(new StubHandler((_, _) => throw new HttpRequestException("the network failed")));

        var outcome = await GetAsync(http, Address, Timeout, new SignallingTimeProvider(), HttpCompletionOption.ResponseContentRead, CancellationToken.None);
        var (status, body, failure) = Read(outcome);

        Assert.Null(status);
        Assert.Null(body);
        Assert.Equal(ProbeDefaults.NotReadable, failure);
    }

    /// <summary>The caller's own cancellation is the one thing the call throws for: a caller that cancels gets the
    /// <see cref="OperationCanceledException" /> and not a classification.</summary>
    [Fact]
    public async Task OnlyTheCallersOwnCancellationThrows()
    {
        var time = new SignallingTimeProvider();
        using var http = new HttpClient(new StubHandler((_, cancellation) => StubHandler.NeverAsync(cancellation)));
        using var caller = new CancellationTokenSource();

        var task = GetAsync(http, Address, Timeout, time, HttpCompletionOption.ResponseContentRead, caller.Token);
        await time.TimerCreatedAsync();
        caller.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }

    /// <summary>The transport sends one request and only one: a GET to the address it was named.</summary>
    [Fact]
    public async Task TheTransportSendsASingleGetToTheNamedAddress()
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK));
        using var http = new HttpClient(handler);

        await GetAsync(http, Address, Timeout, new SignallingTimeProvider(), HttpCompletionOption.ResponseContentRead, CancellationToken.None);

        Assert.Equal([Address.ToString()], handler.RequestedUrls.ToArray());
        Assert.Equal(HttpMethod.Get, handler.Requests[0].Method);
    }
}
