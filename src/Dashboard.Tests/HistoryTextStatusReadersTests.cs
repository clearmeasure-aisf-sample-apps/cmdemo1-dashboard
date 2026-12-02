using System.Net;

namespace Dashboard.Tests;

/// <summary>
/// The readers of the one HTTP status word, <see cref="HistoryText.Status" />: the cluster reader's two refusals
/// (the file that is not there and the answer that is no success) and the load-failure sentence of
/// <see cref="FileProblems.ServerAnswered" /> say the owner's word rather than typing <c>HTTP </c> themselves, so a
/// rewording of the word is one edit and every place that shows it follows (#3080). The page-facing tests keep the
/// literal words; these pin that the words come from the owner, and stay invariant whatever culture the viewer speaks.
/// </summary>
public class HistoryTextStatusReadersTests
{
    private static readonly Uri Address = new("https://status.example/cluster.json");

    private static Task<SourceReading<ClusterStatus>> ReadAsync(HttpStatusCode code) =>
        new ClusterReader(new HttpClient(new StubHandler(_ => StubHandler.Answer(code))), TimeProvider.System)
            .ReadStatusAsync(Address, CancellationToken.None);

    /// <summary>The server-answered sentence carries the owner's status word for the status it is given.</summary>
    [Theory]
    [InlineData(503)]
    [InlineData(404)]
    public void ServerAnsweredSaysTheOwnersStatusWord(int code)
    {
        var sentence = FileProblems.ServerAnswered(code, "x.json");

        Assert.Contains(HistoryText.Status(code), sentence, StringComparison.Ordinal);
        Assert.Equal($"The server answered {HistoryText.Status(code)} for x.json.", sentence);
    }

    /// <summary>The 404 refusal and the non-success refusal of the cluster reader both end with the owner's word
    /// for the status the address answered.</summary>
    [Theory]
    [InlineData(HttpStatusCode.NotFound, SourceState.Missing)]
    [InlineData(HttpStatusCode.ServiceUnavailable, SourceState.Unavailable)]
    [InlineData(HttpStatusCode.InternalServerError, SourceState.Unavailable)]
    public async Task ClusterReaderDetailEndsWithTheOwnersStatusWord(HttpStatusCode code, SourceState state)
    {
        var reading = await ReadAsync(code);

        Assert.Equal(state, reading.State);
        Assert.NotNull(reading.Detail);
        Assert.EndsWith(HistoryText.Status((int)code), reading.Detail, StringComparison.Ordinal);
        Assert.Equal("the address answered " + HistoryText.Status((int)code), reading.Detail);
    }

    /// <summary>The non-success refusal reads the same to a Finnish viewer as to the invariant culture: the read is
    /// started as a Finnish reader, and the culture flows with it to the detail it writes.</summary>
    [Fact]
    public async Task ClusterReaderNonSuccessDetailStaysInvariant()
    {
        var reading = await CultureScope.Says("fi-FI", () => ReadAsync(HttpStatusCode.ServiceUnavailable));

        Assert.Equal("the address answered HTTP 503", reading.Detail);
    }
}
