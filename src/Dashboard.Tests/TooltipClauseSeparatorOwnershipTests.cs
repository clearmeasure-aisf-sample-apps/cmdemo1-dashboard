using static Dashboard.Tests.HealthStates;
using static Dashboard.Tests.Nodes;

namespace Dashboard.Tests;

/// <summary>
/// The tooltip clause separator has one owner, <see cref="TooltipClauses.ClauseSeparator"/>, and the version tooltip
/// reads it rather than typing its own <c>"; "</c> (#2853). The words the dashboard says are unchanged.
/// </summary>
public class TooltipClauseSeparatorOwnershipTests
{
    private const string SeparatorLiteral = "\"; \"";

    [Fact]
    public void ClauseSeparatorIsSemicolonSpace()
    {
        Assert.Equal("; ", TooltipClauses.ClauseSeparator);
    }

    /// <summary>
    /// A version line with a differing node and an unknown node joins the known clause and the unknown clause with
    /// <see cref="TooltipClauses.ClauseSeparator"/>.
    /// </summary>
    [Fact]
    public void VersionTextJoinsKnownAndUnknownClausesWithTheTooltipClauseSeparator()
    {
        var assessment = Assess(West(Healthy, "2.4.8"), East(Unreachable, null));

        Assert.Equal(VersionState.Differs, assessment.State);
        Assert.Contains(
            $"Differs: westus3 runs 2.4.8{TooltipClauses.ClauseSeparator}eastus2 is unreachable.",
            assessment.Text,
            StringComparison.Ordinal);
    }

    /// <summary>The literal <c>"; "</c> is spelled in TooltipClauses.cs and no longer in VersionAssessment.cs.</summary>
    [Fact]
    public void SemicolonSpaceLiteralIsSpelledByTooltipClausesNotByVersionAssessment()
    {
        var files = TestPaths.FilesSaying(SeparatorLiteral, null, "cs");

        Assert.Contains("TooltipClauses.cs", files);
        Assert.DoesNotContain("VersionAssessment.cs", files);
    }
}
