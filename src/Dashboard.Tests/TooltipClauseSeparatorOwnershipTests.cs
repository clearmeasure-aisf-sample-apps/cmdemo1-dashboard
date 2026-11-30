using static Dashboard.Tests.HealthStates;
using static Dashboard.Tests.Nodes;

namespace Dashboard.Tests;

/// <summary>
/// The tooltip clause separator has one owner, <see cref="TooltipClauses.ClauseSeparator"/> (#2853): the version
/// tooltip joins its known-nodes clause to its unknown-nodes clause with it rather than with a <c>"; "</c> of its own,
/// so a reword of the separator reaches every tooltip while the text stays the same.
/// </summary>
public class TooltipClauseSeparatorOwnershipTests
{
    /// <summary>The owner still says a semicolon and a space: the tooltip text is unchanged.</summary>
    [Fact]
    public void ClauseSeparatorIsSemicolonSpace()
    {
        Assert.Equal("; ", TooltipClauses.ClauseSeparator);
    }

    /// <summary>
    /// A version assessment with a differing node and an unknown node says the known clause, then
    /// <see cref="TooltipClauses.ClauseSeparator"/>, then the unknown clause.
    /// </summary>
    [Fact]
    public void VersionTextJoinsKnownAndUnknownClausesWithTheTooltipSeparator()
    {
        var east = East(Unreachable, null);
        var assessment = Assess(West(Healthy, "2.4.8"), east);

        Assert.Equal(VersionState.Differs, assessment.State);
        Assert.Contains($"Differs: westus3 runs 2.4.8{TooltipClauses.ClauseSeparator}{east.UnknownClause}.", assessment.Text);
    }

    /// <summary>The literal <c>"; "</c> is spelled once, on its owner, and not again in <c>VersionAssessment.cs</c>.</summary>
    [Fact]
    public void VersionAssessmentDoesNotSpellTheSeparatorItself()
    {
        var files = TestPaths.FilesSaying("\"; \"", null, "cs");

        Assert.DoesNotContain("VersionAssessment.cs", files);
        Assert.Contains("TooltipClauses.cs", files);
    }
}
