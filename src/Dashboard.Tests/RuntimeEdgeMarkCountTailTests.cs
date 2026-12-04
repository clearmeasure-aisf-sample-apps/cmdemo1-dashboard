namespace Dashboard.Tests;

/// <summary>
/// #3227: the "&lt;mark text&gt; · &lt;count&gt; &lt;word&gt;" tail of an arrow's text has one owner in
/// <c>RuntimeEdgeMarks</c>, a private <c>WithCount</c>, and its unit words are named private consts.
/// </summary>
public class RuntimeEdgeMarkCountTailTests
{
    private static string Source() => File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimeEdgeMarks.cs")));

    [Theory]
    [InlineData("""private const string ProbesWord = "probes";""")]
    [InlineData("""private const string BackgroundWord = "background";""")]
    public void EachCountWordIsDeclaredOnceAsAPrivateConst(string declaration)
    {
        Assert.Equal(1, MarkupGuards.CountOccurrences(Source(), declaration));
    }

    [Fact]
    public void WithCountIsDeclared()
    {
        Assert.Contains("private static string WithCount(", Source(), StringComparison.Ordinal);
    }

    [Fact]
    public void ThePartSeparatorIsInterpolatedOnlyOnce()
    {
        Assert.Equal(1, MarkupGuards.CountOccurrences(Source(), "{RuntimePayloadBuilder.PartSeparator}"));
    }

    [Theory]
    [InlineData("} probes\"")]
    [InlineData("} background\"")]
    public void NoInlineCountTailRemains(string tail)
    {
        Assert.DoesNotContain(tail, Source(), StringComparison.Ordinal);
    }
}
