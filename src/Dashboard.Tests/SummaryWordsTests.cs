namespace Dashboard.Tests;

/// <summary>
/// The words a <see cref="SummaryLevel" /> says, which now live on one type and nowhere else: the sentence the
/// header announces, the badge's health state and the summary's CSS class. These tests pin each of those sayings
/// against counts that a viewer would recognise, so a change to one of them is seen here before it is seen on the
/// page.
/// </summary>
public class SummaryWordsTests
{
    // ----- Text -----

    /// <summary>The sentence each summary says of itself, for the counts that land on the level: no nodes, everything
    /// healthy, a problem found, and the two shapes of a pending check (nothing healthy yet, some of them healthy).
    /// The singular is kept for one node, the plural for more, and the not-healthy count is the rest.</summary>
    [Theory]
    [InlineData(0, 0, 0, "No nodes in the topology")]
    [InlineData(7, 7, 0, "All 7 nodes healthy")]
    [InlineData(1, 1, 0, "The only node is healthy")]
    [InlineData(7, 5, 0, "2 of 7 nodes not healthy")]
    [InlineData(1, 0, 0, "1 of 1 node not healthy")]
    [InlineData(3, 0, 3, "Checking 3 nodes")]
    [InlineData(1, 0, 1, "Checking 1 node")]
    [InlineData(3, 1, 2, "1 of 3 nodes healthy, 2 being checked")]
    public void TheTextEachSummarySaysOfItself(int total, int healthy, int pending, string expected) =>
        Assert.Equal(expected, SummaryWords.Text(HealthSummary.Of(total, healthy, pending)));

    // ----- BadgeState -----

    /// <summary>The badge shows the level's meaning: healthy when every node is healthy, unhealthy when a problem
    /// is found, and pending while the checks run. When the topology could not be read, the badge is unhealthy
    /// regardless of the level.</summary>
    [Theory]
    [InlineData(0, 0, 0, false, HealthState.Pending)]
    [InlineData(0, 0, 0, true, HealthState.Unhealthy)]
    [InlineData(3, 1, 2, false, HealthState.Pending)]
    [InlineData(3, 1, 2, true, HealthState.Unhealthy)]
    [InlineData(3, 0, 3, false, HealthState.Pending)]
    [InlineData(3, 0, 3, true, HealthState.Unhealthy)]
    [InlineData(7, 7, 0, false, HealthState.Healthy)]
    [InlineData(7, 7, 0, true, HealthState.Healthy)]
    [InlineData(1, 1, 0, false, HealthState.Healthy)]
    [InlineData(1, 1, 0, true, HealthState.Healthy)]
    [InlineData(7, 5, 0, false, HealthState.Unhealthy)]
    [InlineData(7, 5, 0, true, HealthState.Unhealthy)]
    [InlineData(1, 0, 0, false, HealthState.Unhealthy)]
    [InlineData(1, 0, 0, true, HealthState.Unhealthy)]
    public void TheBadgeStateEachLevelSaysOfItself(int total, int healthy, int pending, bool hasErrors, HealthState expected) =>
        Assert.Equal(expected, SummaryWords.BadgeState(HealthSummary.Of(total, healthy, pending), hasErrors));

    // ----- CssClass -----

    /// <summary>The summary's CSS class is a named word for each level, not the level's own name lowered: renaming a
    /// level would not rename the style. The four words are the ones the stylesheet matches, and nothing else.</summary>
    [Theory]
    [InlineData(0, 0, 0, "empty")]
    [InlineData(3, 1, 2, "pending")]
    [InlineData(7, 7, 0, "allhealthy")]
    [InlineData(7, 5, 0, "problems")]
    public void TheCssClassEachLevelSaysOfItself(int total, int healthy, int pending, string expected) =>
        Assert.Equal(expected, SummaryWords.CssClass(HealthSummary.Of(total, healthy, pending)));

    /// <summary>The four levels each carry their own class word, so no two levels share one hook in the markup.</summary>
    [Fact]
    public void TheCssClassWordsAreDistinctAcrossTheFourLevels()
    {
        string[] words =
        [
            SummaryWords.CssClass(HealthSummary.Of(0, 0, 0)),
            SummaryWords.CssClass(HealthSummary.Of(3, 1, 2)),
            SummaryWords.CssClass(HealthSummary.Of(7, 7, 0)),
            SummaryWords.CssClass(HealthSummary.Of(7, 5, 0))
        ];

        Assert.Equal(words.Length, words.Distinct(StringComparer.Ordinal).Count());
    }
}
