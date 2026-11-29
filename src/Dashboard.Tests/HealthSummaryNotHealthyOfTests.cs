namespace Dashboard.Tests;

/// <summary>
/// The not-healthy count is whatever is neither healthy nor pending, said once on <c>HealthSummary.NotHealthy</c> and
/// read from both sides of the header - <c>Level</c> weighs it against, and <c>SummaryWords.Text</c> reads it from the
/// summary and prints it in the Problems sentence. These tests pin the rule through the public API, so a rename or
/// signature change is a compile error here.
/// </summary>
public class HealthSummaryNotHealthyOfTests
{
    /// <summary>The rest, for the ordinary counts: whatever is neither healthy nor pending.</summary>
    [Theory]
    [InlineData(5, 2, 1, 2)]
    [InlineData(0, 0, 0, 0)]
    [InlineData(1, 0, 0, 1)]
    [InlineData(7, 7, 0, 0)]
    [InlineData(3, 1, 1, 1)]
    public void NotHealthyOfReturnsTheRestForOrdinaryCounts(int total, int healthy, int pending, int expected) =>
        Assert.Equal(expected, HealthSummary.Of(total, healthy, pending).NotHealthy);

    /// <summary>The rule is the plain subtraction: the arithmetic of <c>HealthSummary.NotHealthy</c> is pinned
    /// against the hand-computed remainder of the same counts, so no other formula can sneak in.</summary>
    [Theory]
    [InlineData(5, 2, 1, 2)]
    [InlineData(0, 0, 0, 0)]
    [InlineData(1, 0, 0, 1)]
    [InlineData(100, 30, 10, 60)]
    public void TheNotHealthyRuleIsThePlainSubtraction(int total, int healthy, int pending, int expected) =>
        Assert.Equal(expected, HealthSummary.Of(total, healthy, pending).NotHealthy);

    /// <summary>The property is the rule: for the same counts, <c>HealthSummary.Of(t, h, p).NotHealthy</c>
    /// equals <c>t - h - p</c>, so the badge's level and the count it weighs cannot drift.</summary>
    [Theory]
    [InlineData(5, 2, 1, 2)]
    [InlineData(0, 0, 0, 0)]
    [InlineData(1, 0, 0, 1)]
    [InlineData(7, 7, 0, 0)]
    [InlineData(3, 1, 1, 1)]
    [InlineData(10, 3, 1, 6)]
    [InlineData(100, 30, 10, 60)]
    public void TheNotHealthyPropertyMatchesTheSubtractionForTheSameCounts(int total, int healthy, int pending, int expected)
    {
        var summary = HealthSummary.Of(total, healthy, pending);

        Assert.Equal(expected, summary.NotHealthy);
    }

    /// <summary>The Problems sentence the header prints starts with the very count the rule owns, followed by
    /// <c>" of "</c>, and ends with the level's own saying: the number the badge decides on is the number the
    /// sentence says out loud.</summary>
    [Theory]
    [InlineData(5, 2, 1)]
    [InlineData(1, 0, 0)]
    [InlineData(100, 30, 10)]
    public void TheProblemsSentenceStartsWithNotHealthyOfFollowedByOf(int total, int healthy, int pending)
    {
        var summary = HealthSummary.Of(total, healthy, pending);
        var sentence = SummaryWords.Text(summary);

        Assert.StartsWith($"{summary.NotHealthy} of ", sentence);
        Assert.EndsWith(" not healthy", sentence);
    }
}
