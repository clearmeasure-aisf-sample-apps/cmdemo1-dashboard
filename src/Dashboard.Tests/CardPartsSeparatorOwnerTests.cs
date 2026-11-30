using System.Reflection;
using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="BuildText" /> and <see cref="HealthDetailText" /> read their comma list separator from the owner
/// <c>CardParts.PartSeparator</c> instead of keeping their own quoted literal, so the Code and Health card lines never
/// drift apart. The app declares <c>InternalsVisibleTo</c>, so the internal owner is referenced directly; the private
/// consts on the readers are pinned by reflection, the way <see cref="ClusterTextPartSeparatorOwnerTests" /> pins its alias.
/// </summary>
public class CardPartsSeparatorOwnerTests
{
    private static readonly DateTimeOffset ReadAt = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

    private static FieldInfo ListSeparatorOf(Type type) =>
        type.GetField("ListSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static string Source(string fileName) =>
        File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Health", fileName));

    // ---------------------------------------------------------------- the owner

    /// <summary>The owner is a compile-time const holding a comma and a space.</summary>
    [Fact]
    public void TheOwnerIsALiteralCommaAndSpace()
    {
        var owner = typeof(CardParts).GetField(nameof(CardParts.PartSeparator), BindingFlags.NonPublic | BindingFlags.Static)!;

        Assert.True(owner.IsLiteral, "CardParts.PartSeparator is a compile-time const.");
        Assert.Equal(", ", CardParts.PartSeparator);
    }

    // ---------------------------------------------------------------- the aliases

    /// <summary>Each reader's private name is a compile-time const alias of the owner's value, not a second literal.</summary>
    [Theory]
    [InlineData(typeof(BuildText))]
    [InlineData(typeof(HealthDetailText))]
    public void TheReaderAliasesTheOwner(Type reader)
    {
        var field = ListSeparatorOf(reader);

        Assert.True(field.IsLiteral, $"{reader.Name}.ListSeparator is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator, field.GetValue(null));
    }

    // ---------------------------------------------------------------- behaviour pins

    /// <summary>Two shares in words, <c>C# 73 %, Razor 27 %</c>, split on the owner's separator into the two shares in order.</summary>
    [Fact]
    public void TheBarInWordsSplitsOnTheOwnerSeparator()
    {
        LanguageShare[] shares = [new("C#", 730, 73, 1), new("Razor", 270, 27, 2)];

        var parts = BuildText.Describe(shares).Split(CardParts.PartSeparator);

        Assert.Equal(2, parts.Length);
        Assert.Equal("C# 73 %", parts[0]);
        Assert.Equal("Razor 27 %", parts[1]);
    }

    /// <summary>
    /// Two entries that are not healthy, <c>Not healthy: DataAccess (Unhealthy: Login failed), LlmGateway (Degraded)</c>,
    /// split on the owner's separator into the two entries in order.
    /// </summary>
    [Fact]
    public void TheNotHealthyListSplitsOnTheOwnerSeparator()
    {
        var detail = new HealthDetail(
        [
            new HealthCheckEntry("DataAccess", CheckState.Unhealthy, "Login failed"),
            new HealthCheckEntry("LlmGateway", CheckState.Degraded),
            new HealthCheckEntry("Cache", CheckState.Healthy),
        ], ReadAt);

        var parts = HealthDetailText.Failed(detail)!.Split(CardParts.PartSeparator);

        Assert.Equal(2, parts.Length);
        Assert.Equal("Not healthy: DataAccess (Unhealthy: Login failed)", parts[0]);
        Assert.Equal("LlmGateway (Degraded)", parts[1]);
    }

    // ---------------------------------------------------------------- source guard

    /// <summary>Each reader's source names the owner and holds no quoted <c>", "</c> const literal.</summary>
    [Theory]
    [InlineData("BuildText.cs")]
    [InlineData("HealthDetail.cs")]
    public void TheReaderNamesTheOwnerAndHoldsNoQuotedCommaLiteral(string fileName)
    {
        var source = Source(fileName);

        Assert.Contains("CardParts.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain("const string ListSeparator = \", \"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("= \", \";", source, StringComparison.Ordinal);
    }
}
