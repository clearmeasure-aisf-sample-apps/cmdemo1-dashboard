namespace Dashboard.Tests;

/// <summary>
/// Pins the words of <see cref="HealthDetailText.Title" />, a health-check mark's tooltip, now that it reads its
/// sentence separator from <see cref="TooltipClauses.SentenceSeparator" /> and names its <c>Took </c> lead and its
/// sentence stop once (#3184): every string it returns stays byte-for-byte the same.
/// </summary>
public class HealthDetailTextTitleWordsTests
{
    /// <summary>The file that holds <see cref="HealthDetailText" />, relative to the repository root.</summary>
    private const string HealthDetailFile = "src/Dashboard/Health/HealthDetail.cs";

    /// <summary>An entry with a description and a duration says its state, its words and how long it took.</summary>
    [Fact]
    public void AnEntryWithADescriptionAndADurationSaysAllThreeSentences() =>
        Assert.Equal(
            "DataAccess: Healthy. Database connection successful. Took 42.1 ms.",
            HealthDetailText.Title(new HealthCheckEntry("DataAccess", CheckState.Healthy, "Database connection successful", 42.1)));

    /// <summary>A description that already ends in a stop does not get a second one.</summary>
    [Fact]
    public void ADescriptionThatAlreadyEndsInAStopGetsNoSecondOne()
    {
        var title = HealthDetailText.Title(new HealthCheckEntry("DataAccess", CheckState.Healthy, "Database connection successful.", 42.1));

        Assert.Equal("DataAccess: Healthy. Database connection successful. Took 42.1 ms.", title);
        Assert.DoesNotContain("..", title, StringComparison.Ordinal);
    }

    /// <summary>An entry with no description and no duration says only its headline.</summary>
    [Fact]
    public void AnEntryWithNoDescriptionAndNoDurationSaysOnlyItsHeadline() =>
        Assert.Equal("DataAccess: Unhealthy.", HealthDetailText.Title(new HealthCheckEntry("DataAccess", CheckState.Unhealthy)));

    /// <summary>The sentences of the tooltip are joined with <see cref="TooltipClauses.SentenceSeparator" />.</summary>
    [Fact]
    public void TheSentencesAreJoinedWithTheTooltipSentenceSeparator() =>
        Assert.Equal(
            $"DataAccess: Healthy.{TooltipClauses.SentenceSeparator}Database connection successful.{TooltipClauses.SentenceSeparator}Took 42.1 ms.",
            HealthDetailText.Title(new HealthCheckEntry("DataAccess", CheckState.Healthy, "Database connection successful", 42.1)));

    /// <summary>An entry with only a duration joins the headline and the duration sentence with the separator.</summary>
    [Fact]
    public void AnEntryWithOnlyADurationJoinsTwoSentences() =>
        Assert.Equal(
            $"DataAccess: Degraded.{TooltipClauses.SentenceSeparator}Took 1.2 s.",
            HealthDetailText.Title(new HealthCheckEntry("DataAccess", CheckState.Degraded, DurationMs: 1234)));

    /// <summary>
    /// <see cref="HealthDetailText" /> reads its sentence separator from <see cref="TooltipClauses.SentenceSeparator" />
    /// and its title no longer types a bare space, the <c>Took </c> lead or the stop inline.
    /// </summary>
    [Fact]
    public void TheTitleReadsItsNamedWordsInsteadOfTypingThemInline()
    {
        var text = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), HealthDetailFile));

        Assert.Contains("private const char SentenceSeparator = TooltipClauses.SentenceSeparator;", text, StringComparison.Ordinal);
        Assert.Contains("string.Join(SentenceSeparator, parts)", text, StringComparison.Ordinal);
        Assert.DoesNotContain("string.Join(' '", text, StringComparison.Ordinal);
        Assert.DoesNotContain("$\"Took ", text, StringComparison.Ordinal);
        Assert.DoesNotContain("EndsWith('.')", text, StringComparison.Ordinal);
        Assert.DoesNotContain("{description}.\"", text, StringComparison.Ordinal);
    }
}
