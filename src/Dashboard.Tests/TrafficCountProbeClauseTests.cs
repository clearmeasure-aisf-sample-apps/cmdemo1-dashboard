namespace Dashboard.Tests;

/// <summary>
/// The traffic sentence's "given up" part reads the probe's own clause (<c>ProbeDefaults.NoAnswerWithin</c>)
/// for the traffic's wait, so a rewording of that clause reaches the traffic button too (#1740).
/// </summary>
public class TrafficCountProbeClauseTests
{
    /// <summary>
    /// The fixture the two given-up tests share (#2932): the same reading, so a rewording of the clause changes both the
    /// way and the count the way reads. A third clause test would make this duplication load-bearing, so the shared
    /// fixture lives here rather than in each test body.
    /// </summary>
    private static TrafficCount FixtureReading() => TrafficCount.From([119, 109, 0, 10, 0]);

    /// <summary>
    /// The shared expected-sentence shape: the sentence a reading with 10 with the clause is said in, so a
    /// rewording of the clause and a change to the reading cannot be mixed.
    /// </summary>
    private static string ExpectedGivenUpSentence(string clause) => $"119 sent, 109 answered, 10 with {clause}";

    [Fact]
    public void TheGivenUpPartIsTheProbeClauseForTheTrafficWait()
    {
        var clause = ProbeDefaults.NoAnswerWithin(TimeSpan.FromSeconds(TrafficPlan.AnswerWithinSeconds));

        Assert.Equal(ExpectedGivenUpSentence(clause), FixtureReading().Counts);
    }

    /// <summary>
    /// The given-up part is said over the wait the plan holds as a duration beside its whole seconds
    /// (<see cref="TrafficPlan.AnswerWithin" />, #1795): the sentence is the probe's clause for that duration, so the
    /// words and the shared wait cannot come apart.
    /// </summary>
    [Fact]
    public void TheGivenUpPartIsTheProbeClauseForThePlansDuration()
    {
        var clause = ProbeDefaults.NoAnswerWithin(TrafficPlan.AnswerWithin);

        Assert.Equal(ExpectedGivenUpSentence(clause), FixtureReading().Counts);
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
        var src = Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard");
        var writers = Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(src, "*.razor", SearchOption.AllDirectories))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(file => File.ReadLines(file).Any(line => !line.TrimStart().StartsWith("///", StringComparison.Ordinal)
                && line.Contains("\"no answer", StringComparison.Ordinal)))
            .Select(Path.GetFileName)
            .ToList();

        Assert.Equal(["ProbeDefaults.cs"], writers);
    }
}
