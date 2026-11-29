namespace Dashboard.Tests;

/// <summary>
/// The precedence <see cref="HealthSummary.Level" /> asks its counts in - a total of nothing, then a problem, then a
/// pending check, then all healthy - pinned behaviorally as one ordered table, and on the counts where several asks
/// hold at once.
/// </summary>
public class HealthSummaryLevelPrecedenceTests
{
    /// <summary>Each row sets the earlier asks false and the one under test true, with every later ask also true, so
    /// the row only passes when the earlier ask wins over every later one.</summary>
    [Theory]
    [InlineData(0, 0, 0, SummaryLevel.Empty)] // an empty total can no longer carry impossible companions
    [InlineData(4, 1, 2, SummaryLevel.Problems)] // one not healthy, with a pending check
    [InlineData(4, 1, 3, SummaryLevel.Pending)] // nothing not healthy, three pending
    [InlineData(4, 4, 0, SummaryLevel.AllHealthy)] // nothing left to ask
    public void LevelTakesTheFirstAskThatHolds(int total, int healthy, int pending, SummaryLevel expected)
    {
        Assert.Equal(expected, HealthSummary.Of(total, healthy, pending).Level);
    }

    /// <summary>
    /// The precedence held on the counts that make several asks hold at once: a problem with a pending check still
    /// out, and a pending check with an all-healthy rest - the earlier ask wins over every later one, whatever the
    /// rest of the counts says.
    /// </summary>
    [Fact]
    public void LevelLetsTheEarlierAskWinOverEveryLaterOne()
    {
        // A problem holds over a pending check.
        Assert.Equal(SummaryLevel.Problems, HealthSummary.Of(5, 2, 2).Level);
        Assert.Equal(SummaryLevel.Problems, HealthSummary.Of(6, 2, 3).Level);
        Assert.Equal(SummaryLevel.Problems, HealthSummary.Of(9, 3, 4).Level);

        // A pending check holds over an all-healthy rest: nothing not healthy, something still to check.
        Assert.Equal(SummaryLevel.Pending, HealthSummary.Of(3, 2, 1).Level);
        Assert.Equal(SummaryLevel.Pending, HealthSummary.Of(5, 3, 2).Level);
        Assert.Equal(SummaryLevel.Pending, HealthSummary.Of(8, 5, 3).Level);

        // Nothing not healthy and nothing pending is all healthy.
        Assert.Equal(SummaryLevel.AllHealthy, HealthSummary.Of(1, 1, 0).Level);
        Assert.Equal(SummaryLevel.AllHealthy, HealthSummary.Of(6, 6, 0).Level);
    }
}
