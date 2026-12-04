namespace Dashboard.Tests;

/// <summary>
/// The "capitalised and full-stopped sentence" has one owner, <see cref="TextReason.AsSentence"/> (#3226), that
/// <see cref="ProbeDefaults.NoAnswerSentence"/> and <c>ClusterAssessment.Sentence</c> both read.
/// </summary>
public class TextReasonAsSentenceTests
{
    [Fact]
    public void AsSentenceCapitalisesAndFullStopsTheTimeoutClause()
    {
        Assert.Equal("No answer within 10 s.", TextReason.AsSentence("no answer within 10 s"));
    }

    [Fact]
    public void AsSentenceOfOneLetterIsThatCapitalAndAStop()
    {
        Assert.Equal("X.", TextReason.AsSentence("x"));
    }

    [Fact]
    public void CapitalizedOfEmptyIsEmpty()
    {
        Assert.Equal(string.Empty, TextReason.Capitalized(string.Empty));
    }

    [Fact]
    public void CapitalizedLeavesAnUpperCaseFirstLetterUnchanged()
    {
        Assert.Equal("Login failed", TextReason.Capitalized("Login failed"));
    }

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
    public void ClusterSentenceOfNothingToSayIsNull(string? detail)
    {
        Assert.Null(ClusterAssessment.Sentence(detail));
    }

    [Fact]
    public void ClusterSentenceTrimsCapitalisesAndFullStopsOnce()
    {
        Assert.Equal("Login failed.", ClusterAssessment.Sentence(" login failed. "));
    }
}
