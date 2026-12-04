using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="UnplacedText" /> reads its part separator from the owner <c>HourlyCheckText.PartSeparator</c>
/// instead of keeping its own quoted literal, so a row of "In no environment" never drifts from the diagram's
/// resource boxes. The private const is pinned by reflection, the way <see cref="ClusterTextPartSeparatorOwnerTests" />
/// pins <c>ClusterText</c>'s alias.
/// </summary>
public class UnplacedTextPartSeparatorOwnerTests
{
    private static readonly DateTimeOffset Read = new(2026, 10, 12, 9, 0, 0, TimeSpan.Zero);

    private const string RegistryId = "/subscriptions/s/resourceGroups/rg-demo1-prod/providers/Microsoft.ContainerRegistry/registries/acrdemo1";

    private static FieldInfo UnplacedField =>
        typeof(UnplacedText).GetField("PartSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    [Fact]
    public void UnplacedTextReadsTheBoxLineOwner()
    {
        Assert.True(UnplacedField.IsLiteral, "UnplacedText.PartSeparator is a compile-time const.");
        Assert.Equal(HourlyCheckText.PartSeparator, UnplacedField.GetValue(null));
    }

    /// <summary>
    /// A registry with a Resource Health reading: its row's health splits on the owner's separator into exactly the
    /// label and line <see cref="ResourceHealthText.Of" /> gives the diagram's resource box.
    /// </summary>
    [Fact]
    public void TheRowHealthSplitsOnTheOwnerSeparatorIntoTheBoxLabelAndLine()
    {
        var manifest = RuntimeManifestParser.ParseManifest($$"""
            { "environment": "tdd", "nodes": [], "unplaced": [ { "name": "acrdemo1", "type": "Container registry", "ids": ["{{RegistryId}}"] } ] }
            """).Value!;
        var report = ResourceHealthReport.Parse($$"""
            { "resources": { "prod": [ { "id": "{{RegistryId}}", "health": { "status": "available", "source": "resourceHealth", "checkedAt": "2026-10-12T09:00:00Z" } } ] } }
            """)!;
        var now = Read.AddMinutes(40);
        var words = ResourceHealthText.Of([RegistryId], report, now, TimeZoneInfo.Utc)!;

        var parts = UnplacedText.Rows(manifest, report, now, TimeZoneInfo.Utc)[0].Health.Split(HourlyCheckText.PartSeparator);

        Assert.Equal(2, parts.Length);
        Assert.Equal(words.Label, parts[0]);
        Assert.Equal(words.Line, parts[1]);
        Assert.Equal("Available", parts[0]);
        Assert.Equal("Resource Health, 40 min ago", parts[1]);
    }

    [Fact]
    public void UnplacedTextNamesTheOwnerAndHoldsNoQuotedDotLiteral()
    {
        const string literal = "\" · \"";
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Runtime", "UnplacedText.cs"));

        Assert.Contains("HourlyCheckText.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain(literal, source, StringComparison.Ordinal);
    }
}
