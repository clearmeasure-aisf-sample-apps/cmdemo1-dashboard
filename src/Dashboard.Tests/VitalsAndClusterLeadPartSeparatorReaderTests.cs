using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="VitalsText" />'s private <c>OfWhichLead</c> and <see cref="ClusterText" />'s private
/// <c>UsedOfWhatItOffers</c> — the two lead clauses that still began with their own hand-typed copy of
/// <c>", "</c> — now compose from the owner <c>CardParts.PartSeparator</c>, the one separator for comma lists
/// in the Health namespace, so they can never drift from every other card line. The app declares
/// <c>InternalsVisibleTo</c>, so the internal owner is referenced directly; the private consts on the readers
/// are pinned by reflection, the way <see cref="ResourceHealthTextAgeLeadOwnerTests" /> and
/// <see cref="DeploymentActivityPartSeparatorReaderTests" /> pin their aliases.
/// </summary>
public class VitalsAndClusterLeadPartSeparatorReaderTests
{
    private static FieldInfo Owner =>
        typeof(CardParts).GetField(nameof(CardParts.PartSeparator), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static FieldInfo OfWhichLead =>
        typeof(VitalsText).GetField("OfWhichLead", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static FieldInfo UsedOfWhatItOffers =>
        typeof(ClusterText).GetField("UsedOfWhatItOffers", BindingFlags.NonPublic | BindingFlags.Static)!;

    // ---------------------------------------------------------------- the owner

    /// <summary>The owner is a compile-time const holding a comma and a space.</summary>
    [Fact]
    public void TheOwnerIsALiteralCommaAndSpace()
    {
        Assert.True(Owner.IsLiteral, "CardParts.PartSeparator is a compile-time const.");
        Assert.Equal(", ", CardParts.PartSeparator);
    }

    // ---------------------------------------------------------------- the reader leads

    /// <summary>
    /// <c>VitalsText.OfWhichLead</c> is a compile-time const of the owner's value and the of-which words,
    /// not a second <c>", of which "</c> literal.
    /// </summary>
    [Fact]
    public void TheOfWhichLeadReadsTheOwner()
    {
        Assert.True(OfWhichLead.IsLiteral, "VitalsText.OfWhichLead is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator + "of which ", OfWhichLead.GetValue(null));
        Assert.StartsWith(CardParts.PartSeparator, (string)OfWhichLead.GetValue(null)!);
    }

    /// <summary>
    /// <c>ClusterText.UsedOfWhatItOffers</c> is a compile-time const of the owner's value and the meter-label
    /// tail, not a second <c>", used of what it offers"</c> literal.
    /// </summary>
    [Fact]
    public void TheUsedOfWhatItOffersReadsTheOwner()
    {
        Assert.True(UsedOfWhatItOffers.IsLiteral, "ClusterText.UsedOfWhatItOffers is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator + "used of what it offers", UsedOfWhatItOffers.GetValue(null));
        Assert.StartsWith(CardParts.PartSeparator, (string)UsedOfWhatItOffers.GetValue(null)!);
    }

    // ---------------------------------------------------------------- source guards

    /// <summary>
    /// <c>ProcessVitals.cs</c> names the owner on the <c>OfWhichLead</c> declaration line and holds no quoted
    /// <c>", of which "</c> const literal. Scans only the const declaration lines to avoid false positives on
    /// unrelated <c>", "</c> text elsewhere in the file.
    /// </summary>
    [Fact]
    public void TheVitalsSourceNamesTheOwnerOnTheConstLine()
    {
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Health", "ProcessVitals.cs"));
        var constLines = source.Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.StartsWith("private const string OfWhichLead", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(constLines);
        foreach (var line in constLines)
        {
            Assert.Contains("CardParts.PartSeparator", line, StringComparison.Ordinal);
            Assert.DoesNotContain("\", of which \"", line, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// <c>ClusterText.cs</c> names the owner on the <c>UsedOfWhatItOffers</c> declaration line and holds no
    /// quoted <c>", used of what it offers"</c> const literal. Scans only the const declaration lines.
    /// </summary>
    [Fact]
    public void TheClusterSourceNamesTheOwnerOnTheConstLine()
    {
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Cluster", "ClusterText.cs"));
        var constLines = source.Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.StartsWith("private const string UsedOfWhatItOffers", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(constLines);
        foreach (var line in constLines)
        {
            Assert.Contains("CardParts.PartSeparator", line, StringComparison.Ordinal);
            Assert.DoesNotContain("\", used of what it offers\"", line, StringComparison.Ordinal);
        }
    }

    // ---------------------------------------------------------------- behaviour pins

    /// <summary>
    /// <see cref="VitalsText.MemoryDetail" /> for a working set of 412 MB with a 96 MB heap and 41 threads
    /// still says <c>Working set 412 MB, of which managed heap 96 MB; 41 threads</c>: the refactor changed the
    /// alias's value, not the words it says.
    /// </summary>
    [Fact]
    public void MemoryDetailStillSaysTheOfWhichClauseThroughTheOwnerSeparator()
    {
        var vitals = new ProcessVitals(null, 412, 96, 41, null, null, null);

        Assert.Equal("Working set 412 MB, of which managed heap 96 MB; 41 threads", VitalsText.MemoryDetail(vitals));
    }

    /// <summary>
    /// <see cref="ClusterText.NodeCpuLabel" /> and <see cref="ClusterText.NodeMemoryLabel" /> still end with
    /// <c>, used of what it offers</c>: the refactor changed the alias's value, not the words it says.
    /// </summary>
    [Fact]
    public void NodeMeterLabelsStillEndWithTheUsedOfWhatItOffersTail()
    {
        var node = ClusterFixture.Node();

        Assert.EndsWith($"{CardParts.PartSeparator}used of what it offers", ClusterText.NodeCpuLabel(node), StringComparison.Ordinal);
        Assert.EndsWith($"{CardParts.PartSeparator}used of what it offers", ClusterText.NodeMemoryLabel(node), StringComparison.Ordinal);
    }
}
