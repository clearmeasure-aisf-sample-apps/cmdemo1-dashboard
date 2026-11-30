using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="ResourceHealthText" /> keeps its own private name <c>AgeLead</c> for the lead it puts before the age of
/// the oldest reading, but reads its value from the owner <c>CardParts.PartSeparator</c>, the one comma separator in
/// the Health namespace, instead of keeping a second quoted <c>", "</c> literal. The app declares
/// <c>InternalsVisibleTo</c>, so the internal owner is referenced directly; the private const on the reader is pinned
/// by reflection, the way <see cref="CardPartsSeparatorReadersTests" /> pins its reader aliases.
/// </summary>
public class ResourceHealthTextAgeLeadOwnerTests
{
    private static readonly DateTimeOffset Read = new(2026, 10, 4, 21, 37, 0, TimeSpan.Zero);

    private const string Id = "/subscriptions/s/resourceGroups/rg/providers/Microsoft.KeyVault/vaults/kv1";

    private static FieldInfo Owner =>
        typeof(CardParts).GetField(nameof(CardParts.PartSeparator), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static FieldInfo AgeLead =>
        typeof(ResourceHealthText).GetField("AgeLead", BindingFlags.NonPublic | BindingFlags.Static)!;

    // ---------------------------------------------------------------- the owner

    /// <summary>The owner is a compile-time const holding a comma and a space.</summary>
    [Fact]
    public void TheOwnerIsALiteralCommaAndSpace()
    {
        Assert.True(Owner.IsLiteral, "CardParts.PartSeparator is a compile-time const.");
        Assert.Equal(", ", CardParts.PartSeparator);
    }

    // ---------------------------------------------------------------- the reader alias

    /// <summary>The age lead's private name is a compile-time const alias of the owner's value, not a second literal.</summary>
    [Fact]
    public void TheAgeLeadReadsTheOwner()
    {
        Assert.True(AgeLead.IsLiteral, "ResourceHealthText.AgeLead is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator, AgeLead.GetValue(null));
    }

    // ---------------------------------------------------------------- source guards

    /// <summary>The reader's source names the owner and holds no quoted <c>", "</c> const literal.</summary>
    [Fact]
    public void TheReaderNamesTheOwnerAndHoldsNoQuotedCommaLiteral()
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Health", "ResourceHealth.cs")));

        Assert.Contains("CardParts.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\", \"", source, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- behaviour pins

    /// <summary>
    /// A single-resource box with a reading and a moment to measure from still ends its line with the owner's comma
    /// lead and the age: <c>Resource Health, 3 min ago</c>. The behaviour is unchanged because the const value is
    /// identical, but the pin proves the lead is the owner's separator, not a dropped literal.
    /// </summary>
    [Fact]
    public void TheSingleResourceLineEndsWithTheOwnerLeadAndAge()
    {
        var now = Read.AddMinutes(3);
        var reading = new ResourceHealthReading("available", ResourceHealthReading.FromResourceHealth, Read);
        var report = new ResourceHealthReport(Read, new Dictionary<string, ResourceHealthReading>(StringComparer.OrdinalIgnoreCase) { [Id] = reading });

        var line = ResourceHealthText.Of([Id], report, now, TimeZoneInfo.Utc)!.Line;

        Assert.EndsWith(", 3 min ago", line, StringComparison.Ordinal);
        Assert.StartsWith("Resource Health", line, StringComparison.Ordinal);
    }
}
