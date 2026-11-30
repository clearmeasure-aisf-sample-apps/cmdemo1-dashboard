using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="ResourceHealthText" />'s private <c>AgeLead</c> — the lead before a resource-health box line's age,
/// <c>Resource Health, 3 min ago</c> — reads its value from the owner <c>CardParts.PartSeparator</c>, the one
/// separator for comma lists in the Health namespace, instead of keeping a second quoted <c>", "</c> literal. The
/// app declares <c>InternalsVisibleTo</c>, so the internal owner is referenced directly; the private const on the
/// reader is pinned by reflection, the way <see cref="CardPartsSeparatorReadersTests" /> and
/// <see cref="CardPartsSeparatorOwnerTests" /> pin their aliases.
/// </summary>
public class ResourceHealthTextAgeLeadOwnerTests
{
    private static FieldInfo Owner =>
        typeof(CardParts).GetField(nameof(CardParts.PartSeparator), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static FieldInfo AgeLead =>
        typeof(ResourceHealthText).GetField("AgeLead", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static readonly DateTimeOffset Read = new(2026, 10, 4, 21, 37, 0, TimeSpan.Zero);

    private const string KeyVault = "/subscriptions/s/resourceGroups/rg/providers/Microsoft.KeyVault/vaults/kv";

    // ---------------------------------------------------------------- the owner

    /// <summary>The owner is a compile-time const holding a comma and a space.</summary>
    [Fact]
    public void TheOwnerIsALiteralCommaAndSpace()
    {
        Assert.True(Owner.IsLiteral, "CardParts.PartSeparator is a compile-time const.");
        Assert.Equal(", ", CardParts.PartSeparator);
    }

    // ---------------------------------------------------------------- the reader alias

    /// <summary>
    /// The private <c>AgeLead</c> is a compile-time const alias of the owner's value, not a second <c>", "</c> literal.
    /// </summary>
    [Fact]
    public void TheResourceHealthAgeLeadReadsTheOwner()
    {
        Assert.True(AgeLead.IsLiteral, "ResourceHealthText.AgeLead is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator, AgeLead.GetValue(null));
    }

    // ---------------------------------------------------------------- source guard

    /// <summary>The reader's source names the owner and holds no quoted <c>", "</c> const literal.</summary>
    [Fact]
    public void TheReaderNamesTheOwnerAndHoldsNoQuotedCommaLiteral()
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Health", "ResourceHealth.cs")));

        Assert.Contains("CardParts.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\", \"", source, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- behaviour pin

    /// <summary>
    /// A single-resource box with a reading and a <c>now</c> still ends its line with the owner's separator and the
    /// age — <c>Resource Health, 40 min ago</c> — through <see cref="ResourceHealthText.Of"/>, so the refactor changed
    /// the alias's value, not the words it says.
    /// </summary>
    [Fact]
    public void ASingleResourceBoxLineEndsWithTheOwnerSeparatorAndTheAge()
    {
        var report = new ResourceHealthReport(Read, new Dictionary<string, ResourceHealthReading>(StringComparer.OrdinalIgnoreCase)
        {
            [KeyVault] = new("available", ResourceHealthReading.FromResourceHealth, Read)
        });
        var now = Read.AddMinutes(40);

        var line = ResourceHealthText.Of([KeyVault], report, now, TimeZoneInfo.Utc)!.Line;

        Assert.Equal("Resource Health, 40 min ago", line);
        Assert.EndsWith($"{CardParts.PartSeparator}{TimeText.Ago(Read, now)}", line, StringComparison.Ordinal);
    }
}
