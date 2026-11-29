using System.Net;
using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The new <c>ProbeTransport.GetAsync</c> no-wait overload: the shared no-store GET with no probe wait, handed
/// back classified into the <see cref="Outcome" />. Unlike the timed overload, there is no <see cref="TimeProvider" />
/// and no probe wait - the caller's token already carries the wait it holds, the probe's linked token, so a
/// cancellation of that token - the probe's own wait expiring - comes back as the shared no-answer word
/// (<see cref="ProbeDefaults.NoAnswer" />), not a throw. The answer comes back as the <see cref="Outcome" />:
/// the status and, where the completion option read the body, the body - or, where no answer was usable, the
/// shared word for why: the browser could not read one (<see cref="ProbeDefaults.NotReadable" />).
/// <para>
/// The <c>ProbeTransport</c> class is internal to an app that declares no <c>InternalsVisibleTo</c>, so the test
/// finds it by name in the <see cref="NodeProber" /> assembly - the way <see cref="ProbeTransportSendAsyncTests" />
/// and <see cref="ProbeTransportEdgeCaseTests" /> find it - and calls the no-wait <c>GetAsync</c> overload by
/// reflection, reading the answer's <c>Status</c>, <c>Body</c> and <c>Failure</c> by reflection.
/// The overload the tests call does not exist yet: the reflection lookup asserts <c>NotNull</c>, and these are the
/// tests it must turn green.
/// </summary>
public class ProbeTransportNoWaitGetAsyncTests
{
    private static readonly Uri Address = new("https://node.example.net/");

    private static Type TransportType =>
        typeof(NodeProber).Assembly.GetType("Dashboard.Health.ProbeTransport", throwOnError: true)!;

    /// <summary>
    /// The no-wait overload, called by name: the address, the completion option named, the caller's cancellation
    /// tied in. No <see cref="TimeProvider" /> and no probe wait - the send is bound only to the caller's token,
    /// which already carries the wait. The call's own task is awaited, and the answer it holds - the <c>Result</c>
    /// of the contract's own <c>Task&lt;Outcome&gt;</c> - is what comes back, to be read in <see cref="Read(object)" />.
    /// </summary>
    private static async Task<object> GetAsyncNoWait(
        HttpClient http,
        Uri address,
        HttpCompletionOption completionOption,
        CancellationToken cancellationToken)
    {
        var method = TransportType.GetMethod(
            "GetAsync",
            BindingFlags.Public | BindingFlags.Static,
            [typeof(HttpClient), typeof(Uri), typeof(HttpCompletionOption), typeof(CancellationToken)]);
        Assert.NotNull(method);
        var task = (Task)method.Invoke(null, [http, address, completionOption, cancellationToken])!;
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
    /// tests below write <c>ProbeDefaults.NotReadable</c> and <c>ProbeDefaults.NoAnswer</c> as the app does.</summary>
    private static class ProbeDefaults
    {
        private static Type Type =>
            typeof(NodeProber).Assembly.GetType("Dashboard.Health.ProbeDefaults", throwOnError: true)!;

        public static string NotReadable =>
            (string)Type.GetField("NotReadable", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;

        public static string NoAnswer =>
            (string)Type.GetField("NoAnswer", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
    }

    /// <summary>A 200 answer, asked to read the body under <see cref="HttpCompletionOption.ResponseContentRead" />:
    /// the Outcome holds the status 200 and the body read, and no word for why - an answer is not a failure. No probe
    /// wait is involved.</summary>
    [Fact]
    public async Task A200AnswerAskedToReadTheBodyReturnsTheStatusAndTheBodyWithNoFailure()
    {
        using var http = new HttpClient(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, "ok, the node is here")));

        var outcome = await GetAsyncNoWait(http, Address, HttpCompletionOption.ResponseContentRead, CancellationToken.None);
        var (status, body, failure) = Read(outcome);

        Assert.Equal(200, status);
        Assert.Equal("ok, the node is here", body);
        Assert.Null(failure);
    }

    /// <summary>A non-success answer (503), asked to read the body: the Outcome still holds the status and the body,
    /// and no word for why - a status is an answer, whatever it says. No probe wait is involved.</summary>
    [Fact]
    public async Task A503AnswerAskedToReadTheBodyReturnsTheStatusAndTheBodyWithNoFailure()
    {
        using var http = new HttpClient(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.ServiceUnavailable, "the service is unavailable")));

        var outcome = await GetAsyncNoWait(http, Address, HttpCompletionOption.ResponseContentRead, CancellationToken.None);
        var (status, body, failure) = Read(outcome);

        Assert.Equal(503, status);
        Assert.Equal("the service is unavailable", body);
        Assert.Null(failure);
    }

    /// <summary>A handler that throws <c>HttpRequestException</c>: the call does not throw and says the shared
    /// not-readable clause, the same words the readers say of the same failure. No probe wait is involved.</summary>
    [Fact]
    public async Task ARequestTheBrowserCannotReadReturnsTheSharedNotReadableClauseWithoutThrowing()
    {
        using var http = new HttpClient(new StubHandler((_, _) => throw new HttpRequestException("the network failed")));

        var outcome = await GetAsyncNoWait(http, Address, HttpCompletionOption.ResponseContentRead, CancellationToken.None);
        var (status, body, failure) = Read(outcome);

        Assert.Null(status);
        Assert.Null(body);
        Assert.Equal(ProbeDefaults.NotReadable, failure);
    }

    /// <summary>The token cancelled - simulating the probe's linked token expiring: the call does not throw
    /// <see cref="OperationCanceledException" />; the Outcome holds the shared no-answer word, with no status and no
    /// body. The wait the token already carried ended before an answer came.</summary>
    [Fact]
    public async Task ACancelledTokenSimulatingTheProbeWaitEndingReturnsTheSharedNoAnswerClauseInsteadOfThrowing()
    {
        using var http = new HttpClient(new StubHandler((_, cancellation) => StubHandler.NeverAsync(cancellation)));
        using var linked = new CancellationTokenSource();

        var task = GetAsyncNoWait(http, Address, HttpCompletionOption.ResponseContentRead, linked.Token);
        linked.Cancel();

        var outcome = await task;
        var (status, body, failure) = Read(outcome);

        Assert.Null(status);
        Assert.Null(body);
        Assert.Equal(ProbeDefaults.NoAnswer, failure);
    }

    /// <summary>The one request the send makes: a GET, and the browser fetch option the app passes is no-store - the
    /// same option <see cref="NodeProberTests" />'s <c>FetchOption</c> checks of the probe's requests. No probe wait
    /// is involved.</summary>
    [Fact]
    public async Task TheRequestIsTheNoStoreGet()
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK));
        using var http = new HttpClient(handler);

        await GetAsyncNoWait(http, Address, HttpCompletionOption.ResponseContentRead, CancellationToken.None);

        Assert.All(handler.Requests, request =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("no-store", NodeProberTests.FetchOption(request, "cache"));
        });
    }
}
