namespace Dashboard.Tests;

/// <summary>
/// The sentence words of <see cref="TrafficCount.Status" /> and <see cref="TrafficCount.Ended" /> are named (#3075):
/// the end sentence begins with the subject <see cref="TrafficPlan.TrafficWord" /> owns, the same one the start
/// sentence of <see cref="TrafficPlan.Started" /> begins with, and the status line joins its clauses with
/// <see cref="TooltipClauses.ClauseSeparator" />. The words the panel says are unchanged.
/// </summary>
public class TrafficCountSentenceWordsTests
{
    private static readonly TrafficCount Finished = new(118, 118, 0, 0, Sending: false);

    [Fact]
    public void TheSubjectWordIsTraffic()
    {
        Assert.Equal("Traffic", TrafficPlan.TrafficWord);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheEndSentenceAndTheStartSentenceBeginWithTheSameSubject(bool stopped)
    {
        var plan = new TrafficPlan("uat", [new Uri("https://uat.example.net")], ["web at x.azurefd.net"]);
        const string subject = TrafficPlan.TrafficWord + " ";

        Assert.StartsWith(subject, Finished.Ended(stopped), StringComparison.Ordinal);
        Assert.StartsWith(subject, plan.Started(TrafficRun.Default), StringComparison.Ordinal);
    }

    [Fact]
    public void ASendingStatusJoinsItsClausesWithTheTooltipClauseSeparator()
    {
        var count = new TrafficCount(10, 8, 0, 0, Sending: true);

        Assert.Equal($"{count.Counts}{TooltipClauses.ClauseSeparator}12 {TimeText.SecondsUnit} left.", count.Status(12));
    }

    [Fact]
    public void AWaitingStatusJoinsItsClausesWithTheTooltipClauseSeparator()
    {
        var count = new TrafficCount(10, 8, 0, 0, Sending: false);

        Assert.Equal($"{count.Counts}{TooltipClauses.ClauseSeparator}waiting for their answers.", count.Status(0));
    }

    [Fact]
    public void TheSentencesSayTheSameWordsAsBefore()
    {
        Assert.Equal("Done: 118 sent, 118 answered.", Finished.Status(0));
        Assert.Equal("Traffic stopped: 118 sent, 118 answered", Finished.Ended(stopped: true));
        Assert.Equal("Traffic ended: 118 sent, 118 answered", Finished.Ended(stopped: false));
    }

    /// <summary>The literal <c>"; "</c> is spelled in TooltipClauses.cs and not in TrafficCount.cs.</summary>
    [Fact]
    public void TrafficCountReadsTheClauseSeparatorInsteadOfTypingIt()
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Health", "TrafficCount.cs")));

        Assert.Contains("TooltipClauses.ClauseSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"; \"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"Traffic ", source, StringComparison.Ordinal);
    }
}
