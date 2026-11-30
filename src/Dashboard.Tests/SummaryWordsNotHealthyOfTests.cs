namespace Dashboard.Tests;

/// <summary>
/// The one owner of the counted not-healthy sentence, <see cref="SummaryWords.NotHealthyOf" />: the two places that say
/// the sentence - the header summary and the per-target detailed-health line - both read from here, so the words
/// cannot drift apart. These tests pin the owner's output against the counts both callers pass, and pin the
/// header sentence unchanged under a foreign thread culture, since the owner writes the digits and the words in the
/// invariant culture.
/// </summary>
public class SummaryWordsNotHealthyOfTests
{
    /// <summary>The owner says the counted sentence for the node noun and the check noun: two of four nodes not
    /// healthy, one of one check not healthy.</summary>
    [Theory]
    [InlineData(2, 4, "node", "2 of 4 nodes not healthy")]
    [InlineData(1, 1, "check", "1 of 1 check not healthy")]
    [InlineData(3, 5, "check", "3 of 5 checks not healthy")]
    [InlineData(0, 1, "node", "0 of 1 node not healthy")]
    public void NotHealthyOfSaysTheCountedSentence(int notHealthy, int total, string singularNoun, string expected) =>
        Assert.Equal(expected, SummaryWords.NotHealthyOf(notHealthy, total, singularNoun));

    /// <summary>The Problems sentence the header prints is the owner's sentence for the node noun: the
    /// <see cref="SummaryWords.Text" /> Problems arm equals <see cref="SummaryWords.NotHealthyOf" /> with the
    /// summary's not-healthy count, total and "node".</summary>
    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(2, 4, 0)]
    [InlineData(3, 5, 0)]
    [InlineData(60, 100, 10)]
    public void TheHeaderProblemsSentenceEqualsTheOwnerForNodes(int notHealthy, int total, int pending)
    {
        var summary = HealthSummary.Of(total, total - notHealthy - pending, pending);

        Assert.Equal(SummaryWords.NotHealthyOf(summary.NotHealthy, summary.Total, "node"), SummaryWords.Text(summary));
    }

    /// <summary>The per-target detailed-health line for two or more failing entries is the owner's sentence for the
    /// check noun: the <see cref="HealthDetailText.Summary" /> arm for a failing count of two or more equals
    /// <see cref="SummaryWords.NotHealthyOf" /> with the failing count, the total and "check".</summary>
    [Theory]
    [InlineData(2, 2)]
    [InlineData(2, 5)]
    [InlineData(3, 4)]
    [InlineData(4, 12)]
    public void TheDetailSummaryForTwoOrMoreFailingEqualsTheOwnerForChecks(int failing, int total)
    {
        var detail = new HealthDetail([.. Enumerable.Range(0, total).Select(index => new HealthCheckEntry($"Check{index}", index < failing ? CheckState.Unhealthy : CheckState.Healthy))], DateTimeOffset.UnixEpoch);

        Assert.Equal(SummaryWords.NotHealthyOf(failing, total, "check"), HealthDetailText.Summary(detail));
    }

    /// <summary>The header sentence is written in the invariant culture, so the thread culture a page reads it in says
    /// the same words: the digits and the words of <c>2 of 4 nodes not healthy</c> stand the same under Finnish.</summary>
    [Theory]
    [InlineData(2, 4)]
    [InlineData(1, 1)]
    [InlineData(3, 5)]
    public void TheHeaderSentenceIsUnchangedUnderFinnish(int notHealthy, int total)
    {
        var summary = HealthSummary.Of(total, total - notHealthy, 0);
        var said = CultureScope.Says("fi-FI", () => SummaryWords.Text(summary));

        Assert.Equal(SummaryWords.NotHealthyOf(notHealthy, total, "node"), said);
    }
}
