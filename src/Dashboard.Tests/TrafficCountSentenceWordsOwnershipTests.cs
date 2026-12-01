namespace Dashboard.Tests;

/// <summary>
/// The status line and end sentence of <see cref="TrafficCount"/> are built from named words (#3075): the clauses of
/// the status line join with <see cref="TooltipClauses.ClauseSeparator"/>, and the end sentence begins with the same
/// subject, <see cref="TrafficPlan.TrafficWord"/>, that the start sentence of <see cref="TrafficPlan.Started"/> does.
/// </summary>
public class TrafficCountSentenceWordsOwnershipTests
{
    private static readonly TrafficPlan Plan = new("UAT", [new Uri("https://x.azurefd.net/")], ["web at x.azurefd.net"]);

    [Fact]
    public void TheStartAndEndSentencesOfARunBeginWithTheSameSubject()
    {
        var count = new TrafficCount(Sent: 118, Answered: 118, Failed: 0, Unanswered: 0, Sending: false);
        const string subject = TrafficPlan.TrafficWord + " ";

        Assert.Equal("Traffic", TrafficPlan.TrafficWord);
        Assert.StartsWith(subject, Plan.Started(TrafficRun.Default), StringComparison.Ordinal);
        Assert.StartsWith(subject, count.Ended(stopped: true), StringComparison.Ordinal);
        Assert.StartsWith(subject, count.Ended(stopped: false), StringComparison.Ordinal);
    }

    [Fact]
    public void ASendingStatusJoinsItsClausesWithTheTooltipClauseSeparator()
    {
        var count = new TrafficCount(Sent: 119, Answered: 99, Failed: 0, Unanswered: 0, Sending: true);

        Assert.Equal(
            $"{count.Counts}{TooltipClauses.ClauseSeparator}42 {TimeText.SecondsUnit} left.",
            count.Status(42));
    }

    [Fact]
    public void AWaitingStatusJoinsItsClausesWithTheTooltipClauseSeparator()
    {
        var count = new TrafficCount(Sent: 119, Answered: 99, Failed: 0, Unanswered: 0, Sending: false);

        Assert.Equal(
            $"{count.Counts}{TooltipClauses.ClauseSeparator}waiting for their answers.",
            count.Status(0));
    }

    [Fact]
    public void TheSentenceBuildersTypeNoWordsInline()
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Health", "TrafficCount.cs")));

        Assert.DoesNotContain("\"Traffic ", source, StringComparison.Ordinal);
        Assert.Equal(1, MarkupGuards.CountOccurrences(source, "\"Done: \""));
        Assert.Contains("DoneLead = \"Done: \"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"; \"", source, StringComparison.Ordinal);
        Assert.Contains("TrafficPlan.TrafficWord", source, StringComparison.Ordinal);
        Assert.Contains("TooltipClauses.ClauseSeparator", source, StringComparison.Ordinal);
    }
}
