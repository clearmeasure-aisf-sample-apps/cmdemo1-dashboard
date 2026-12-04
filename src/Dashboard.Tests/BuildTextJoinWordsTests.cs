namespace Dashboard.Tests;

/// <summary>
/// The joins of the "Code" card's words: the <c> in </c> of <see cref="BuildText.Size" />, the <c>: </c> lead of
/// <see cref="BuildText.Tests" /> and <see cref="BuildText.ShareTitle" />, and the <c>the </c> article of
/// <see cref="BuildText.Crap" /> when the limit has no number.
/// </summary>
public sealed class BuildTextJoinWordsTests
{
    [Fact]
    public void SizeJoinsLinesAndFilesWithIn() =>
        Assert.Equal("84,210 lines in 1,203 files", BuildText.Size(new CodeSize(84_210, 1203, [])));

    [Fact]
    public void SizeWithLinesOnlyHasNoJoin() =>
        Assert.Equal("84,210 lines", BuildText.Size(new CodeSize(84_210, null, [])));

    [Fact]
    public void SizeWithFilesOnlyHasNoJoin() =>
        Assert.Equal("1,203 files", BuildText.Size(new CodeSize(null, 1203, [])));

    [Fact]
    public void TestsWithSeveralKindsLeadsWithTheTotalAndColon() =>
        Assert.Equal("1,249: 1,009 unit, 240 integration", BuildText.Tests(new TestCounts(1009, 240, null)));

    [Fact]
    public void TestsWithOneKindHasNoLead() =>
        Assert.Equal("1,009 unit", BuildText.Tests(new TestCounts(1009, null, null)));

    [Fact]
    public void ShareTitleLeadsTheLineCountWithColon() =>
        Assert.Equal("C#: 1,234 lines, 73 %", BuildText.ShareTitle(new LanguageShare("C#", 1234, 73, 1)));

    [Fact]
    public void CrapWithoutThresholdSaysOverTheThreshold() =>
        Assert.Equal("worst 41, 3 methods over the threshold", BuildText.Crap(new CrapFacts(41, null, 3)));

    [Fact]
    public void CrapWithThresholdHasNoArticle() =>
        Assert.Equal("worst 41, 3 methods over 30", BuildText.Crap(new CrapFacts(41, 30, 3)));
}
