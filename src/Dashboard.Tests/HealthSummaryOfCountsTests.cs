namespace Dashboard.Tests;

/// <summary>
/// The checked factory <see cref="HealthSummary.Of(int,int,int)" /> of <see cref="HealthSummary" />, the one way a
/// summary is made out of the three counts a round counted out of its answers, declared in
/// <c>src/Dashboard/Health/HealthSummary.cs</c>: it checks the counts the way the constructor checks them and
/// returns a summary whose <c>Total</c>, <c>Healthy</c> and <c>Pending</c> are the arguments it was given, whose
/// <c>NotHealthy</c> is subtracted from them, and whose <c>Level</c> is the one the current constructor falls on
/// for the same counts.
/// <para>
/// The counts are pinned where they are used: <see cref="HealthSummaryTests" /> pins the level, the words and
/// <c>NotHealthy</c> for every combination a round produces, and <see cref="HealthSummaryEdgeCaseTests" /> pins the
/// boundary counts and the refusal - the exact parameter names the constructor gives the counts a round could never
/// produce in <see cref="HealthSummaryEdgeCaseTests.TheConstructorRefusesTheCountsARoundCouldNeverProduce" />.
/// </para>
/// <para>
/// What those leave to the factory itself is pinned here, and only that: the valid triples - from the empty
/// topology to the largest count there is, healthy throughout - come out of the factory unchanged, with their
/// difference subtracted from them and their level fallen out of the three; and the impossible triples die in the
/// factory the way they die in the constructor, with the same exception and the same name for the argument that is
/// not a count a round could have counted out - a negative part, a part past the total with nothing negative behind
/// it, and the rows at the ends of <see cref="int" /> whose sum overflows rather than standing under the total.
/// </para>
/// <para>
/// Nothing here reaches the network and nothing asks a clock what time it is: every count is one the test brings.
/// </para>
/// </summary>
public class HealthSummaryOfCountsTests
{
    // ----- the valid triples come out of the factory unchanged

    /// <summary>The factory makes a summary of the counts it was given: the total, the healthy count and the pending
    /// count stand where the arguments stood, <c>NotHealthy</c> is what is left of them, and the level is the one the
    /// counts fall on - an empty total, a problem among the counts, a pending check, or everything healthy.</summary>
    [Theory]
    // From the empty topology to the largest count there is, healthy throughout.
    [InlineData(0, 0, 0, SummaryLevel.Empty)]
    [InlineData(7, 5, 2, SummaryLevel.Pending)]
    [InlineData(7, 7, 0, SummaryLevel.AllHealthy)]
    [InlineData(7, 0, 3, SummaryLevel.Problems)]
    [InlineData(int.MaxValue, int.MaxValue, 0, SummaryLevel.AllHealthy)]
    public void TheFactoryReturnsASummaryOfTheCountsItWasGiven(int total, int healthy, int pending, SummaryLevel expectedLevel)
    {
        var summary = HealthSummary.Of(total, healthy, pending);

        Assert.Equal(total, summary.Total);
        Assert.Equal(healthy, summary.Healthy);
        Assert.Equal(pending, summary.Pending);
        Assert.Equal(total - healthy - pending, summary.NotHealthy);
        Assert.Equal(expectedLevel, summary.Level);
    }

    // ----- the factory refuses the counts a round could never produce

    /// <summary>The factory refuses the counts a round could never produce and names the argument that is not a
    /// count a round could have counted out, the names the constructor pins in
    /// <see cref="HealthSummaryEdgeCaseTests.TheConstructorRefusesTheCountsARoundCouldNeverProduce" />: a negative
    /// total, a negative healthy count, a negative pending count, a healthy and pending count past the total -
    /// including the rows at the ends of <see cref="int" /> whose sum overflows rather than standing under the
    /// total - and the one row whose negative part is the healthy count.</summary>
    [Theory]
    [InlineData(-1, 0, 0, "total")]
    [InlineData(1, -2, 0, "healthy")]
    [InlineData(1, 0, -3, "pending")]
    [InlineData(10, 20, 5, "pending")]
    [InlineData(0, 2, 1, "pending")]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue, "pending")]
    [InlineData(1, int.MaxValue, int.MaxValue, "pending")]
    [InlineData(int.MaxValue, int.MinValue, 0, "healthy")]
    public void TheFactoryRefusesTheCountsARoundCouldNeverProduce(int total, int healthy, int pending, string paramName)
    {
        var fault = Assert.Throws<ArgumentOutOfRangeException>(() => HealthSummary.Of(total, healthy, pending));

        Assert.Equal(paramName, fault.ParamName);
    }
}
