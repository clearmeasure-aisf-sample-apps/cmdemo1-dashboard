using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="DeploymentActivity" /> keeps a private name for each of the three comma leads of an activity line -
/// the age lead (<c>, 3 min</c>), the by lead of a deployment that is executing (<c>, by ai-ops</c>) and the
/// started-by lead of the last ended deployment's line (<c>, started by ai-ops</c>) - but reads every value from the
/// owner <c>CardParts.PartSeparator</c>, the one separator for comma lists in the Health namespace, instead of
/// keeping its own quoted literal. The app declares <c>InternalsVisibleTo</c>, so the internal owner is referenced
/// directly; the private consts on the reader are pinned by reflection, the way <see cref="CardPartsSeparatorReadersTests" />
/// and <see cref="ClusterTextPartSeparatorOwnerTests" /> pin their aliases.
/// </summary>
public class DeploymentActivityPartSeparatorReaderTests
{
    private static FieldInfo Owner =>
        typeof(CardParts).GetField(nameof(CardParts.PartSeparator), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static FieldInfo ReaderOf(string name) =>
        typeof(DeploymentActivity).GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!;

    private const string CommaSpace = "\", \"";

    // ---------------------------------------------------------------- the owner

    /// <summary>The owner is a compile-time const holding a comma and a space.</summary>
    [Fact]
    public void TheOwnerIsALiteralCommaAndSpace()
    {
        Assert.True(Owner.IsLiteral, "CardParts.PartSeparator is a compile-time const.");
        Assert.Equal(", ", CardParts.PartSeparator);
    }

    // ---------------------------------------------------------------- the reader leads

    /// <summary>The age lead is a compile-time const equal to the owner's value.</summary>
    [Fact]
    public void TheAgeLeadReadsTheOwner()
    {
        var field = ReaderOf("AgeLead");

        Assert.True(field.IsLiteral, "DeploymentActivity.AgeLead is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator, field.GetValue(null));
    }

    /// <summary>The by lead is a compile-time const of the owner's value and the word by.</summary>
    [Fact]
    public void TheByLeadReadsTheOwner()
    {
        var field = ReaderOf("ByLead");

        Assert.True(field.IsLiteral, "DeploymentActivity.ByLead is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator + "by ", field.GetValue(null));
    }

    /// <summary>The started-by lead is a compile-time const of the owner's value and the started-by words.</summary>
    [Fact]
    public void TheStartedByLeadReadsTheOwner()
    {
        var field = ReaderOf("StartedByLead");

        Assert.True(field.IsLiteral, "DeploymentActivity.StartedByLead is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator + DeploymentText.StartedByWords, field.GetValue(null));
    }

    /// <summary>The brief by lead has no comma and keeps its own space lead, not the owner's.</summary>
    [Fact]
    public void TheBriefByLeadKeepsItsOwnSpaceLead()
    {
        var field = ReaderOf("BriefByLead");

        Assert.True(field.IsLiteral, "DeploymentActivity.BriefByLead is a compile-time const.");
        Assert.Equal(" by ", field.GetValue(null));
    }

    // ---------------------------------------------------------------- source guards

    /// <summary>The reader's source names the owner and holds no quoted comma-and-space literal of its own.</summary>
    [Fact]
    public void TheReaderNamesTheOwnerAndHoldsNoQuotedCommaLiteral()
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Health", "DeploymentActivity.cs")));

        Assert.Contains("CardParts.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain("AgeLead = " + CommaSpace, source, StringComparison.Ordinal);
        Assert.DoesNotContain("ByLead = " + CommaSpace + "by ", source, StringComparison.Ordinal);
        Assert.DoesNotContain(CommaSpace + " + DeploymentText.StartedByWords", source, StringComparison.Ordinal);
    }
}
