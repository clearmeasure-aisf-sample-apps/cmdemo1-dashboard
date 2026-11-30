namespace Dashboard.Tests;

/// <summary>
/// The separator between the sentences of a list of deployment marks has one owner,
/// <see cref="TooltipClauses.ClauseSeparator"/>, and <see cref="DeploymentText.SentenceSeparator"/> reads it rather
/// than typing its own copy of <c>"; "</c> (#2961). These facts pin that ownership: the join reads the shared
/// constant, the empty-list result stays <c>string.Empty</c> (not the <c>null</c> <see cref="TooltipClauses.Join"/>
/// would give), and the literal is spelled only in TooltipClauses.cs.
/// </summary>
public class DeploymentSentenceSeparatorOwnershipTests
{
    private static DeploymentMark Mark(string sentence) =>
        new("demo-ui", "ui", "uat", "2.4.43", DeploymentState.Executing, sentence, null, null, InFlight: false, OfSystem: false);

    /// <summary>
    /// The sentences of two marks are their sentences joined with <see cref="TooltipClauses.ClauseSeparator"/>: the
    /// join reads the shared owner, not a private copy of the separator.
    /// </summary>
    [Fact]
    public void TheSentencesOfTwoMarksAreJoinedWithTheTooltipClauseSeparator()
    {
        var first = Mark("deploying demo-ui 2.4.43 to uat");
        var second = Mark("demo-ui 2.4.44 waits for a sign-off in uat");

        Assert.Equal(
            $"{first.Sentence}{TooltipClauses.ClauseSeparator}{second.Sentence}",
            DeploymentText.Sentences([first, second]));
    }

    /// <summary>
    /// The sentences of no marks is still <c>string.Empty</c>, not the <c>null</c> <see cref="TooltipClauses.Join"/>
    /// returns for no clauses: <see cref="DeploymentText.Sentences"/> joins the marks' own sentences, so the voice
    /// says nothing rather than no tooltip at all.
    /// </summary>
    [Fact]
    public void TheSentencesOfNoMarksAreStillEmpty() =>
        Assert.Equal(string.Empty, DeploymentText.Sentences([]));

    /// <summary>
    /// The literal <c>"; "</c> is spelled in TooltipClauses.cs and no longer in DeploymentText.cs.
    /// </summary>
    [Fact]
    public void SemicolonSpaceLiteralIsSpelledByTooltipClausesNotByDeploymentText()
    {
        var files = TestPaths.FilesSaying("\"; \"", null, "cs");

        Assert.Contains("TooltipClauses.cs", files);
        Assert.DoesNotContain("DeploymentText.cs", files);
    }
}
