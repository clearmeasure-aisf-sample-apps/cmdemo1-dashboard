using System.Globalization;

namespace Dashboard.Tests;

/// <summary>
/// The exact sentence <see cref="SummaryWords.Text" /> says for each of the four levels, built from the named header
/// words beside <c>NodeNoun</c> and <c>NotHealthyTail</c>, with the counted arms written in the invariant culture so the
/// sentence does not change with whoever looks.
/// </summary>
public class SummaryWordsTextTests
{
    [Theory]
    [InlineData(0, 0, 0, "No nodes in the topology")]
    [InlineData(3, 0, 3, "Checking 3 nodes")]
    [InlineData(1, 0, 1, "Checking 1 node")]
    [InlineData(3, 2, 1, "2 of 3 nodes healthy, 1 being checked")]
    [InlineData(1, 1, 0, "The only node is healthy")]
    [InlineData(3, 3, 0, "All 3 nodes healthy")]
    public void TextSaysTheLevelsSentence(int total, int healthy, int pending, string expected) =>
        Assert.Equal(expected, SummaryWords.Text(HealthSummary.Of(total, healthy, pending)));

    [Fact]
    public void ProblemsSentenceStillMatchesNotHealthyOf()
    {
        var summary = HealthSummary.Of(3, 1, 0);

        Assert.Equal(SummaryLevel.Problems, summary.Level);
        Assert.Equal(SummaryWords.NotHealthyOf(2, 3, "node"), SummaryWords.Text(summary));
        Assert.Equal("2 of 3 nodes not healthy", SummaryWords.Text(summary));
    }

    [Theory]
    [InlineData("de-DE")]
    [InlineData("ar-SA")]
    [InlineData("fa-IR")]
    public void CountedSentencesAreTheSameUnderAnyCurrentCulture(string cultureName)
    {
        var reader = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
            Assert.Equal("2 of 3 nodes healthy, 1 being checked", SummaryWords.Text(HealthSummary.Of(3, 2, 1)));
            Assert.Equal("Checking 3 nodes", SummaryWords.Text(HealthSummary.Of(3, 0, 3)));
            Assert.Equal("All 3 nodes healthy", SummaryWords.Text(HealthSummary.Of(3, 3, 0)));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = reader;
        }
    }
}
