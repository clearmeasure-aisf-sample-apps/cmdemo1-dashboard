using static Dashboard.Tests.ClusterFixture;

namespace Dashboard.Tests;

/// <summary>
/// The two subjects the cluster card's headline and the cluster event log share have one owner each in
/// <see cref="ClusterText"/> (#3070): <see cref="ClusterText.StatusFileSubject"/> and
/// <see cref="ClusterText.CollectorSubject"/>. <see cref="ClusterEventDetector.Liveness"/> and
/// <see cref="ClusterAssessment.Live"/> both read them, so the card and the log can never name the same source
/// differently. The text the dashboard shows is unchanged.
/// </summary>
public class ClusterLivenessSubjectOwnershipTests
{
    /// <summary>The owners say the subjects as before.</summary>
    [Fact]
    public void TheOwnersSayTheSubjectsAsBefore()
    {
        Assert.Equal("The cluster's status file", ClusterText.StatusFileSubject);
        Assert.Equal("The collector in the cluster", ClusterText.CollectorSubject);
    }

    /// <summary>The Stale and back-from-Stale notices start with the collector subject.</summary>
    [Fact]
    public void TheCollectorNoticesStartWithTheCollectorSubject()
    {
        var stale = ClusterEventDetector.Liveness(ClusterLiveness.Live, ClusterLiveness.Stale, null, Now);
        var fresh = ClusterEventDetector.Liveness(ClusterLiveness.Stale, ClusterLiveness.Live, null, Now);

        Assert.NotNull(stale);
        Assert.NotNull(fresh);
        Assert.StartsWith(ClusterText.CollectorSubject + " ", stale.Text, StringComparison.Ordinal);
        Assert.StartsWith(ClusterText.CollectorSubject + " ", fresh.Text, StringComparison.Ordinal);
    }

    /// <summary>The status-file notices start with the status-file subject.</summary>
    [Fact]
    public void TheStatusFileNoticesStartWithTheStatusFileSubject()
    {
        var silent = ClusterEventDetector.Liveness(ClusterLiveness.Live, ClusterLiveness.Silent, null, Now);
        var unreadable = ClusterEventDetector.Liveness(ClusterLiveness.Live, ClusterLiveness.Unreadable, null, Now);
        var back = ClusterEventDetector.Liveness(ClusterLiveness.Silent, ClusterLiveness.Live, null, Now);

        Assert.NotNull(silent);
        Assert.NotNull(unreadable);
        Assert.NotNull(back);
        Assert.StartsWith(ClusterText.StatusFileSubject + " ", silent.Text, StringComparison.Ordinal);
        Assert.StartsWith(ClusterText.StatusFileSubject + " ", unreadable.Text, StringComparison.Ordinal);
        Assert.StartsWith(ClusterText.StatusFileSubject + " ", back.Text, StringComparison.Ordinal);
    }

    /// <summary>The Unreadable and Unreachable headlines start with the status-file subject, the Stale one with the collector subject.</summary>
    [Fact]
    public void TheAssessmentHeadlinesStartWithTheSharedSubjects()
    {
        var unreadable = ClusterAssessment.Live(Silent(SourceState.Malformed, "the file is not valid JSON"), null, Now, Utc);
        var unreachable = ClusterAssessment.Live(Silent(), null, Now, Utc);
        var stale = ClusterAssessment.Live(Read(SampleStatus), null, Generated.AddMinutes(12), Utc);

        Assert.Equal($"{ClusterText.StatusFileSubject} could not be read", unreadable.Headline);
        Assert.Equal($"{ClusterText.StatusFileSubject} does not answer", unreachable.Headline);
        Assert.StartsWith(ClusterText.CollectorSubject + " last wrote ", stale.Headline, StringComparison.Ordinal);
    }

    /// <summary>Each subject is spelled once under <c>src/Dashboard</c>, in <see cref="ClusterText"/>.</summary>
    [Theory]
    [InlineData("\"The cluster's status file\"")]
    [InlineData("\"The collector in the cluster")]
    public void EachSubjectIsSpelledOnlyByClusterText(string literal)
    {
        var files = TestPaths.FilesSaying(literal, null, "cs", "razor");

        Assert.Equal(["ClusterText.cs"], files);
    }
}
