using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="DeploymentActivity" />'s private <c>StateTextLead</c> and <see cref="VersionAssessment" />'s private
/// <c>WordLead</c> — the two leads that still began with their own hand-typed copy of <c>": "</c> — now read from the
/// owner <c>CardParts.LabelLead</c>, the one lead between a label and what it says, so the card activity line and the
/// version headline can never drift apart. The app declares <c>InternalsVisibleTo</c>, so the internal owner is
/// referenced directly; the private consts on the readers are pinned by reflection, the way
/// <see cref="CardPartsSeparatorOwnerTests" /> and <see cref="VitalsAndClusterLeadPartSeparatorReaderTests" /> pin theirs.
/// </summary>
public class CardPartsLabelLeadOwnerTests
{
    private static FieldInfo LabelLead =>
        typeof(CardParts).GetField(nameof(CardParts.LabelLead), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static string Source(string fileName) =>
        File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Health", fileName));

    // ---------------------------------------------------------------- the owner

    /// <summary>The owner is a compile-time const holding a colon and a space.</summary>
    [Fact]
    public void TheOwnerIsALiteralColonAndSpace()
    {
        Assert.True(LabelLead.IsLiteral, "CardParts.LabelLead is a compile-time const.");
        Assert.Equal(": ", CardParts.LabelLead);
    }

    // ---------------------------------------------------------------- the reader leads

    /// <summary>
    /// <c>DeploymentActivity.StateTextLead</c> and <c>VersionAssessment.WordLead</c> are each a compile-time const alias
    /// of the owner's value, not a second <c>": "</c> literal.
    /// </summary>
    [Theory]
    [InlineData(typeof(DeploymentActivity), "StateTextLead")]
    [InlineData(typeof(VersionAssessment), "WordLead")]
    public void TheReaderLeadReadsTheOwner(Type reader, string name)
    {
        var field = reader.GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!;

        Assert.True(field.IsLiteral, $"{reader.Name}.{name} is a compile-time const.");
        Assert.Equal(CardParts.LabelLead, field.GetValue(null));
    }

    // ---------------------------------------------------------------- source guards

    /// <summary>
    /// <c>DeploymentActivity.cs</c> names the owner on the <c>StateTextLead</c> declaration line and holds no quoted
    /// <c>": "</c> const literal. Scans only the const declaration lines to avoid false positives on unrelated
    /// <c>": "</c> text elsewhere in the file.
    /// </summary>
    [Fact]
    public void TheDeploymentActivitySourceNamesTheOwnerOnTheConstLine()
    {
        var source = Source("DeploymentActivity.cs");
        var constLines = source.Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.StartsWith("private const string StateTextLead", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(constLines);
        foreach (var line in constLines)
        {
            Assert.Contains("CardParts.LabelLead", line, StringComparison.Ordinal);
            Assert.DoesNotContain("= \": \";", line, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// <c>VersionAssessment.cs</c> names the owner on the <c>WordLead</c> declaration line and holds no quoted
    /// <c>": "</c> const literal. Scans only the const declaration lines.
    /// </summary>
    [Fact]
    public void TheVersionAssessmentSourceNamesTheOwnerOnTheConstLine()
    {
        var source = Source("VersionAssessment.cs");
        var constLines = source.Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.StartsWith("private const string WordLead", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(constLines);
        foreach (var line in constLines)
        {
            Assert.Contains("CardParts.LabelLead", line, StringComparison.Ordinal);
            Assert.DoesNotContain("= \": \";", line, StringComparison.Ordinal);
        }
    }

    // ---------------------------------------------------------------- behaviour pins

    /// <summary>
    /// A deployment in a state the page does not know still says <c>2.4.44: paused</c> on a node: the refactor changed
    /// the alias's value, not the words it says.
    /// </summary>
    [Fact]
    public void AnUnknownStateIsSaidWithTheLabelLead()
    {
        var line = Assert.Single(
            DeploymentActivity.OfNode(
                DeploymentsReport.Parse("""{ "deployments": [ { "project": "demo-ui", "environment": "uat", "release": "2.4.44", "state": "paused", "since": "2026-10-09T11:57:00Z" } ], "recent": [  ], "freezes": [  ], "missing": [] }""")!,
                new DeploymentSubject("demo", "uat"),
                "ui",
                new DateTimeOffset(2026, 10, 9, 12, 0, 0, TimeSpan.Zero),
                TimeZoneInfo.Utc));

        Assert.Equal($"2.4.44{CardParts.LabelLead}paused", line.Text);
        Assert.StartsWith($"2.4.44{CardParts.LabelLead}", line.Text, StringComparison.Ordinal);
    }

    /// <summary>
    /// An in-sync version assessment still starts with <c>In sync: </c>: the refactor changed the alias's value, not the
    /// words it says.
    /// </summary>
    [Fact]
    public void AnInSyncAssessmentStartsWithTheLabelLead()
    {
        var versions = new PinnedVersions(PinnedVersionsState.Read, new Dictionary<string, string>(StringComparer.Ordinal) { ["ui"] = "2.4.7" });
        var assessment = VersionAssessment.Assess(versions, "ui", [new NodeVersion("westus3", HealthState.Healthy, "2.4.7")]);

        Assert.StartsWith($"In sync{CardParts.LabelLead}", assessment.Detail!, StringComparison.Ordinal);
        Assert.Equal("In sync: westus3 runs 2.4.7.", assessment.Detail);
    }
}
