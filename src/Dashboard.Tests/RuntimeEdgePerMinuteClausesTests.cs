using System.Text.RegularExpressions;

namespace Dashboard.Tests;

/// <summary>
/// #3052: the per-minute clauses of the edge tooltips have one home each in <c>RuntimeEdgeMarks</c>, beside the
/// counting words, and no <c>PerMinute</c> call passes a string literal as its second argument.
/// </summary>
public class RuntimeEdgePerMinuteClausesTests
{
    private static readonly (string Name, string Text)[] Clauses =
    [
        ("NotCountedApartClause", "the web app counts its outgoing HTTP calls as one number, and it has more than one dependency."),
        ("NoOriginReportsClause", "no origin reports them."),
        ("OriginsSumClause", "the sum of what its origins counted from Front Door."),
        ("CountedByAppClause", "counted by the web app."),
        ("ReportsNoneClause", "the web app reports none."),
        ("SqlNotCountedClause", "this page does not count a container app's SQL commands.")
    ];

    private static string Source() => File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimeEdgeMarks.cs")));

    [Theory]
    [MemberData(nameof(ClauseData))]
    public void EachClauseTextAppearsExactlyOnce(string name, string text)
    {
        var source = Source();

        Assert.Equal(1, MarkupGuards.CountOccurrences(source, text));
        Assert.Contains($"private const string {name} = ", source, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(ClauseData))]
    public void EachClauseIsDeclaredAsAPrivateConstWithItsName(string name, string text)
    {
        Assert.Matches($"""private const string {name} = "{Regex.Escape(text)}";""", Source());
    }

    [Fact]
    public void NoPerMinuteCallPassesAStringLiteral()
    {
        Assert.DoesNotMatch(@"PerMinute\(\w+, """, Source());
    }

    [Fact]
    public void TheNoOriginTooltipStillEndsWithItsSentence()
    {
        Assert.Contains("PerMinute(CallsWord, NoOriginReportsClause)", Source(), StringComparison.Ordinal);
    }

    [Fact]
    public void TheMoreThanOneDependencyTooltipStillEndsWithItsSentence()
    {
        Assert.Contains("PerMinute(CallsWord, NotCountedApartClause)", Source(), StringComparison.Ordinal);
    }

    public static TheoryData<string, string> ClauseData()
    {
        var data = new TheoryData<string, string>();
        foreach (var (name, text) in Clauses)
        {
            data.Add(name, text);
        }
        return data;
    }
}
