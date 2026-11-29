using System.Net;
using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// The new internal transport contract: the one shared GET that either answers - the status code and, when the
/// completion option reads it, the full body - or says, in the shared words, why no answer was usable. The app
/// declares <c>InternalsVisibleTo</c> for the test assembly, so the tests reach <c>ProbeTransport</c> and
/// <c>ProbeDefaults</c> in <see cref="Dashboard.Health" /> directly: they call <c>ProbeTransport.GetAsync</c>,
/// deconstruct the returned <c>ProbeTransport.Outcome</c> into the status, body and failure, and write
/// <c>ProbeDefaults.NoAnswerWithin(...)</c> and <c>ProbeDefaults.NotReadable</c> as the app does.
/// </summary>
public class ProbeTransportEdgeCaseTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly Uri Address = new("https://node.example.net/");

    /// <summary>Reads the one outcome once: the status, the body, the failure clause and its failure kind of <paramref name="outcome" />.</summary>
    private static (int? Status, string? Body, string? Failure, ProbeTransport.FailureKind? FailureKind) Of(ProbeTransport.Outcome outcome) =>
        (outcome.Status, outcome.Body, outcome.Failure, outcome.FailureKind);

    /// <summary>A GET that answers 200 says the status and the full body, and no word for why: an answer is not a failure.</summary>
    [Fact]
    public async Task ASuccessfulGetSurfacesTheStatusAndTheFullBodyWithNoFailure()
    {
        using var http = new HttpClient(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, "ok, the node is here")));

        var outcome = await ProbeTransport.GetAsync(http, Address, Timeout, new SignallingTimeProvider(), new ProbeTransport.ProbeSendOptions(HttpCompletionOption.ResponseContentRead), CancellationToken.None);
        var (status, body, failure, failureKind) = Of(outcome);

        Assert.Equal(200, status);
        Assert.Equal("ok, the node is here", body);
        Assert.Null(failure);
        Assert.Null(failureKind);
    }

    /// <summary>A 404 answered with no body, asked headers-only: the status is surfaced, the body is absent, and no
    /// word for why: a status is an answer, whatever it says.</summary>
    [Fact]
    public async Task ANotFoundAnsweredHeadersOnlySurfacesTheStatusWithNoBodyAndNoFailure()
    {
        using var http = new HttpClient(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.NotFound)));

        var outcome = await ProbeTransport.GetAsync(http, Address, Timeout, new SignallingTimeProvider(), new ProbeTransport.ProbeSendOptions(HttpCompletionOption.ResponseHeadersRead), CancellationToken.None);
        var (status, body, failure, failureKind) = Of(outcome);

        Assert.Equal(404, status);
        Assert.Null(body);
        Assert.Null(failure);
        Assert.Null(failureKind);
    }

    /// <summary>A 404 answered with a body, asked to read it: the status and the body are both surfaced, and no
    /// word for why.</summary>
    [Fact]
    public async Task ANotFoundAnswerWithABodySurfacesTheStatusAndTheBodyWhenAskedToRead()
    {
        using var http = new HttpClient(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.NotFound, "no such file")));

        var outcome = await ProbeTransport.GetAsync(http, Address, Timeout, new SignallingTimeProvider(), new ProbeTransport.ProbeSendOptions(HttpCompletionOption.ResponseContentRead), CancellationToken.None);
        var (status, body, failure, failureKind) = Of(outcome);

        Assert.Equal(404, status);
        Assert.Equal("no such file", body);
        Assert.Null(failure);
        Assert.Null(failureKind);
    }

    /// <summary>A handler that never answers, with the clock advanced past the wait: the call does not throw and
    /// says the shared no-answer clause for the wait it was given.</summary>
    [Fact]
    public async Task ANeverAnsweringHandlerReturnsTheSharedNoAnswerClauseWithoutThrowing()
    {
        var time = new SignallingTimeProvider();
        using var http = new HttpClient(new StubHandler((_, cancellation) => StubHandler.NeverAsync(cancellation)));

        var task = ProbeTransport.GetAsync(http, Address, Timeout, time, new ProbeTransport.ProbeSendOptions(HttpCompletionOption.ResponseContentRead), CancellationToken.None);
        await time.AwaitTimerAndAdvance(Timeout);
        var outcome = await task;
        var (status, body, failure, failureKind) = Of(outcome);

        Assert.Null(status);
        Assert.Null(body);
        Assert.Equal(ProbeDefaults.NoAnswerWithin(Timeout), failure);
        Assert.Equal(ProbeTransport.FailureKind.Timeout, failureKind);
    }

    /// <summary>A handler that throws <c>HttpRequestException</c>: the call does not throw and says the shared
    /// not-readable clause, the same words the readers say of the same failure.</summary>
    [Fact]
    public async Task ARequestTheBrowserCannotReadReturnsTheSharedNotReadableClauseWithoutThrowing()
    {
        using var http = new HttpClient(new StubHandler((_, _) => throw new HttpRequestException("the network failed")));

        var outcome = await ProbeTransport.GetAsync(http, Address, Timeout, new SignallingTimeProvider(), new ProbeTransport.ProbeSendOptions(HttpCompletionOption.ResponseContentRead), CancellationToken.None);
        var (status, body, failure, failureKind) = Of(outcome);

        Assert.Null(status);
        Assert.Null(body);
        Assert.Equal(ProbeDefaults.NotReadable, failure);
        Assert.Equal(ProbeTransport.FailureKind.NotReadable, failureKind);
    }

    /// <summary>The caller's own cancellation is the one thing the call throws for: a caller that cancels gets the
    /// <see cref="OperationCanceledException" /> and not a classification.</summary>
    [Fact]
    public async Task OnlyTheCallersOwnCancellationThrows()
    {
        var time = new SignallingTimeProvider();
        using var http = new HttpClient(new StubHandler((_, cancellation) => StubHandler.NeverAsync(cancellation)));
        using var caller = new CancellationTokenSource();

        var task = ProbeTransport.GetAsync(http, Address, Timeout, time, new ProbeTransport.ProbeSendOptions(HttpCompletionOption.ResponseContentRead), caller.Token);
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

        await ProbeTransport.GetAsync(http, Address, Timeout, new SignallingTimeProvider(), new ProbeTransport.ProbeSendOptions(HttpCompletionOption.ResponseContentRead), CancellationToken.None);

        Assert.Equal([Address.ToString()], handler.RequestedUrls.ToArray());
        Assert.Equal(HttpMethod.Get, handler.Requests[0].Method);
    }
}
