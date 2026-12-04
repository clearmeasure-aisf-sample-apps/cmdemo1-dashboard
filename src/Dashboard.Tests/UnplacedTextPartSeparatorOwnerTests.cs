using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="UnplacedText" /> reads the separator between a row's health label and line from the owner
/// <c>HourlyCheckText.PartSeparator</c> instead of keeping its own quoted literal, so the list "In no environment"
/// never drifts from the diagram's resource boxes. The app declares <c>InternalsVisibleTo</c>, so the internal owner
/// is referenced directly; the private const on <see cref="UnplacedText" /> is pinned by reflection, the way
/// <see cref="ClusterTextPartSeparatorOwnerTests" /> pins its alias.
/// </summary>
public class UnplacedTextPartSeparatorOwnerTests
{
    private static FieldInfo UnplacedField =>
        typeof(UnplacedText).GetField("PartSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static readonly DateTimeOffset Read = new(2026, 10, 4, 21, 37, 0, TimeSpan.Zero);

    private const string KeyVault = "/subscriptions/s/resourceGroups/rg/providers/Microsoft.KeyVault/vaults/kv";

    // ---------------------------------------------------------------- the alias

    /// <summary>The row's private name is a compile-time const alias of the owner's value, not a second literal.</summary>
    [Fact]
    public void UnplacedTextReadsTheBoxLineOwner()
    {
        Assert.True(UnplacedField.IsLiteral, "UnplacedText.PartSeparator is a compile-time const.");
        Assert.Equal(HourlyCheckText.PartSeparator, UnplacedField.GetValue(null));
    }

    // ---------------------------------------------------------------- behaviour pin

    /// <summary>
    /// An unplaced key vault with a Resource Health reading 40 minutes old: its row's health words split on the
    /// owner's separator into exactly the label and line of <see cref="ResourceHealthText.Of" />,
    /// <c>Available · Resource Health, 40 min ago</c>.
    /// </summary>
    [Fact]
    public void TheRowHealthSplitsOnTheOwnerSeparatorIntoTheResourceHealthLabelAndLine()
    {
        var report = new ResourceHealthReport(Read, new Dictionary<string, ResourceHealthReading>(StringComparer.OrdinalIgnoreCase)
        {
            [KeyVault] = new("available", ResourceHealthReading.FromResourceHealth, Read)
        });
        var now = Read.AddMinutes(40);
        var manifest = new RuntimeManifest("nonprod", [], [], [], Unplaced: [new RuntimeUnplaced("kv", Ids: [KeyVault])]);
        var words = ResourceHealthText.Of([KeyVault], report, now, TimeZoneInfo.Utc)!;

        var health = UnplacedText.Rows(manifest, report, now, TimeZoneInfo.Utc)[0].Health;
        var parts = health.Split(HourlyCheckText.PartSeparator);

        Assert.Equal(2, parts.Length);
        Assert.Equal(words.Label, parts[0]);
        Assert.Equal(words.Line, parts[1]);
        Assert.Equal("Available · Resource Health, 40 min ago", health);
    }

    // ---------------------------------------------------------------- source guard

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
