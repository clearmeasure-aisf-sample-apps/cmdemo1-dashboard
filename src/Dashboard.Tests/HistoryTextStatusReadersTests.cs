using System.Net;

namespace Dashboard.Tests;

/// <summary>
/// The readers of <see cref="HistoryText.Status" /> beyond the history row: the cluster card's detail
/// (<see cref="ClusterReader" />), the runtime load failure (<see cref="FileProblems.ServerAnswered" />) and the event
/// feed (<see cref="EventDetector" />) say the status word the owner says, so a rewording of it is one edit. The
/// non-success detail stays invariant under a culture that groups or writes digits its own way.
/// </summary>
public class HistoryTextStatusReadersTests
{
    private readonly SignallingTimeProvider _time = new();

    private Task<SourceReading<ClusterStatus>> ReadAnswering(HttpStatusCode code) =>
        new ClusterReader(new HttpClient(new StubHandler(_ => StubHandler.Answer(code))), _time)
            .ReadStatusAsync(new Uri(ClusterFixture.StatusUrl), CancellationToken.None);

    [Theory]
    [InlineData(503)]
    [InlineData(404)]
    [InlineData(500)]
    public void ServerAnsweredSaysTheOwnersStatusWord(int code)
    {
        var sentence = FileProblems.ServerAnswered(code, "x.json");

        Assert.Contains(HistoryText.Status(code), sentence, StringComparison.Ordinal);
        Assert.Equal($"The server answered {HistoryText.Status(code)} for x.json.", sentence);
    }

    [Fact]
    public async Task TheMissingDetailEndsWithTheOwnersStatusWord()
    {
        var reading = await ReadAnswering(HttpStatusCode.NotFound);

        Assert.Equal(SourceState.Missing, reading.State);
        Assert.NotNull(reading.Detail);
        Assert.EndsWith(HistoryText.Status(404), reading.Detail, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task TheUnavailableDetailEndsWithTheOwnersStatusWord(HttpStatusCode code)
    {
        var reading = await ReadAnswering(code);

        Assert.Equal(SourceState.Unavailable, reading.State);
        Assert.NotNull(reading.Detail);
        Assert.EndsWith(HistoryText.Status((int)code), reading.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheUnavailableDetailStaysInvariantUnderAFinnishReader()
    {
        using var scope = new CultureScope("fi-FI");

        var reading = await ReadAnswering(HttpStatusCode.ServiceUnavailable);

        Assert.Equal("the address answered HTTP 503", reading.Detail);
        Assert.Equal(CultureScope.Says("fi-FI", () => HistoryText.Status(503)), CultureScope.Says("", () => HistoryText.Status(503)));
    }
}
