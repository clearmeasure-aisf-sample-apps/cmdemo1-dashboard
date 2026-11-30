using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="ResourceHealthText" /> keeps a private name, <c>AgeLead</c>, for the comma it leads the age of the
/// oldest reading with on a box line - <c>Resource Health, 40 min ago</c> - but reads the value from the owner
/// <c>CardParts.PartSeparator</c>, the one separator for comma lists in the Health namespace, instead of keeping a
/// second quoted literal. The app declares <c>InternalsVisibleTo</c>, so the internal owner is referenced directly;
/// the private const on the reader is pinned by reflection, the way <see cref="CardPartsSeparatorReadersTests" />
/// pins its aliases.
/// </summary>
public class ResourceHealthTextAgeLeadOwnerTests
{
    private static FieldInfo AgeLead =>
        typeof(ResourceHealthText).GetField("AgeLead", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static string Source(string fileName) =>
        File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Health", fileName));

    // ---------------------------------------------------------------- the alias

    /// <summary>The reader's private name is a compile-time const alias of the owner's value, not a second literal.</summary>
    [Fact]
    public void TheAgeLeadIsALiteralThatReadsTheOwner()
    {
        Assert.True(AgeLead.IsLiteral, "ResourceHealthText.AgeLead is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator, AgeLead.GetValue(null));
    }

    // ---------------------------------------------------------------- source guard

    /// <summary>
    /// The reader's source names the owner and holds no quoted <c>", "</c> const literal: the age lead of a box line
    /// says its owner and no second copy of the comma and a space.
    /// </summary>
    [Fact]
    public void TheReaderNamesTheOwnerAndHoldsNoQuotedCommaLiteral()
    {
        var source = Source("ResourceHealth.cs");

        Assert.Contains("CardParts.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain("const string AgeLead = \", \"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("= \", \";", source, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- behaviour pins

    /// <summary>
    /// A single-resource box with a reading and a moment says its age after the owner's separator on the line:
    /// <c>Resource Health, 40 min ago</c> ends in <c>, 40 min ago</c>. The comma before the age is the owner's value,
    /// not a second literal the reader kept.
    /// </summary>
    [Fact]
    public void TheSingleResourceLineEndsInTheAgeLeadCommaAndAge()
    {
        var now = Containers.Read.AddMinutes(40);
        var report = Containers.Report(Containers.Reading.Of(Containers.KeyVault, "available", summary: "No incidents reported."));

        var words = ResourceHealthText.Of([Containers.KeyVault], report, now, TimeZoneInfo.Utc)!;

        Assert.Equal("Resource Health, 40 min ago", words.Line);
        Assert.EndsWith(CardParts.PartSeparator + "40 min ago", words.Line, StringComparison.Ordinal);
        Assert.StartsWith("Resource Health", words.Line, StringComparison.Ordinal);
        Assert.DoesNotContain("Resource Health ", words.Line, StringComparison.Ordinal);
    }

    /// <summary>
    /// A single-resource box with a reading but no moment to measure from says the origin alone, with no age and no
    /// trailing comma: the owner's separator is said only when there is an age to lead it with.
    /// </summary>
    [Fact]
    public void TheSingleResourceLineSaysNoAgeAndNoCommaWithoutAMoment()
    {
        var report = Containers.Report(Containers.Reading.Of(Containers.KeyVault, "available", summary: "No incidents reported."));

        var words = ResourceHealthText.Of([Containers.KeyVault], report, null, TimeZoneInfo.Utc)!;

        Assert.Equal("Resource Health", words.Line);
        Assert.DoesNotContain(CardParts.PartSeparator, words.Line, StringComparison.Ordinal);
    }
}
