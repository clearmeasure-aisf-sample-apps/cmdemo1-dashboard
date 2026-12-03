namespace Dashboard.Tests;

/// <summary>
/// Pins the words of <see cref="HealthDetailText.Title" />, the tooltip of a health-check mark, now that it names its
/// duration lead and its sentence end as consts and joins its sentences with
/// <see cref="TooltipClauses.SentenceSeparator" /> (#3184): the text it says is unchanged, byte for byte.
/// </summary>
public class HealthDetailTextTitleWordsTests
{
    /// <summary>An entry with its own words and a duration says three sentences.</summary>
    [Fact]
    public void AnEntryWithADescriptionAndADurationSaysAllThreeSentences() =>
        Assert.Equal(
            "DataAccess: Healthy. Database connection successful. Took 42.1 ms.",
            HealthDetailText.Title(new HealthCheckEntry("DataAccess", CheckState.Healthy, "Database connection successful", 42.1)));

    /// <summary>A description that already ends in a stop does not get a second one.</summary>
    [Fact]
    public void ADescriptionEndingInAStopDoesNotGetASecondOne()
    {
        var title = HealthDetailText.Title(new HealthCheckEntry("DataAccess", CheckState.Healthy, "Database connection successful."));

        Assert.Equal("DataAccess: Healthy. Database connection successful.", title);
        Assert.DoesNotContain("..", title, StringComparison.Ordinal);
    }

    /// <summary>An entry with no words and no duration says only its headline.</summary>
    [Fact]
    public void AnEntryWithNoDescriptionAndNoDurationSaysOnlyItsHeadline() =>
        Assert.Equal("DataAccess: Unhealthy.", HealthDetailText.Title(new HealthCheckEntry("DataAccess", CheckState.Unhealthy)));

    /// <summary>The sentences of the tooltip are joined with <see cref="TooltipClauses.SentenceSeparator" />.</summary>
    [Fact]
    public void TheSentencesAreJoinedWithTheTooltipSentenceSeparator()
    {
        const char separator =TooltipClauses.SentenceSeparator;

        Assert.Equal(
            $"LlmGateway: Degraded.{separator}Slow.{separator}Took 1.2 s.",
            HealthDetailText.Title(new HealthCheckEntry("LlmGateway", CheckState.Degraded, "Slow", 1234)));
    }

    /// <summary>The source of the tooltip no longer types its own bare <c>' '</c> join, nor its <c>"Took "</c> lead inline.</summary>
    [Fact]
    public void TheTitleReadsItsNamedWordsInsteadOfTypingThem()
    {
        var text = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src/Dashboard/Health/HealthDetail.cs"));

        Assert.DoesNotContain("string.Join(' '", text, StringComparison.Ordinal);
        Assert.DoesNotContain("$\"Took ", text, StringComparison.Ordinal);
        Assert.Contains("private const char SentenceSeparator = TooltipClauses.SentenceSeparator;", text, StringComparison.Ordinal);
        Assert.Contains("string.Join(SentenceSeparator, parts)", text, StringComparison.Ordinal);
    }
}
