using System.Globalization;

namespace Dashboard.Tests;

/// <summary>
/// Pins the exact sentence <see cref="SummaryWords.Text" /> says for each of the four summary levels, and that the
/// counted arms read the same under a non-invariant current culture.
/// </summary>
public class SummaryWordsTextTests
{
    [Fact]
    public void EmptySaysNoNodesInTheTopology()
    {
        var summary = HealthSummary.Of([]);

        Assert.Equal(SummaryLevel.Empty, summary.Level);
        Assert.Equal("No nodes in the topology", SummaryWords.Text(summary));
    }

    [Fact]
    public void PendingWithNoneHealthySaysChecking()
    {
        var summary = HealthSummary.Of([HealthState.Pending, HealthState.Pending, HealthState.Pending]);

        Assert.Equal(SummaryLevel.Pending, summary.Level);
        Assert.Equal("Checking 3 nodes", SummaryWords.Text(summary));
    }

    [Fact]
    public void PendingWithSomeHealthyCountsBoth()
    {
        var summary = HealthSummary.Of([HealthState.Healthy, HealthState.Healthy, HealthState.Pending]);

        Assert.Equal(SummaryLevel.Pending, summary.Level);
        Assert.Equal("2 of 3 nodes healthy, 1 being checked", SummaryWords.Text(summary));
    }

    [Fact]
    public void AllHealthyWithOneNodeSaysTheOnlyNode()
    {
        var summary = HealthSummary.Of([HealthState.Healthy]);

        Assert.Equal(SummaryLevel.AllHealthy, summary.Level);
        Assert.Equal("The only node is healthy", SummaryWords.Text(summary));
    }

    [Fact]
    public void AllHealthyWithThreeNodesCountsThem()
    {
        var summary = HealthSummary.Of([HealthState.Healthy, HealthState.Healthy, HealthState.Healthy]);

        Assert.Equal(SummaryLevel.AllHealthy, summary.Level);
        Assert.Equal("All 3 nodes healthy", SummaryWords.Text(summary));
    }

    [Fact]
    public void ProblemsMatchesNotHealthyOf()
    {
        var summary = HealthSummary.Of([HealthState.Healthy, HealthState.Unhealthy, HealthState.Unreachable]);

        Assert.Equal(SummaryLevel.Problems, summary.Level);
        Assert.Equal("2 of 3 nodes not healthy", SummaryWords.Text(summary));
        Assert.Equal(SummaryWords.NotHealthyOf(2, 3, "node"), SummaryWords.Text(summary));
    }

    [Theory]
    [InlineData("de-DE")]
    [InlineData("ar-SA")]
    public void CountedSentencesReadTheSameUnderAnyCurrentCulture(string cultureName)
    {
        var pending = HealthSummary.Of([HealthState.Healthy, HealthState.Healthy, HealthState.Pending]);
        var checking = HealthSummary.Of([HealthState.Pending, HealthState.Pending, HealthState.Pending]);
        var allHealthy = HealthSummary.Of([HealthState.Healthy, HealthState.Healthy, HealthState.Healthy]);
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);

            Assert.Equal("2 of 3 nodes healthy, 1 being checked", SummaryWords.Text(pending));
            Assert.Equal("Checking 3 nodes", SummaryWords.Text(checking));
            Assert.Equal("All 3 nodes healthy", SummaryWords.Text(allHealthy));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
