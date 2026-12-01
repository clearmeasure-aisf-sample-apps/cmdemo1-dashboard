using static Dashboard.Tests.ClusterFixture;

namespace Dashboard.Tests;

/// <summary>
/// The cluster card's headline and the cluster event log name the same two sources: the cluster's status file
/// (<see cref="ClusterText.StatusFileSubject" />) and the collector that writes it
/// (<see cref="ClusterText.CollectorSubject" />). Pinned here are the two owners' values, that every liveness notice
/// and every liveness headline starts with the subject it shares, and a source scan that each phrase is spelled once.
/// </summary>
public class ClusterLivenessSubjectOwnershipTests
{
    [Fact]
    public void TheTwoSubjectsKeepTheirWords()
    {
        Assert.Equal("The cluster's status file", ClusterText.StatusFileSubject);
        Assert.Equal("The collector in the cluster", ClusterText.CollectorSubject);
    }

    [Theory]
    [InlineData(ClusterLiveness.Live, ClusterLiveness.Silent)]
    [InlineData(ClusterLiveness.Live, ClusterLiveness.Unreadable)]
    [InlineData(ClusterLiveness.Silent, ClusterLiveness.Live)]
    public void AnEventOfTheStatusFileStartsWithTheStatusFileSubject(ClusterLiveness before, ClusterLiveness after)
    {
        var notice = ClusterEventDetector.Liveness(before, after, "no answer within 10 s", Now);

        Assert.NotNull(notice);
        Assert.StartsWith(ClusterText.StatusFileSubject + " ", notice.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ClusterLiveness.Live, ClusterLiveness.Stale)]
    [InlineData(ClusterLiveness.Stale, ClusterLiveness.Live)]
    public void AnEventOfTheCollectorStartsWithTheCollectorSubject(ClusterLiveness before, ClusterLiveness after)
    {
        var notice = ClusterEventDetector.Liveness(before, after, null, Now);

        Assert.NotNull(notice);
        Assert.StartsWith(ClusterText.CollectorSubject + " ", notice.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheCardSaysTheStatusFileAndTheCollectorWithTheSameSubjectsAsTheEvents()
    {
        var unreadable = ClusterAssessment.Live(Silent(SourceState.Malformed, "the file is not valid JSON"), null, Now, Utc);
        var unreachable = ClusterAssessment.Live(Silent(), null, Now, Utc);
        var stale = ClusterAssessment.Live(Read(SampleStatus), null, Generated.AddMinutes(12), Utc);

        Assert.Equal($"{ClusterText.StatusFileSubject} could not be read", unreadable.Headline);
        Assert.Equal($"{ClusterText.StatusFileSubject} does not answer", unreachable.Headline);
        Assert.StartsWith(ClusterText.CollectorSubject + " last wrote ", stale.Headline, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"The cluster's status file")]
    [InlineData("\"The collector in the cluster")]
    public void EachSubjectIsSpelledOnceInClusterText(string literal)
    {
        Assert.Equal(["ClusterText.cs"], TestPaths.FilesSaying(literal, null, "cs", "razor"));
    }
}
