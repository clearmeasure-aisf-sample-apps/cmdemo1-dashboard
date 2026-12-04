namespace Dashboard.Tests;

/// <summary>
/// Pins how <see cref="HealthDetailText.Brief" /> finds the first sentence (cut at the first stop followed by a space,
/// otherwise trailing stops trimmed) and when it falls back to the ellipsis cut of the full text (#3248).
/// </summary>
public class HealthDetailTextBriefSentenceTests
{
    [Fact]
    public void BriefFirstSentenceFitsReturnsFirstSentenceWithoutItsStop()
    {
        Assert.Equal("Login failed", HealthDetailText.Brief("Login failed. Retry later.", 20));
    }

    [Fact]
    public void BriefNoSentenceBreakWithTrailingStopsTrimsTheStops()
    {
        Assert.Equal("Login failed", HealthDetailText.Brief("Login failed..", 20));
    }

    [Fact]
    public void BriefFirstSentenceLongerThanLengthCutsTheFullTextWithEllipsis()
    {
        var brief = HealthDetailText.Brief("Database connection refused. Retry later.", 10);

        Assert.Equal("Database…", brief);
        Assert.EndsWith(Ellipsis.Mark, brief);
        Assert.InRange(brief.Length, 1, 10);
    }

    [Fact]
    public void BriefFirstSentenceOneLongerThanLengthCutsTheFullTextNotTheSentence()
    {
        Assert.Equal("Login…", HealthDetailText.Brief("Login fail. Retry later.", 6));
    }

    [Fact]
    public void BriefStopInsideAWordIsNotASentenceBreak()
    {
        Assert.Equal("v1.2 failed", HealthDetailText.Brief("v1.2 failed", 20));
    }

    [Fact]
    public void BriefTextExactlyLengthLongReturnsItWhole()
    {
        const string text = "Database unreachable";

        Assert.Equal(text, HealthDetailText.Brief(text, text.Length));
    }
}
