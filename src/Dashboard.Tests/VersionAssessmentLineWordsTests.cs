using static Dashboard.Tests.HealthStates;

namespace Dashboard.Tests;

/// <summary>
/// Pins the line words <see cref="VersionAssessment" /> names as private consts (the Pending and PinnedUnknown
/// headlines, <c>no reason given</c>, the <c>Pinned </c> lead and the <c> nodes run </c> words of both in-sync arms)
/// character for character, over a pin of 2.4.43, so naming them can never change what the version line says.
/// </summary>
public class VersionAssessmentLineWordsTests
{
    private static readonly PinnedVersions Pin = PinnedVersions.Parse("""{ "ui": "2.4.43" }""");

    private static NodeVersion Node(string label, string? version) => new(label, Healthy, version);

    private static VersionAssessment Assess(params NodeVersion[] nodes) => VersionAssessment.Assess(Pin, "ui", nodes);

    [Fact]
    public void ThePendingHeadlineIsTheWholeLine()
    {
        var assessment = VersionAssessment.Assess(PinnedVersions.Pending, "ui", [Node("westus3", "2.4.43")]);

        Assert.Equal(VersionState.Pending, assessment.State);
        Assert.Equal("Reading the pinned version", assessment.Headline);
        Assert.Null(assessment.Detail);
        Assert.Equal("Reading the pinned version", assessment.Text);
    }

    [Fact]
    public void AnUnreadableFileWithNoReasonSaysNoReasonGiven()
    {
        var assessment = VersionAssessment.Assess(PinnedVersions.Unavailable(null!), "ui", [], "kustomization.yaml");

        Assert.Equal(VersionState.PinnedUnknown, assessment.State);
        Assert.Equal("Pinned version not known", assessment.Headline);
        Assert.Equal("kustomization.yaml could not be read: no reason given.", assessment.Detail);
        Assert.Equal("Pinned version not known. kustomization.yaml could not be read: no reason given.", assessment.Text);
    }

    [Fact]
    public void AllNodesInSyncSayThePinnedLeadAndNodesRun()
    {
        var assessment = Assess(Node("westus3", "2.4.43"), Node("eastus2", "2.4.43"), Node("centralus", "2.4.43"));

        Assert.Equal("Pinned 2.4.43", assessment.Headline);
        Assert.Equal("In sync: all 3 nodes run 2.4.43.", assessment.Detail);
        Assert.Equal("Pinned 2.4.43. In sync: all 3 nodes run 2.4.43.", assessment.Text);
    }

    [Fact]
    public void SomeNodesInSyncSayTheirCountOfTheTotalAndNodesRun()
    {
        var assessment = Assess(Node("westus3", "2.4.43"), Node("eastus2", "2.4.43"), new NodeVersion("centralus", Pending, null));

        Assert.Equal(VersionState.InSync, assessment.State);
        Assert.StartsWith("In sync: 2 of 3 nodes run 2.4.43", assessment.Detail, StringComparison.Ordinal);
        Assert.Equal("In sync: 2 of 3 nodes run 2.4.43; centralus is being checked.", assessment.Detail);
    }

    [Fact]
    public void ASingleNodeSaysItsLabelRunsTheVersion() =>
        Assert.Equal("In sync: westus3 runs 2.4.43.", Assess(Node("westus3", "2.4.43")).Detail);

    [Fact]
    public void NoNodesSayTheDeployableHasNoNodes() =>
        Assert.Equal("Pinned 2.4.43. Not compared: the deployable has no nodes.", Assess().Text);
}
