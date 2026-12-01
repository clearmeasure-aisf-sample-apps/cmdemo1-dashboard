namespace Dashboard.Tests;

/// <summary>
/// The sentences of <see cref="TrafficCount.Status" /> and <see cref="TrafficCount.Ended" /> are built from named
/// words (#3075): the clause separator is the one <see cref="TooltipClauses.ClauseSeparator" /> owns, and the
/// subject of the end sentence is the one <see cref="TrafficPlan.TrafficWord" /> owns, which the start sentence of
/// <see cref="TrafficPlan.Started" /> begins with too. The words the panel says are unchanged.
/// </summary>
public class TrafficCountSentenceWordsOwnershipTests
{
    private static TrafficPlan Plan() => new("uat", [new Uri("https://uat.example.net")], ["ui at uat.example.net"]);

    [Fact]
    public void TrafficWordIsTraffic()
    {
        Assert.Equal("Traffic", TrafficPlan.TrafficWord);
    }

    /// <summary>The start and the end sentence of one run begin with the same subject, <c>Traffic </c>.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EndedAndStartedBeginWithTheSameTrafficSubject(bool stopped)
    {
        const string subject = TrafficPlan.TrafficWord + " ";
        var ended = new TrafficCount(118, 118, 0, 0, Sending: false).Ended(stopped);
        var started = Plan().Started(TrafficRun.Default);

        Assert.StartsWith(subject, ended, StringComparison.Ordinal);
        Assert.StartsWith(subject, started, StringComparison.Ordinal);
    }

    /// <summary>A sending reading joins its numbers and the seconds left with the tooltip clause separator.</summary>
    [Fact]
    public void SendingStatusJoinsItsClausesWithTheTooltipClauseSeparator()
    {
        var count = new TrafficCount(20, 18, 0, 0, Sending: true);

        Assert.Equal(
            $"20 sent, 18 answered, 2 on their way{TooltipClauses.ClauseSeparator}40 {TimeText.SecondsUnit} left.",
            count.Status(40));
    }

    /// <summary>A reading that waits for its answers joins its numbers and the wait with the same separator.</summary>
    [Fact]
    public void WaitingStatusJoinsItsClausesWithTheTooltipClauseSeparator()
    {
        var count = new TrafficCount(5, 3, 0, 0, Sending: false);

        Assert.Equal($"5 sent, 3 answered, 2 on their way{TooltipClauses.ClauseSeparator}waiting for their answers.", count.Status(0));
    }

    /// <summary>The literal <c>"; "</c> is spelled in TooltipClauses.cs and no longer in TrafficCount.cs.</summary>
    [Fact]
    public void SemicolonSpaceLiteralIsNoLongerSpelledByTrafficCount()
    {
        var files = TestPaths.FilesSaying("\"; \"", null, "cs");

        Assert.Contains("TooltipClauses.cs", files);
        Assert.DoesNotContain("TrafficCount.cs", files);
    }

    /// <summary>The <c>Traffic </c> subject is typed once, in TrafficPlan.cs, and not in TrafficCount.cs.</summary>
    [Fact]
    public void TrafficSubjectIsSpelledByTrafficPlanNotByTrafficCount()
    {
        var files = TestPaths.FilesSaying("\"Traffic", null, "cs");

        Assert.Contains("TrafficPlan.cs", files);
        Assert.DoesNotContain("TrafficCount.cs", files);
    }
}
