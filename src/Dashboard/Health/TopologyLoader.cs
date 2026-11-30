namespace Dashboard.Health;

/// <summary>
/// Loads <c>topology.json</c> from the dashboard's own address (next to <c>index.html</c>), resolved through
/// <see cref="ProbeUrl.ResolveRelative"/>. A refused path is a bad file, not an empty one: the page says why it shows
/// no topology rather than showing none in silence.
/// </summary>
public sealed class TopologyLoader(HttpClient http)
{
    public const string FileName = "topology.json";

    public async Task<TopologyParseResult> LoadAsync(CancellationToken cancellationToken)
    {
        var address = ProbeUrl.ResolveRelative(http.BaseAddress, FileName);
        if (address is null)
        {
            return TopologyParseResult.Failed(FileProblems.NoPathOfThisSite(FileName));
        }

        try
        {
            using var response = await ProbeTransport.SendAsync(http, new ProbeTransport.ProbeRequest(address, Completion: HttpCompletionOption.ResponseContentRead, NoWait: true), null, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return TopologyParseResult.Failed(FileProblems.ServerAnswered((int)response.StatusCode, FileName));
            }

            return TopologyParser.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        }
        catch (HttpRequestException exception)
        {
            return TopologyParseResult.Failed(FileProblems.NotLoaded("The file", exception.Message));
        }
    }
}
