using System.Net;
using Dashboard.Health;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace Dashboard.Tests;

/// <summary>
/// The <see cref="ProbeTransport.ProbeSendOptions" /> shape of the shared send: the three parts a caller names
/// together - the probe's own wait held on its time provider and the completion option - go out as the shared send,
/// word for word the send the loose-argument overloads make. The tests call
/// <see cref="ProbeTransport.GetAsync(HttpClient, Uri, ProbeTransport.ProbeSendOptions, Action{HttpRequestMessage}?, Action{CancellationToken}?, CancellationToken)" />
/// the way <see cref="NodeProber" />'s wrapper now calls it: the wait ends in the shared no-answer word, the browser
/// failing to read an answer comes back as the shared not-readable word, and the caller's own cancellation is the
/// one thing that still throws.
/// </summary>
public class ProbeSendOptionsTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly Uri Address = new("https://node.example.net/");

    private static ProbeTransport.ProbeSendOptions Options(TimeSpan timeout, TimeProvider time, HttpCompletionOption completion) =>
        new(timeout, time, completion);

    /// <summary>A 200 asked to read its body: the answer shape - the status, the body, and no word for why: the
    /// options overload says exactly what the send it stands on says.</summary>
    [Fact]
    public async Task A200AnsweredReadingTheBodyYieldsTheAnswerWithNoFailure()
    {
        using var http = new HttpClient(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, "ok, the node is here")));

        var outcome = await ProbeTransport.GetAsync(
            http, Address, Options(Timeout, new SignallingTimeProvider(), HttpCompletionOption.ResponseContentRead),
            configure: null, onLinkedToken: null, caller: CancellationToken.None);
        var (status, body, failure) = (outcome.Status, outcome.Body, outcome.Failure);

        Assert.Equal(200, status);
        Assert.Equal("ok, the node is here", body);
        Assert.Null(failure);
    }

    /// <summary>A handler that never answers, with the clock advanced past the wait the options named: the call does
    /// not throw and says the shared no-answer clause for the wait it was given.</summary>
    [Fact]
    public async Task AWaitThatEndsSaysTheSharedNoAnswerClauseForTheWaitItWasGiven()
    {
        var time = new SignallingTimeProvider();
        using var http = new HttpClient(new StubHandler((_, cancellation) => StubHandler.NeverAsync(cancellation)));

        var task = ProbeTransport.GetAsync(
            http, Address, Options(Timeout, time, HttpCompletionOption.ResponseContentRead),
            configure: null, onLinkedToken: null, caller: CancellationToken.None);
        await time.AwaitTimerAndAdvance(Timeout);
        var outcome = await task;
        var (status, body, failure) = (outcome.Status, outcome.Body, outcome.Failure);

        Assert.Null(status);
        Assert.Null(body);
        Assert.Equal(ProbeDefaults.NoAnswerWithin(Timeout), failure);
    }

    /// <summary>A handler that throws <c>HttpRequestException</c>: the call does not throw and says the shared
    /// not-readable clause, the same words the readers say of the same failure.</summary>
    [Fact]
    public async Task ARequestTheBrowserCannotReadSaysTheSharedNotReadableClauseWithoutThrowing()
    {
        using var http = new HttpClient(new StubHandler((_, _) => throw new HttpRequestException("the network failed")));

        var outcome = await ProbeTransport.GetAsync(
            http, Address, Options(Timeout, new SignallingTimeProvider(), HttpCompletionOption.ResponseContentRead),
            configure: null, onLinkedToken: null, caller: CancellationToken.None);
        var (status, body, failure) = (outcome.Status, outcome.Body, outcome.Failure);

        Assert.Null(status);
        Assert.Null(body);
        Assert.Equal(ProbeDefaults.NotReadable, failure);
    }

    /// <summary>The caller's own cancellation is the one thing the call throws for, whatever the options name: a
    /// caller that cancels gets the <see cref="OperationCanceledException" /> and not a classification.</summary>
    [Fact]
    public async Task OnlyTheCallersOwnCancellationThrows()
    {
        var time = new SignallingTimeProvider();
        using var http = new HttpClient(new StubHandler((_, cancellation) => StubHandler.NeverAsync(cancellation)));
        using var caller = new CancellationTokenSource();

        var task = ProbeTransport.GetAsync(
            http, Address, Options(Timeout, time, HttpCompletionOption.ResponseContentRead),
            configure: null, onLinkedToken: null, caller: caller.Token);
        await time.TimerCreatedAsync();
        caller.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }
}
