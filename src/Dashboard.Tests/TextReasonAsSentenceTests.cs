namespace Dashboard.Tests;

/// <summary>
/// The one owner of turning a detail's words into a sentence of their own (#3226):
/// <c>TextReason.AsSentence</c> capitalises the first letter and closes the words with one full stop, and the probe
/// tile's <c>ProbeDefaults.NoAnswerSentence</c> and the cluster card's <c>ClusterAssessment.Sentence</c> both read it.
/// </summary>
public class TextReasonAsSentenceTests
{
    [Fact]
    public void AsSentenceCapitalisesAndClosesTheNoAnswerClause() =>
        Assert.Equal("No answer within 10 s.", TextReason.AsSentence("no answer within 10 s"));

    [Fact]
    public void AsSentenceOfOneLetterIsThatLetterUpperCaseAndAStop() =>
        Assert.Equal("X.", TextReason.AsSentence("x"));

    [Fact]
    public void CapitalizedOfEmptyWordsIsEmpty() =>
        Assert.Equal(string.Empty, TextReason.Capitalized(string.Empty));

    [Fact]
    public void CapitalizedLeavesAnUpperCaseFirstLetterUnchanged() =>
        Assert.Equal("Login failed", TextReason.Capitalized("Login failed"));

    [Fact]
    public void NoAnswerSentenceReadsAsSentenceOfTheTimeoutClause()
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
    public void ClusterSentenceOfAPaddedStoppedDetailIsOneCapitalisedSentence() =>
        Assert.Equal("Login failed.", ClusterAssessment.Sentence(" login failed. "));
}
