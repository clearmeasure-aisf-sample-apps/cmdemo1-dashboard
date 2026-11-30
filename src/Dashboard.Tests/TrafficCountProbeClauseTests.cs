namespace Dashboard.Tests;

/// <summary>
/// The traffic sentence's "given up" part reads the probe's own clause (<c>ProbeDefaults.NoAnswerWithin</c>)
/// for the traffic's wait, so a rewording of that clause reaches the traffic button too (#1740).
/// </summary>
public class TrafficCountProbeClauseTests
{
    [Fact]
    public void TheGivenUpPartIsTheProbeClauseForTheTrafficWait()
    {
        var clause = ProbeDefaults.NoAnswerWithin(TimeSpan.FromSeconds(TrafficPlan.AnswerWithinSeconds));

        Assert.Equal($"119 sent, 109 answered, 10 with {clause}", TrafficCount.From([119, 109, 0, 10, 0]).Counts);
    }

    /// <summary>
    /// The given-up part is said over the wait the plan holds as a duration beside its whole seconds
    /// (<see cref="TrafficPlan.AnswerWithin"/>, #1795): the sentence is the probe's clause for that duration, so the
    /// words and the shared wait cannot come apart.
    /// </summary>
    [Fact]
    public void TheGivenUpPartIsTheProbeClauseForThePlansDuration()
    {
        var clause = ProbeDefaults.NoAnswerWithin(TrafficPlan.AnswerWithin);

        Assert.Equal($"119 sent, 109 answered, 10 with {clause}", TrafficCount.From([119, 109, 0, 10, 0]).Counts);
    }

    /// <summary>
    /// The words the clause is built from are spelled once in the app (#2455): the only production line that starts a
    /// string literal with the words (a quote right before them, which rules out the longer sentences that merely
    /// contain them) is the const in <c>ProbeDefaults.cs</c>. The timeout form the clause reads in
    /// (<c>ProbeDefaults.NoAnswerWithin</c>) is built from that const, so a tile or a reader that types the phrase by
    /// hand again is a copy this test sees.
    /// </summary>
    [Fact]
    public void TheNoAnswerWordsAreWrittenOnceInTheApp()
    {
        Assert.Equal(["ProbeDefaults.cs"], TestPaths.FilesSaying("\"no answer", extensions: ["cs", "razor"]));
    }
}
