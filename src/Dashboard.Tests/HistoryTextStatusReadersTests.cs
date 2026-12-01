using System.Net;

namespace Dashboard.Tests;

/// <summary>
/// The readers that say an HTTP status say it through its one owner, <see cref="HistoryText.Status" /> (#3080):
/// the cluster card's detail (<see cref="ClusterReader" />), the event feed's health event
/// (<see cref="EventDetector" />) and the load failure of a file (<see cref="FileProblems.ServerAnswered" />). A
/// rewording of the status word is then one edit every reader follows; the page-facing tests elsewhere keep the
/// literal words.
/// </summary>
public class HistoryTextStatusReadersTests
{
    private readonly SignallingTimeProvider _time = new();

    private ClusterReader Answering(HttpStatusCode status) =>
        new(new HttpClient(new StubHandler(_ => StubHandler.Answer(status))), _time);

    [Fact]
    public void ServerAnsweredSaysTheOwnersStatusWord()
    {
        var sentence = FileProblems.ServerAnswered(503, "x.json");

        Assert.Contains(HistoryText.Status(503), sentence, StringComparison.Ordinal);
        Assert.Equal($"The server answered {HistoryText.Status(503)} for x.json.", sentence);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, SourceState.Missing)]
    [InlineData(HttpStatusCode.ServiceUnavailable, SourceState.Unavailable)]
    [InlineData(HttpStatusCode.InternalServerError, SourceState.Unavailable)]
    public async Task TheClusterReadersDetailEndsWithTheOwnersStatusWord(HttpStatusCode status, SourceState state)
    {
        var reading = await Answering(status).ReadStatusAsync(new Uri(ClusterFixture.StatusUrl), CancellationToken.None);

        Assert.Equal(state, reading.State);
        Assert.NotNull(reading.Detail);
        Assert.EndsWith(HistoryText.Status((int)status), reading.Detail, StringComparison.Ordinal);
        Assert.Equal($"the address answered {HistoryText.Status((int)status)}", reading.Detail);
    }

    [Fact]
    public async Task TheClusterReadersNonSuccessDetailStaysInvariantUnderAnotherCulture()
    {
        var reader = Answering(HttpStatusCode.ServiceUnavailable);

        var reading = await CultureScope.Says("fi-FI", () => reader.ReadServiceAsync(new Uri(ClusterFixture.ServiceUrl), CancellationToken.None));

        Assert.Equal(SourceState.Unavailable, reading.State);
        Assert.Equal("the address answered HTTP 503", reading.Detail);
    }
}
