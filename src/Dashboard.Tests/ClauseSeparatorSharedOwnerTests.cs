namespace Dashboard.Tests;

/// <summary>
/// The clause separator <c>"; "</c> has one owner, <see cref="TooltipClauses.ClauseSeparator"/>, and three production
/// files that join clauses or problems into one line read it rather than typing their own copy (#2928):
/// <see cref="RuntimeRegionRole.Unprobed"/>, <see cref="ApplicationText.ProblemLine(string, string, ApplicationRead)"/>,
/// and <see cref="ClusterAssessment.Named"/>. These facts pin the shared ownership.
/// </summary>
public class ClauseSeparatorSharedOwnerTests
{
    private const string SeparatorLiteral = "\"; \"";

    /// <summary>
    /// <see cref="RuntimeRegionRole.Unprobed"/> with a reachable database and other roles places
    /// <see cref="TooltipClauses.ClauseSeparator"/> between the database clause and the not-probed roles.
    /// </summary>
    [Fact]
    public void UnprobedWithReachableDatabaseAndOtherRolesUsesTheTooltipClauseSeparator()
    {
        var label = RuntimeRegionRole.Unprobed([RuntimeRegionRole.Static, RuntimeRegionRole.Data], databaseReachable: true);

        Assert.Equal(
            $"{RuntimeRegionRole.DatabaseReachable}{TooltipClauses.ClauseSeparator}static sites: not probed",
            label);
    }

    /// <summary>
    /// <see cref="ApplicationText.ProblemLine(string, string, ApplicationRead)"/> for a failed read with two or more
    /// problems joins them with <see cref="TooltipClauses.ClauseSeparator"/>.
    /// </summary>
    [Fact]
    public void ProblemLineOfAFailedReadJoinsProblemsWithTheTooltipClauseSeparator()
    {
        var line = ApplicationText.ProblemLine(
            "ui", "1.0.42",
            ApplicationRead.Failed("could not connect", "timed out"));

        Assert.NotNull(line);
        Assert.Contains(
            $"{TooltipClauses.ClauseSeparator}", line);
        Assert.Equal(
            $"The architecture diagram of ui 1.0.42 could not be read: could not connect{TooltipClauses.ClauseSeparator}timed out",
            line);
    }

    /// <summary>
    /// <see cref="ClusterAssessment.Named"/> with more than <see cref="ClusterAssessment.NamedProblems"/> items uses
    /// <see cref="TooltipClauses.ClauseSeparator"/> both between the named items and before the <c>and N more</c> tail.
    /// </summary>
    [Fact]
    public void NamedWithMoreThanNamedProblemsUsesTheTooltipClauseSeparatorBetweenNamesAndBeforeTheTail()
    {
        var result = ClusterAssessment.Named(["a", "b", "c", "d", "e"]);

        Assert.Equal(
            $"a{TooltipClauses.ClauseSeparator}b{TooltipClauses.ClauseSeparator}c{TooltipClauses.ClauseSeparator}and 2 more",
            result);
    }

    /// <summary>
    /// The literal <c>"; "</c> is spelled in TooltipClauses.cs and no longer in RuntimeRegionRole.cs,
    /// ApplicationView.cs, or ClusterAssessment.cs.
    /// </summary>
    [Fact]
    public void SemicolonSpaceLiteralIsSpelledByTooltipClausesNotByTheThreeFiles()
    {
        var files = TestPaths.FilesSaying(SeparatorLiteral, null, "cs");

        Assert.Contains("TooltipClauses.cs", files);
        Assert.DoesNotContain("RuntimeRegionRole.cs", files);
        Assert.DoesNotContain("ApplicationView.cs", files);
        Assert.DoesNotContain("ClusterAssessment.cs", files);
    }
}
