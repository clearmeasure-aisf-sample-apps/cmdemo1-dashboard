using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// The failure sentences a probe says, named once on <c>ProbeDefaults</c> (#2520): the node's <c>NodeProber</c> used
/// to hand them by private consts, so a rewording could not be shared the way <see cref="ProbeDefaultsNotReadableTests" />
/// holds the readers' shared clause. <c>Dashboard.csproj</c> declares <c>InternalsVisibleTo</c> for
/// <c>Dashboard.Tests</c>, so the tests reference the internal <c>Dashboard.Health.ProbeDefaults</c> directly and
/// write <c>ProbeDefaults.NodeNotReadable</c>, <c>ProbeDefaults.NothingAnswers</c> and
/// <c>ProbeDefaults.NoAnswerSentence(...)</c> as the app does.
/// </summary>
public class ProbeDefaultsFailureSentenceTests
{
    /// <summary>The two sentence consts are consts of the app, not properties or reads: they are literal on the
    /// internal <c>ProbeDefaults</c> type.</summary>
    [Fact]
    public void TheFailureSentencesAreConstsOnTheAppType()
    {
        Assert.True(typeof(ProbeDefaults).GetField(nameof(ProbeDefaults.NodeNotReadable), System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!.IsLiteral, "NodeNotReadable is a const.");
        Assert.True(typeof(ProbeDefaults).GetField(nameof(ProbeDefaults.NothingAnswers), System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!.IsLiteral, "NothingAnswers is a const.");
    }

    [Fact]
    public void TheNodeNotReadableSentenceIsTheWordsTheProbeSays()
    {
        Assert.Equal(
            "The browser could not read an answer: the network failed, or the node does not allow this origin (CORS).",
            ProbeDefaults.NodeNotReadable);
    }

    [Fact]
    public void TheNothingAnswersSentenceIsTheWordsTheProbeSays()
    {
        Assert.Equal(
            "The browser got no answer: the network failed, or nothing answers at the address.",
            ProbeDefaults.NothingAnswers);
    }

    [Fact]
    public void TheNoAnswerSentenceCapitalisesAndFullStopsTheTimeoutClause()
    {
        Assert.Equal("No answer within 10 s.", ProbeDefaults.NoAnswerSentence(TimeSpan.FromSeconds(10)));
        Assert.Equal("No answer within 2 s.", ProbeDefaults.NoAnswerSentence(TimeSpan.FromSeconds(2)));
    }

    /// <summary>The runtime reader's timeout sentence names the address it asked for and says it did not answer in
    /// time: the whole sentence, full-stopped, the way the version card says its own timeout.</summary>
    [Fact]
    public void TheDidNotAnswerInTimeSentenceNamesTheAddressAndSaysItDidNotAnswerInTime()
    {
        var address = new Uri("https://repo.example.net/diagrams/1.0.42.json");

        Assert.Equal("https://repo.example.net/diagrams/1.0.42.json did not answer in time.", ProbeDefaults.DidNotAnswerInTime(address));

        var other = new Uri("https://ca-demo-tdd-ui.graybush-1.southcentralus.azurecontainerapps.io");

        Assert.Equal("https://ca-demo-tdd-ui.graybush-1.southcentralus.azurecontainerapps.io/ did not answer in time.", ProbeDefaults.DidNotAnswerInTime(other));
    }

    /// <summary>The failure sentences are spelled once in the app: the <c>ProbeDefaults</c> that names them is the
    /// only file of <c>src/Dashboard</c> that says the words, the way
    /// <see cref="ProbeDefaultsNotReadableTests.TheNotReadableClauseIsSpelledOnceInTheApp" /> holds the not-readable
    /// clause to its one writer - a probe that types a sentence by hand again is a copy the test sees.</summary>
    [Fact]
    public void TheFailureSentencesAreSpelledOnceInTheApp()
    {
        var src = Path.Combine(RepoRoot(), "src", "Dashboard");

        foreach (var body in new[] { ProbeDefaults.NodeNotReadable, ProbeDefaults.NothingAnswers })
        {
            var writers = Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
                .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                    && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
                .Where(file => File.ReadLines(file).Any(line => !line.TrimStart().StartsWith("///", StringComparison.Ordinal)
                    && line.Contains(body, StringComparison.Ordinal)))
                .Select(Path.GetFileName)
                .ToList();

            var expected = new[] { "ProbeDefaults.cs" };
            Assert.Equal(expected, writers);
        }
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
