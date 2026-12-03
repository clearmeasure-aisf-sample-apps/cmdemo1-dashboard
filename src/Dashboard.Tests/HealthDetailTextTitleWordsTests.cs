namespace Dashboard.Tests;

/// <summary>
/// <see cref="HealthDetailText.Title" /> says a health-check mark's tooltip through named words (#3184): its
/// sentences joined by <see cref="TooltipClauses.SentenceSeparator" />, each ending in one stop, the duration
/// sentence led by <c>Took </c>. These facts pin the tooltip's text byte for byte, and that the method types no
/// bare separator, lead or stop of its own any more.
/// </summary>
public class HealthDetailTextTitleWordsTests
{
    /// <summary>An entry with its own words and a duration says three sentences.</summary>
    [Fact]
    public void AnEntryWithADescriptionAndADurationSaysThreeSentences() =>
        Assert.Equal(
            "DataAccess: Healthy. Database connection successful. Took 42.1 ms.",
            HealthDetailText.Title(new HealthCheckEntry("DataAccess", CheckState.Healthy, "Database connection successful", 42.1)));

    /// <summary>Words that already end in a stop do not get a second one.</summary>
    [Fact]
    public void ADescriptionThatAlreadyEndsInAStopGetsNoSecondOne()
    {
        var title = HealthDetailText.Title(new HealthCheckEntry("DataAccess", CheckState.Healthy, "Database connection successful.", 42.1));

        Assert.Equal("DataAccess: Healthy. Database connection successful. Took 42.1 ms.", title);
        Assert.DoesNotContain("..", title, StringComparison.Ordinal);
    }

    /// <summary>An entry with neither words nor a duration says only its headline.</summary>
    [Fact]
    public void AnEntryWithNoDescriptionAndNoDurationSaysOnlyItsHeadline() =>
        Assert.Equal("DataAccess: Unhealthy.", HealthDetailText.Title(new HealthCheckEntry("DataAccess", CheckState.Unhealthy)));

    /// <summary>An entry with a duration but no words says the headline and the duration sentence.</summary>
    [Fact]
    public void AnEntryWithOnlyADurationSaysTheHeadlineAndTheDuration() =>
        Assert.Equal("API: Degraded. Took 1.2 s.", HealthDetailText.Title(new HealthCheckEntry("API", CheckState.Degraded, DurationMs: 1200)));

    /// <summary>The sentences are joined by <see cref="TooltipClauses.SentenceSeparator" />.</summary>
    [Fact]
    public void TheSentencesAreJoinedByTheTooltipSentenceSeparator()
    {
        var title = HealthDetailText.Title(new HealthCheckEntry("DataAccess", CheckState.Healthy, "Database connection successful", 42.1));
        const char separator = TooltipClauses.SentenceSeparator;

        Assert.Equal(
            $"DataAccess: Healthy.{separator}Database connection successful.{separator}Took 42.1 ms.",
            title);
        Assert.Equal(3, title.Split(". ").Length);
    }

    /// <summary>
    /// <see cref="HealthDetailText" /> reads the sentence separator from <see cref="TooltipClauses" /> and names its
    /// <c>Took </c> lead and its sentence stop, rather than typing them inline in <see cref="HealthDetailText.Title" />.
    /// </summary>
    [Fact]
    public void TitleReadsItsNamedWords()
    {
        var text = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src/Dashboard/Health/HealthDetail.cs"));

        Assert.Contains("private const char SentenceSeparator = TooltipClauses.SentenceSeparator;", text, StringComparison.Ordinal);
        Assert.Contains("private const string TookLead = \"Took \";", text, StringComparison.Ordinal);
        Assert.Contains("private const char SentenceEnd = '.';", text, StringComparison.Ordinal);
        Assert.Contains("string.Join(SentenceSeparator, parts)", text, StringComparison.Ordinal);
        Assert.DoesNotContain("string.Join(' '", text, StringComparison.Ordinal);
        Assert.DoesNotContain("$\"Took ", text, StringComparison.Ordinal);
        Assert.DoesNotContain("EndsWith('.')", text, StringComparison.Ordinal);
    }
}
