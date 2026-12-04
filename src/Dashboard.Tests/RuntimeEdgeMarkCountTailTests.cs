namespace Dashboard.Tests;

/// <summary>
/// #3227: the "&lt;mark text&gt; · &lt;count&gt; &lt;word&gt;" tail of an arrow's text has one owner in
/// <c>RuntimeEdgeMarks</c>, a private <c>WithCount</c>, and its unit words are named consts beside the other arrow words.
/// </summary>
public class RuntimeEdgeMarkCountTailTests
{
    private static string Source() => File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimeEdgeMarks.cs")));

    [Theory]
    [InlineData("private const string ProbesWord = \"probes\";")]
    [InlineData("private const string BackgroundWord = \"background\";")]
    public void EachUnitWordIsDeclaredOnceAsAPrivateConst(string declaration)
    {
        Assert.Equal(1, MarkupGuards.CountOccurrences(Source(), declaration));
    }

    [Fact]
    public void TheCountTailHasOneOwner()
    {
        var source = Source();

        Assert.Contains("private static string WithCount(", source, StringComparison.Ordinal);
        Assert.Equal(1, MarkupGuards.CountOccurrences(source, "{RuntimePayloadBuilder.PartSeparator}"));
    }

    [Theory]
    [InlineData("} probes\"")]
    [InlineData("} background\"")]
    public void NoArrowTextRetypesItsUnitWordInline(string tail)
    {
        Assert.Equal(0, MarkupGuards.CountOccurrences(Source(), tail));
    }
}
