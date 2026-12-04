namespace Dashboard.Tests;

/// <summary>
/// The header sentence <see cref="SummaryWords.Text" /> says for each of the four levels, built from the named words
/// beside <c>NodeNoun</c> and <c>NotHealthyTail</c>. Each level's exact sentence is pinned, and the counted arms are
/// shown to say the same text whatever culture the page is read in.
/// </summary>
public class SummaryWordsTextTests
{
    [Fact]
    public void EmptySaysNoNodesInTheTopology() =>
        Assert.Equal("No nodes in the topology", SummaryWords.Text(HealthSummary.Empty));

    [Fact]
    public void PendingWithNothingHealthySaysCheckingTheTotal() =>
        Assert.Equal("Checking 3 nodes", SummaryWords.Text(HealthSummary.Of(3, 0, 3)));

    [Fact]
    public void PendingWithSomeHealthySaysHealthyOfTotalAndPending() =>
        Assert.Equal("2 of 3 nodes healthy, 1 being checked", SummaryWords.Text(HealthSummary.Of(3, 2, 1)));

    [Fact]
    public void AllHealthyWithOneNodeSaysTheOnlyNodeIsHealthy() =>
        Assert.Equal("The only node is healthy", SummaryWords.Text(HealthSummary.Of(1, 1, 0)));

    [Fact]
    public void AllHealthyWithThreeNodesSaysAllThreeHealthy() =>
        Assert.Equal("All 3 nodes healthy", SummaryWords.Text(HealthSummary.Of(3, 3, 0)));

    [Fact]
    public void ProblemsStillSaysNotHealthyOf()
    {
        var summary = HealthSummary.Of(3, 1, 0);

        Assert.Equal("2 of 3 nodes not healthy", SummaryWords.Text(summary));
        Assert.Equal(SummaryWords.NotHealthyOf(2, 3, "node"), SummaryWords.Text(summary));
    }

    /// <summary>The counted arms are written in the invariant culture, so a German or Saudi Arabic reader sees the
    /// same digits and words as everyone else.</summary>
    [Theory]
    [InlineData("de-DE", 3, 2, 1, "2 of 3 nodes healthy, 1 being checked")]
    [InlineData("ar-SA", 3, 2, 1, "2 of 3 nodes healthy, 1 being checked")]
    [InlineData("de-DE", 1500, 1200, 300, "1200 of 1500 nodes healthy, 300 being checked")]
    [InlineData("ar-SA", 3, 0, 3, "Checking 3 nodes")]
    [InlineData("de-DE", 3, 3, 0, "All 3 nodes healthy")]
    [InlineData("ar-SA", 3, 3, 0, "All 3 nodes healthy")]
    public void CountedSentencesAreUnchangedUnderAnotherCulture(string culture, int total, int healthy, int pending, string expected)
    {
        var summary = HealthSummary.Of(total, healthy, pending);

        var said = CultureScope.Says(culture, () => SummaryWords.Text(summary));

        Assert.Equal(expected, said);
        Assert.Equal(SummaryWords.Text(summary), said);
    }
}
