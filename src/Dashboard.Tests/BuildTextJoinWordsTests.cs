namespace Dashboard.Tests;

/// <summary>
/// The joins between the words of the "Code" card: the <c> in </c> of <see cref="BuildText.Size" />, the <c>: </c>
/// label lead of <see cref="BuildText.Tests" /> and <see cref="BuildText.ShareTitle" />, and the <c>the </c> article
/// of <see cref="BuildText.Crap" />'s limit without a number.
/// </summary>
public sealed class BuildTextJoinWordsTests
{
    [Fact]
    public void SizeJoinsLinesAndFilesWithIn() =>
        Assert.Equal("84,210 lines in 1,203 files", BuildText.Size(new CodeSize(84_210, 1203, [])));

    [Fact]
    public void SizeWithLinesOnlyHasNoInJoin() =>
        Assert.Equal("84,210 lines", BuildText.Size(new CodeSize(84_210, null, [])));

    [Fact]
    public void SizeWithFilesOnlyHasNoInJoin() =>
        Assert.Equal("1,203 files", BuildText.Size(new CodeSize(null, 1203, [])));

    [Fact]
    public void TestsWithTwoKindsLeadsWithTheTotalAndAColon() =>
        Assert.Equal("1,249: 1,009 unit, 240 integration", BuildText.Tests(new TestCounts(1009, 240, null)));

    [Fact]
    public void TestsWithOneKindHasNoLabelLead()
    {
        var text = BuildText.Tests(new TestCounts(null, 240, null));

        Assert.Equal("240 integration", text);
        Assert.DoesNotContain(": ", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ShareTitleLeadsTheLinesWithTheNameAndAColon() =>
        Assert.Equal("C#: 1,234 lines, 73 %", BuildText.ShareTitle(new LanguageShare("C#", 1234, 73, 1)));

    [Fact]
    public void CrapWithoutAThresholdSaysTheArticle() =>
        Assert.Equal("worst 41, 3 methods over the threshold", BuildText.Crap(new CrapFacts(41, null, 3)));

    [Fact]
    public void CrapWithAThresholdHasNoArticle()
    {
        var text = BuildText.Crap(new CrapFacts(41, 30, 3));

        Assert.Equal("worst 41, 3 methods over 30", text);
        Assert.DoesNotContain("the ", text, StringComparison.Ordinal);
    }
}
