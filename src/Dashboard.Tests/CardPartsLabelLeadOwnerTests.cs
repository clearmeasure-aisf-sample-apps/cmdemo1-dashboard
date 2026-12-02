using System.Reflection;
using static Dashboard.Tests.HealthStates;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="DeploymentActivity" />'s private <c>StateTextLead</c> and <see cref="VersionAssessment" />'s private
/// <c>WordLead</c> — the two bare <c>": "</c> consts that were the last shared separator with two copies — now read the
/// one owner <c>CardParts.LabelLead</c>, so the label lead on a card activity line never drifts from the one on a
/// version headline. The app declares <c>InternalsVisibleTo</c>, so the internal owner is referenced directly; the
/// private consts on the readers are pinned by reflection, the way <see cref="CardPartsSeparatorOwnerTests" /> and
/// <see cref="VitalsAndClusterLeadPartSeparatorReaderTests" /> pin their aliases.
/// </summary>
public class CardPartsLabelLeadOwnerTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 9, 12, 0, 0, TimeSpan.Zero);

    private static FieldInfo Owner =>
        typeof(CardParts).GetField(nameof(CardParts.LabelLead), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static FieldInfo StateTextLead =>
        typeof(DeploymentActivity).GetField("StateTextLead", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static FieldInfo WordLead =>
        typeof(VersionAssessment).GetField("WordLead", BindingFlags.NonPublic | BindingFlags.Static)!;

    // ---------------------------------------------------------------- the owner

    /// <summary>The owner is a compile-time const holding a colon and a space.</summary>
    [Fact]
    public void TheOwnerIsALiteralColonAndSpace()
    {
        Assert.True(Owner.IsLiteral, "CardParts.LabelLead is a compile-time const.");
        Assert.Equal(": ", CardParts.LabelLead);
    }

    // ---------------------------------------------------------------- the reader leads

    /// <summary>
    /// <c>DeploymentActivity.StateTextLead</c> is a compile-time const of the owner's value, not a second <c>": "</c>
    /// literal.
    /// </summary>
    [Fact]
    public void TheDeploymentStateTextLeadReadsTheOwner()
    {
        Assert.True(StateTextLead.IsLiteral, "DeploymentActivity.StateTextLead is a compile-time const.");
        Assert.Equal(CardParts.LabelLead, StateTextLead.GetValue(null));
    }

    /// <summary>
    /// <c>VersionAssessment.WordLead</c> is a compile-time const of the owner's value, not a second <c>": "</c> literal.
    /// </summary>
    [Fact]
    public void TheVersionWordLeadReadsTheOwner()
    {
        Assert.True(WordLead.IsLiteral, "VersionAssessment.WordLead is a compile-time const.");
        Assert.Equal(CardParts.LabelLead, WordLead.GetValue(null));
    }

    // ---------------------------------------------------------------- behaviour pins

    /// <summary>
    /// A deployment in a state the page does not know still says <c>2.4.44: paused</c>: the refactor changed the
    /// alias's value, not the words it says.
    /// </summary>
    [Fact]
    public void AnUnknownStateDeploymentStillSaysTheReleaseThenTheLeadThenTheStateText()
    {
        var report = DeploymentsReport.Parse(
            """{ "deployments": [ { "project": "demo-ui", "environment": "uat", "release": "2.4.44", "state": "paused" } ], "recent": [], "freezes": [], "missing": [] }""")!;

        var line = Assert.Single(
            DeploymentActivity.OfNode(report, new DeploymentSubject("demo", "uat"), "ui", Now, TimeZoneInfo.Utc));

        Assert.Equal("2.4.44: paused", line.Text);
    }

    /// <summary>
    /// An in-sync version assessment still starts its detail with <c>In sync: </c>: the refactor changed the alias's
    /// value, not the words it says.
    /// </summary>
    [Fact]
    public void AnInSyncAssessmentStillStartsWithTheWordLead()
    {
        var pin = PinnedVersions.Parse("""{ "ui": "2.4.43" }""");

        var assessment = VersionAssessment.Assess(pin, "ui", [new NodeVersion("westus3", Healthy, "2.4.43")]);

        Assert.StartsWith("In sync: ", assessment.Detail, StringComparison.Ordinal);
    }
}
