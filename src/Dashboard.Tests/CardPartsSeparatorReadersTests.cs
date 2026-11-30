using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="CostText" />, <see cref="VersionAssessment" /> and <see cref="TrafficPlan" /> each keep a private name
/// for the comma separator of their own list but read the value from the owner <c>CardParts.PartSeparator</c>, the
/// one separator for comma lists in the Health namespace, instead of keeping a second quoted literal. The app
/// declares <c>InternalsVisibleTo</c>, so the internal owner is referenced directly; the private consts on the
/// readers are pinned by reflection, the way <see cref="CardPartsSeparatorOwnerTests" /> and
/// <see cref="ClusterTextPartSeparatorOwnerTests" /> pin their aliases.
/// </summary>
public class CardPartsSeparatorReadersTests
{
    private static FieldInfo Owner =>
        typeof(CardParts).GetField(nameof(CardParts.PartSeparator), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static FieldInfo ReaderOf(Type reader, string name) =>
        reader.GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!;

    // ---------------------------------------------------------------- the owner

    /// <summary>The owner is a compile-time const holding a comma and a space.</summary>
    [Fact]
    public void TheOwnerIsALiteralCommaAndSpace()
    {
        Assert.True(Owner.IsLiteral, "CardParts.PartSeparator is a compile-time const.");
        Assert.Equal(", ", CardParts.PartSeparator);
    }

    // ---------------------------------------------------------------- the reader aliases

    /// <summary>Each reader's private name is a compile-time const alias of the owner's value, not a second literal.</summary>
    [Theory]
    [InlineData(typeof(CostText), nameof(CostText))]
    public void TheCostServicesReadTheOwner(Type reader, string readerName)
    {
        var field = ReaderOf(reader, "ServiceSeparator");

        Assert.True(field.IsLiteral, $"{readerName}.ServiceSeparator is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator, field.GetValue(null));
    }

    /// <summary>The node list's private name is a compile-time const alias of the owner's value, not a second literal.</summary>
    [Fact]
    public void TheVersionNodesReadTheOwner()
    {
        var field = ReaderOf(typeof(VersionAssessment), "NodeSeparator");

        Assert.True(field.IsLiteral, "VersionAssessment.NodeSeparator is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator, field.GetValue(null));
    }

    /// <summary>The target list's private name is a compile-time const alias of the owner's value, not a second literal.</summary>
    [Fact]
    public void TheTrafficTargetsReadTheOwner()
    {
        var field = ReaderOf(typeof(TrafficPlan), "TargetSeparator");

        Assert.True(field.IsLiteral, "TrafficPlan.TargetSeparator is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator, field.GetValue(null));
    }

    // ---------------------------------------------------------------- source guards

    /// <summary>Each reader's source names the owner and holds no quoted <c>", "</c> const literal.</summary>
    [Theory]
    [InlineData("CostReport.cs")]
    [InlineData("VersionAssessment.cs")]
    [InlineData("TrafficPlan.cs")]
    public void TheReaderNamesTheOwnerAndHoldsNoQuotedCommaLiteral(string fileName)
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Health", fileName)));

        Assert.Contains("CardParts.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\", \"", source, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- behaviour pins

    /// <summary>
    /// Two services of a cost's month, <c>Most September: SQL Database $0.97, Azure Container Apps $0.62</c>, split on
    /// the owner's separator into the two services in order. The report names a month the rendering stands outside,
    /// so the line says that month's name, <c>in September</c>.
    /// </summary>
    [Fact]
    public void TheCostServicesLineSplitsOnTheOwnerSeparator()
    {
        var now = new DateTimeOffset(2026, 10, 15, 12, 0, 0, TimeSpan.Zero);
        var report = new CostReport(new DateTimeOffset(2026, 9, 1, 0, 0, 0, TimeSpan.Zero), "USD", DateOnly.FromDateTime(new DateTime(2026, 9, 1)), null, []);
        CostService[] services =
        [
            new("SQL Database", 0.97),
            new("Azure Container Apps", 0.62)
        ];

        var parts = CostText.Services(services, report, now)!.Split(CardParts.PartSeparator);

        Assert.Equal(2, parts.Length);
        Assert.Equal("Most in September: SQL Database $0.97", parts[0]);
        Assert.Equal("Azure Container Apps $0.62", parts[1]);
    }

    /// <summary>
    /// Three targets of a plan, <c>Traffic started: 2 requests a second for 60 s to a at x, b at y, c at z</c>, split
    /// on the owner's separator into the rate lead and the three targets in order.
    /// </summary>
    [Fact]
    public void TheTrafficStartSentenceSplitsOnTheOwnerSeparator()
    {
        var plan = new TrafficPlan("uat", [new Uri("https://uat.example.net")], ["a at x", "b at y", "c at z"]);

        var parts = plan.Started(TrafficRun.Default).Split(CardParts.PartSeparator);

        Assert.Equal(3, parts.Length);
        Assert.Equal("Traffic started: 2 requests a second for 60 s to a at x", parts[0]);
        Assert.Equal("b at y", parts[1]);
        Assert.Equal("c at z", parts[2]);
    }
}
