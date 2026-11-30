using System.Reflection;
using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="BuildText" /> and <see cref="HealthDetailText" /> read their comma separator from the owner
/// <c>CardParts.PartSeparator</c> instead of keeping their own quoted literal, so a card line on the Code card never
/// drifts from a card line on the Health card. The app declares <c>InternalsVisibleTo</c>, so the internal owner is
/// referenced directly; the private consts on <see cref="BuildText" /> and <see cref="HealthDetailText" /> are pinned
/// by reflection, the way <see cref="ClusterTextPartSeparatorOwnerTests" /> pins <c>ClusterText.PartSeparator</c>.
/// </summary>
public class CardPartsSeparatorOwnerTests
{
    private static FieldInfo BuildTextField =>
        typeof(BuildText).GetField("ListSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static FieldInfo HealthDetailField =>
        typeof(HealthDetailText).GetField("ListSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    // ---------------------------------------------------------------- the owner

    /// <summary>
    /// The owner's separator is the literal <c>", "</c>: a compile-time const, not a computed value.
    /// </summary>
    [Fact]
    public void OwnerIsALiteralConstEqualToCommaSpace()
    {
        var field = typeof(CardParts).GetField("PartSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;
        Assert.True(field.IsLiteral, "CardParts.PartSeparator is a compile-time const.");
        Assert.Equal(", ", field.GetValue(null));
    }

    // ---------------------------------------------------------------- the aliases

    /// <summary>
    /// <see cref="BuildText.ListSeparator" /> is a compile-time const alias of the owner's value, not a second
    /// literal.
    /// </summary>
    [Fact]
    public void BuildTextListSeparatorIsAConstAliasOfTheOwner()
    {
        Assert.True(BuildTextField.IsLiteral, "BuildText.ListSeparator is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator, BuildTextField.GetValue(null));
    }

    /// <summary>
    /// <see cref="HealthDetailText.ListSeparator" /> is a compile-time const alias of the owner's value, not a second
    /// literal.
    /// </summary>
    [Fact]
    public void HealthDetailListSeparatorIsAConstAliasOfTheOwner()
    {
        Assert.True(HealthDetailField.IsLiteral, "HealthDetailText.ListSeparator is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator, HealthDetailField.GetValue(null));
    }

    // ---------------------------------------------------------------- behaviour pins

    /// <summary>
    /// Two shares of the language bar: <c>C# 73 %, Razor 12 %</c>. Splitting <see cref="BuildText.Describe" /> on the
    /// owner's separator gives exactly the two parts, in order.
    /// </summary>
    [Fact]
    public void DescribeSplitsOnTheOwnerSeparatorIntoTheExpectedParts()
    {
        LanguageShare[] shares = [
            new("C#", 61234, 73.4, 1),
            new("Razor", 9000, 11.2, 2),
        ];

        var parts = BuildText.Describe(shares).Split(CardParts.PartSeparator);

        Assert.Equal(2, parts.Length);
        Assert.Equal("C# 73 %", parts[0]);
        Assert.Equal("Razor 11 %", parts[1]);
    }

    /// <summary>
    /// Two not-healthy entries: <c>Not healthy: DataAccess (Unhealthy: Login failed), LlmGateway (Degraded)</c>.
    /// Splitting the part after the lead on the owner's separator gives exactly the two parts, in order.
    /// </summary>
    [Fact]
    public void FailedSplitsOnTheOwnerSeparatorIntoTheExpectedParts()
    {
        var detail = new HealthDetail(
            [
                new HealthCheckEntry("DataAccess", CheckState.Unhealthy, "Login failed"),
                new HealthCheckEntry("LlmGateway", CheckState.Degraded),
            ],
            DateTimeOffset.UtcNow);

        var line = HealthDetailText.Failed(detail)!;
        var listPart = line["Not healthy: ".Length..];
        var parts = listPart.Split(CardParts.PartSeparator);

        Assert.Equal(2, parts.Length);
        Assert.Equal("DataAccess (Unhealthy: Login failed)", parts[0]);
        Assert.Equal("LlmGateway (Degraded)", parts[1]);
    }

    // ---------------------------------------------------------------- source guards

    /// <summary>
    /// <c>BuildText.cs</c> names the owner and holds no quoted <c>", "</c> const literal.
    /// </summary>
    [Fact]
    public void BuildTextNamesTheOwnerAndHoldsNoQuotedCommaLiteral()
    {
        const string literal = "\", \"";
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Health", "BuildText.cs"));

        Assert.Contains("CardParts.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain(literal, source, StringComparison.Ordinal);
    }

    /// <summary>
    /// <c>HealthDetail.cs</c> names the owner and holds no quoted <c>", "</c> const literal.
    /// </summary>
    [Fact]
    public void HealthDetailNamesTheOwnerAndHoldsNoQuotedCommaLiteral()
    {
        const string literal = "\", \"";
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Health", "HealthDetail.cs"));

        Assert.Contains("CardParts.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain(literal, source, StringComparison.Ordinal);
    }
}
