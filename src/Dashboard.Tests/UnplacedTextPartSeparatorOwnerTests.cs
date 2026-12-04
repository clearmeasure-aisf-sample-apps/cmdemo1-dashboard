using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="UnplacedText" /> reads its part separator from the owner <c>HourlyCheckText.PartSeparator</c>
/// instead of keeping its own quoted literal, so a row of the list "In no environment" never drifts from the
/// diagram's resource boxes. The private const on <see cref="UnplacedText" /> is pinned by reflection, the way
/// <see cref="ClusterTextPartSeparatorOwnerTests" /> pins its alias.
/// </summary>
public class UnplacedTextPartSeparatorOwnerTests
{
    private static readonly DateTimeOffset Read = new(2026, 10, 12, 9, 0, 0, TimeSpan.Zero);

    private const string RegistryId = "/subscriptions/s/resourceGroups/rg-demo1-prod/providers/Microsoft.ContainerRegistry/registries/acrdemo1";

    private static FieldInfo UnplacedField =>
        typeof(UnplacedText).GetField("PartSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static ResourceHealthReport Report() =>
        ResourceHealthReport.Parse($$"""
            { "resources": { "prod": [ { "id": "{{RegistryId}}", "health": { "status": "available", "source": "resourceHealth", "checkedAt": "2026-10-12T09:00:00Z" } } ] } }
            """)!;

    /// <summary>The row's private name is a compile-time const alias of the owner's value, not a second literal.</summary>
    [Fact]
    public void UnplacedTextReadsTheBoxLineOwner()
    {
        Assert.True(UnplacedField.IsLiteral, "UnplacedText.PartSeparator is a compile-time const.");
        Assert.Equal(HourlyCheckText.PartSeparator, UnplacedField.GetValue(null));
    }

    /// <summary>
    /// An unplaced entry with a Resource Health reading: <c>Available · Resource Health, 40 min ago</c>. Splitting the
    /// row's health on the owner's separator gives exactly the box's label and line.
    /// </summary>
    [Fact]
    public void TheHealthSplitsOnTheOwnerSeparatorIntoTheBoxLabelAndLine()
    {
        var manifest = RuntimeManifestParser.ParseManifest(
            $$"""{ "environment": "tdd", "nodes": [], "unplaced": [ { "name": "acrdemo1", "ids": ["{{RegistryId}}"] } ] }""").Value!;
        var now = Read.AddMinutes(40);

        var row = Assert.Single(UnplacedText.Rows(manifest, Report(), now, TimeZoneInfo.Utc));
        var box = ResourceHealthText.Of([RegistryId], Report(), now, TimeZoneInfo.Utc)!;
        var parts = row.Health.Split(HourlyCheckText.PartSeparator);

        Assert.Equal(2, parts.Length);
        Assert.Equal(box.Label, parts[0]);
        Assert.Equal(box.Line, parts[1]);
        Assert.Equal("Available", parts[0]);
        Assert.Equal("Resource Health, 40 min ago", parts[1]);
    }

    /// <summary><c>UnplacedText.cs</c> names the owner and holds no quoted <c>" · "</c> literal.</summary>
    [Fact]
    public void UnplacedTextNamesTheOwnerAndHoldsNoQuotedDotLiteral()
    {
        const string literal = "\" · \"";
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Runtime", "UnplacedText.cs"));

        Assert.Contains("HourlyCheckText.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain(literal, source, StringComparison.Ordinal);
    }
}
