using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="DeploymentActivity" /> keeps a private name for each of its three leads to who started a
/// deployment (<see cref="CardParts.PartSeparator"/> the age, by and started-by leads) but reads the value of
/// the comma separator from the owner <c>CardParts.PartSeparator</c>, instead of keeping its own quoted
/// <c>", "</c> literals. The app declares <c>InternalsVisibleTo</c>, so the internal owner is referenced
/// directly; the private consts on <see cref="DeploymentActivity" /> are pinned by reflection, the way
/// <see cref="CardPartsSeparatorReadersTests" /> pins the aliases of <c>CostText</c>, <c>VersionAssessment</c>
/// and <c>TrafficPlan</c>.
/// </summary>
public class DeploymentActivityPartSeparatorReaderTests
{
    private static FieldInfo Owner =>
        typeof(CardParts).GetField(nameof(CardParts.PartSeparator), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static FieldInfo ReaderOf(string name) =>
        typeof(DeploymentActivity).GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!;

    // ---------------------------------------------------------------- the owner

    /// <summary>The owner is a compile-time const holding a comma and a space.</summary>
    [Fact]
    public void TheOwnerIsALiteralCommaAndSpace()
    {
        Assert.True(Owner.IsLiteral, "CardParts.PartSeparator is a compile-time const.");
        Assert.Equal(", ", CardParts.PartSeparator);
    }

    // ---------------------------------------------------------------- the reader aliases

    /// <summary>
    /// Each of the three leads' private names is a compile-time const reading the owner's value,
    /// not a second literal of its own: the age lead reads <see cref="CardParts.PartSeparator"/> alone,
    /// the by lead reads it plus <c>by </c>, and the started-by lead reads it plus
    /// <see cref="DeploymentText.StartedByWords"/>.
    /// </summary>
    [Theory]
    [InlineData("AgeLead")]
    [InlineData("ByLead")]
    [InlineData("StartedByLead")]
    public void EachLeadIsALiteralReadingTheOwner(string readerName)
    {
        var field = ReaderOf(readerName);

        Assert.True(field.IsLiteral, $"{readerName} is a compile-time const.");

        var expected = readerName switch
        {
            "AgeLead" => CardParts.PartSeparator,
            "ByLead" => CardParts.PartSeparator + "by ",
            "StartedByLead" => CardParts.PartSeparator + DeploymentText.StartedByWords,
            _ => throw new InvalidOperationException($"Unknown lead {readerName}")
        };

        Assert.Equal(expected, field.GetValue(null));
    }

    // ---------------------------------------------------------------- source guards

    /// <summary>
    /// The three leads' const declarations in <c>DeploymentActivity.cs</c> each read the owner
    /// <see cref="CardParts.PartSeparator"/> and hold no quoted <c>", "</c> literal of their own: the age
    /// lead is the owner alone, the by lead the owner plus <c>by </c>, and the started-by lead the owner plus
    /// <see cref="DeploymentText.StartedByWords"/>. <c>BriefByLead</c> holds no comma and stays unchanged.
    /// </summary>
    [Theory]
    [InlineData("AgeLead", "CardParts.PartSeparator")]
    [InlineData("ByLead", "CardParts.PartSeparator + \"by \"")]
    [InlineData("StartedByLead", "CardParts.PartSeparator + DeploymentText.StartedByWords")]
    public void EachLeadDeclaresTheOwnerAndHoldsNoQuotedCommaLiteral(string fieldName, string expectedRightHandSide)
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Health", "DeploymentActivity.cs")));
        var line = Assert.Single(source.Split('\n'), line => line.Contains($"private const string {fieldName} ="));

        Assert.Contains(expectedRightHandSide, line, StringComparison.Ordinal);
        Assert.DoesNotContain("\", \"", line, StringComparison.Ordinal);
    }

    /// <summary>
    /// <c>BriefByLead</c> holds no comma and stays as its own <c> by </c> literal; it does not read the owner.
    /// </summary>
    [Fact]
    public void TheBriefLeadKeepsItsOwnNoCommaLiteral()
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Health", "DeploymentActivity.cs")));
        var line = Assert.Single(source.Split('\n'), line => line.Contains("private const string BriefByLead ="));

        Assert.DoesNotContain("CardParts.PartSeparator", line, StringComparison.Ordinal);
        Assert.DoesNotContain(",", line, StringComparison.Ordinal);
    }
}
