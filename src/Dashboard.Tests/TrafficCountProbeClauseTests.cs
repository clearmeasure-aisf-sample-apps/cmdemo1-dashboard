using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The traffic sentence's "given up" part reads the probe's own clause (<c>ProbeDefaults.NoAnswerWithin</c>)
/// for the traffic's wait, so a rewording of that clause reaches the traffic button too (#1740). <c>ProbeDefaults</c>
/// is internal, so the clause is reached by reflection, as <see cref="ProbeDefaultsEdgeCaseTests" /> does.
/// </summary>
public class TrafficCountProbeClauseTests
{
    [Fact]
    public void TheGivenUpPartIsTheProbeClauseForTheTrafficWait()
    {
        var type = typeof(NodeProber).Assembly.GetType("Dashboard.Health.ProbeDefaults", throwOnError: true)!;
        var method = type.GetMethod("NoAnswerWithin", BindingFlags.Public | BindingFlags.Static, [typeof(TimeSpan)])!;
        var clause = (string)method.Invoke(null, [TimeSpan.FromSeconds(TrafficPlan.AnswerWithinSeconds)])!;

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
        var type = typeof(NodeProber).Assembly.GetType("Dashboard.Health.ProbeDefaults", throwOnError: true)!;
        var method = type.GetMethod("NoAnswerWithin", BindingFlags.Public | BindingFlags.Static, [typeof(TimeSpan)])!;
        var clause = (string)method.Invoke(null, [TrafficPlan.AnswerWithin])!;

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
        var src = Path.Combine(RepoRoot(), "src", "Dashboard");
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

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Dashboard.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Dashboard.sln not found above the test output.");
    }
}
