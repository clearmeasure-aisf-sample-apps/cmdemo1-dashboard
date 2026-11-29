using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace Dashboard.Health;

/// <summary>
/// The one shared HTTP send every probe of the dashboard uses: a GET the browser neither answers from its cache nor
/// stores in it (<see cref="NewRequest" />), sent with the probe's own wait linked to the caller's
/// cancellation. The answer comes back as the <see cref="Outcome" />: the status code and, where the completion
/// option read the body, the body - or, where no answer was usable, the shared word for why: the probe's own wait
/// ended first (<see cref="ProbeDefaults.NoAnswerWithin" />) or the browser could not read one
/// (<see cref="ProbeDefaults.NotReadable" />). The caller's own cancellation still throws.
/// </summary>
internal static class ProbeTransport
{
    /// <summary>A GET that the browser neither answers from its cache nor stores in it.</summary>
    internal static HttpRequestMessage NewRequest(Uri address)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, address);
        request.SetBrowserRequestCache(BrowserRequestCache.NoStore);
        return request;
    }

    /// <summary>
    /// Sends one no-store GET to <paramref name="address" /> with <paramref name="timeout" /> linked to
    /// <paramref name="caller" />: the wait is held on <paramref name="time" />, and <paramref name="completion" />
    /// says whether the body is read. Never throws for the wait ending or the browser failing to read an answer:
    /// both come back as the <see cref="Outcome.Failure" /> in the shared words. Only the caller's own cancellation
    /// throws <see cref="OperationCanceledException" />.
    /// </summary>
    static public Task<Outcome> GetAsync(
        HttpClient http,
        Uri address,
        TimeSpan timeout,
        TimeProvider time,
        HttpCompletionOption completion,
        CancellationToken caller)
        => GetAsync(http, address, timeout, time, completion, configure: null, onLinkedToken: null, caller);

    /// <summary>
    /// The shared send with a courtesy that runs beside it: <paramref name="configure" /> shapes the request the
    /// shared send makes (absent where the plain no-store GET is asked for), and <paramref name="onLinkedToken" /> is
    /// handed the wait's
    /// linked token - the caller's cancellation and the probe's own wait held on <paramref name="time" /> - before
    /// the send is made, so a parallel read started there is bound to the same wait the send is. The answer comes back
    /// as the <see cref="Outcome" />; the courtesy it started is the caller's to await. The caller's own cancellation
    /// still throws <see cref="OperationCanceledException" />.
    /// </summary>
    static public async Task<Outcome> GetAsync(
        HttpClient http,
        Uri address,
        TimeSpan timeout,
        TimeProvider time,
        HttpCompletionOption completion,
        Action<HttpRequestMessage>? configure,
        Action<CancellationToken>? onLinkedToken,
        CancellationToken caller)
    {
        using var timeoutCts = new CancellationTokenSource(timeout, time);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(caller, timeoutCts.Token);
        onLinkedToken?.Invoke(linked.Token);
        using var request = NewRequest(address);
        configure?.Invoke(request);
        try
        {
            using var response = await http.SendAsync(request, completion, linked.Token);
            var status = (int)response.StatusCode;
            var body = completion == HttpCompletionOption.ResponseContentRead
                ? await response.Content.ReadAsStringAsync(linked.Token)
                : null;
            return new Outcome(status, body, null);
        }
        catch (OperationCanceledException) when (!caller.IsCancellationRequested)
        {
            return new Outcome(null, null, ProbeDefaults.NoAnswerWithin(timeout));
        }
        catch (HttpRequestException)
        {
            return new Outcome(null, null, ProbeDefaults.NotReadable);
        }
    }

    /// <summary>
    /// The answer of one shared send: the <paramref name="Status" /> of the answer (absent where none came), the
    /// <paramref name="Body" /> read where the completion option asked for it (absent otherwise), and the
    /// <paramref name="Failure" /> that says why no answer was usable (absent where an answer came).
    /// </summary>
    internal sealed record Outcome(int? Status, string? Body, string? Failure);
}
