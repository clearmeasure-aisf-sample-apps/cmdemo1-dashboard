namespace Dashboard.Tests;

/// <summary>
/// The separator between the full sentences of a tooltip has one owner, <see cref="TooltipClauses.SentenceSeparator" />,
/// and <see cref="ContainerAppText.Title" /> and the cluster assessment's sentence join read it rather than typing
/// their own bare <c>' '</c> (#3030). These facts pin that ownership: the separator is one space, the container
/// app's tooltip is its sentences joined by it, and a cluster assessment with two reason sentences joins them by it.
/// </summary>
public class TooltipSentenceSeparatorOwnershipTests
{
    private static readonly ContainerAppTarget Declared =
        new(new Uri("https://ca-demo-tdd-ui.graybush-1.southcentralus.azurecontainerapps.io"), "/_healthcheck");

    /// <summary>The sentence separator is one space, so the text the tooltips say does not change.</summary>
    [Fact]
    public void TheSentenceSeparatorIsOneSpace() =>
        Assert.Equal(' ', TooltipClauses.SentenceSeparator);

    /// <summary>
    /// The sentence separator is not the clause separator: sentences and the clauses of a detail are joined apart.
    /// </summary>
    [Fact]
    public void TheSentenceSeparatorIsNotTheClauseSeparator() =>
        Assert.NotEqual(TooltipClauses.ClauseSeparator, TooltipClauses.SentenceSeparator.ToString());

    /// <summary>
    /// A container app's tooltip is its sentences, each ending in its own stop, joined with
    /// <see cref="TooltipClauses.SentenceSeparator" />.
    /// </summary>
    [Fact]
    public void AContainerAppTitleIsItsSentencesJoinedWithTheSentenceSeparator()
    {
        var title = ContainerAppText.Title("ui", Declared, ContainerAppStatus.NotYet, TimeZoneInfo.Utc);

        Assert.StartsWith(
            $"ui ({Declared.Url.Host}): Probing.{TooltipClauses.SentenceSeparator}This page asks it",
            title,
            StringComparison.Ordinal);
        Assert.Contains(
            $"so it can scale to zero.{TooltipClauses.SentenceSeparator}An app that scaled to zero",
            title,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// A cluster assessment with two reason sentences - the reading's reason and the promise to read again - joins
    /// them with <see cref="TooltipClauses.SentenceSeparator" />.
    /// </summary>
    [Fact]
    public void AClusterAssessmentJoinsItsTwoSentencesWithTheSentenceSeparator()
    {
        var assessment = ClusterAssessment.Service(new SourceReading<AksService>(SourceState.Unavailable, Detail: "the file is empty"));

        Assert.Equal(
            $"The file is empty.{TooltipClauses.SentenceSeparator}The page reads them again with every check.",
            assessment.Detail);
    }

    /// <summary>
    /// Neither the container app's tooltip nor the cluster assessment's join types its own bare <c>' '</c> any more.
    /// </summary>
    [Theory]
    [InlineData("src/Dashboard/Health/ContainerAppProbe.cs")]
    [InlineData("src/Dashboard/Cluster/ClusterAssessment.cs")]
    public void TheTouchedJoinsNoLongerTypeABareSpace(string file)
    {
        var text = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), file));

        Assert.DoesNotContain("string.Join(' '", text, StringComparison.Ordinal);
        Assert.Contains("string.Join(TooltipClauses.SentenceSeparator,", text, StringComparison.Ordinal);
    }
}
