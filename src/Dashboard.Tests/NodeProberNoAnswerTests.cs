using System.Collections.Generic;
using System.Net;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace Dashboard.Tests;

/// <summary>
/// The no-answer shape of <see cref="NodeProber.ProbeContainerAppAsync" /> and <see cref="NodeProber.ProbeAsync" />:
/// the three nulls (StatusCode, LatencyMs) and Opaque == false that every failure arm hands back, and the exact
/// sentences they carry. The existing tests in <see cref="NodeProberTests" /> and <see cref="ContainerAppProbeTests" />
/// pin the states and the words loosely; this file pins the full shape and the character-for-character sentences.
/// </summary>
public class NodeProberNoAnswerTests
{
    private static readonly Uri Node = new("https://app-demo-tdd-ui.azurewebsites.net");
    private static readonly Uri App = new("https://ca-demo-tdd-ui.graybush-1.southcentralus.azurecontainerapps.io");
    private static readonly ContainerAppTarget Target = new(App, "/_healthcheck");
    private readonly SignallingTimeProvider _time = new();

    private NodeProber Prober(StubHandler handler) => new(new HttpClient(handler), _time);

    /// <summary>
    /// A container app whose handler throws <see cref="HttpRequestException" /> on both the read and the no-cors
    /// request answers with no status, not opaque, no latency, and the exact network-failure sentence.
    /// </summary>
    [Fact]
    public async Task AContainerAppThatFailsTheNetworkAnswersWithNullsAndTheExactSentence()
    {
        var handler = new StubHandler(_ => throw new HttpRequestException("TypeError: Failed to fetch"));

        var answer = await Prober(handler).ProbeContainerAppAsync(Target, ProbeKind.Health, ContainerAppAskMode.Readable, CancellationToken.None);

        Assert.Null(answer.StatusCode);
        Assert.False(answer.Opaque);
        Assert.Null(answer.LatencyMs);
        Assert.Equal("The browser got no answer: the network failed, or nothing answers at the address.", answer.Detail);
    }

    /// <summary>
    /// A container app that times out answers with the same three nulls/false and the exact timeout sentence
    /// for the default timeout.
    /// </summary>
    [Fact]
    public async Task AContainerAppThatTimesOutAnswersWithNullsAndTheTimeoutSentence()
    {
        var handler = new StubHandler((_, cancellationToken) => StubHandler.NeverAsync(cancellationToken));

        var probe = Prober(handler).ProbeContainerAppAsync(Target, ProbeKind.Health, ContainerAppAskMode.Readable, CancellationToken.None);
        await _time.TimerCreatedAsync();
        _time.Advance(NodeProber.DefaultTimeout);
        var answer = await probe.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Null(answer.StatusCode);
        Assert.False(answer.Opaque);
        Assert.Null(answer.LatencyMs);
        Assert.Equal("No answer within 10 s.", answer.Detail);
    }

    /// <summary>
    /// A node whose handler throws <see cref="HttpRequestException" /> gives <see cref="ProbeResult.Detail" /> with
    /// the exact CORS sentence.
    /// </summary>
    [Fact]
    public async Task ANodeThatFailsTheNetworkGivesTheExactCorsSentence()
    {
        var handler = new StubHandler(_ => throw new HttpRequestException("TypeError: Failed to fetch"));

        var result = await Prober(handler).ProbeAsync(Node, "/_healthcheck", null, CancellationToken.None);

        Assert.Equal(HealthState.Unreachable, result.State);
        Assert.Null(result.StatusCode);
        Assert.Null(result.LatencyMs);
        Assert.Equal(
            "The browser could not read an answer: the network failed, or the node does not allow this origin (CORS).",
            result.Detail);
    }

    /// <summary>True for a request the browser makes without reading the answer (fetch mode no-cors).</summary>
    private static bool NoCors(HttpRequestMessage request) =>
        request.Options.TryGetValue(new HttpRequestOptionsKey<IDictionary<string, object>>("WebAssemblyFetchOptions"), out var options)
        && options.TryGetValue("mode", out var mode)
        && Equals(mode, "no-cors");

    /// <summary>
    /// corsRefused=false with a successful readable response: exactly one request, the request did not ask without
    /// reading (not no-cors), and the answer is not opaque.
    /// </summary>
    [Fact]
    public async Task AReadableAnswerIsOneRequestAndNotOpaque()
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, "Healthy"));

        var answer = await Prober(handler).ProbeContainerAppAsync(Target, ProbeKind.Health, ContainerAppAskMode.Readable, CancellationToken.None);

        Assert.Single(handler.Requests);
        Assert.False(answer.Opaque);
        Assert.False(NoCors(handler.Requests[0]));
    }

    /// <summary>
    /// corsRefused=false with a first response the browser cannot read - an HttpRequestException on the first request
    /// only, then a readable answer: exactly two requests, the first not no-cors and the second no-cors, and the
    /// answer is opaque.
    /// </summary>
    [Fact]
    public async Task AFirstAskThatFailsIsAskedAgainWithoutReadingAndIsOpaque()
    {
        var calls = 0;
        var handler = new StubHandler(_ =>
        {
            calls++;
            return calls == 1
                ? throw new HttpRequestException("TypeError: Failed to fetch")
                : StubHandler.Answer(HttpStatusCode.OK);
        });

        var answer = await Prober(handler).ProbeContainerAppAsync(Target, ProbeKind.Health, ContainerAppAskMode.Readable, CancellationToken.None);

        Assert.True(handler.Requests.Count == 2);
        Assert.True(answer.Opaque);
        Assert.False(NoCors(handler.Requests[0]));
        Assert.True(NoCors(handler.Requests[1]));
    }

    /// <summary>
    /// corsRefused=true: the app is asked without reading at once - exactly one request, no-cors, and the answer is
    /// opaque.
    /// </summary>
    [Fact]
    public async Task ARefusedAppIsAskedWithoutReadingAtOnceAndIsOpaque()
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, "Healthy"));

        var answer = await Prober(handler).ProbeContainerAppAsync(Target, ProbeKind.Health, ContainerAppAskMode.Opaque, CancellationToken.None);

        Assert.Single(handler.Requests);
        Assert.True(answer.Opaque);
        Assert.True(NoCors(handler.Requests[0]));
    }
}
