namespace Dashboard.Tests;

/// <summary>
/// <see cref="TextReason.AsSentence" /> is the one owner of turning trimmed words into a sentence of their own
/// (capital first letter, one closing full stop), and both <see cref="ProbeDefaults.NoAnswerSentence" /> and
/// <c>ClusterAssessment.Sentence</c> read it (#3226). The app declares <c>InternalsVisibleTo</c> for the test
/// assembly, so the tests reach the internals directly.
/// </summary>
public class TextReasonAsSentenceTests
{
    [Fact]
    public void AsSentenceCapitalisesAndFullStopsTheWords() =>
        Assert.Equal("No answer within 10 s.", TextReason.AsSentence("no answer within 10 s"));

    [Fact]
    public void AsSentenceOfOneLetterIsThatCapitalAndAStop() =>
        Assert.Equal("X.", TextReason.AsSentence("x"));

    [Fact]
    public void CapitalizedOfEmptyWordsIsEmpty() =>
        Assert.Equal(string.Empty, TextReason.Capitalized(string.Empty));

    [Fact]
    public void CapitalizedLeavesAnUpperCaseFirstLetterUnchanged() =>
        Assert.Equal("Login failed", TextReason.Capitalized("Login failed"));

    [Fact]
    public void NoAnswerSentenceReadsAsSentenceOfNoAnswerWithin()
    {
        var timeout = TimeSpan.FromSeconds(10);

        Assert.Equal(TextReason.AsSentence(ProbeDefaults.NoAnswerWithin(timeout)), ProbeDefaults.NoAnswerSentence(timeout));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" . ")]
    public void ClusterSentenceOfNothingToSayIsNull(string? detail) =>
        Assert.Null(ClusterAssessment.Sentence(detail));

    [Fact]
    public void ClusterSentenceTrimsThenSaysTheWordsAsASentence() =>
        Assert.Equal("Login failed.", ClusterAssessment.Sentence(" login failed. "));
}
