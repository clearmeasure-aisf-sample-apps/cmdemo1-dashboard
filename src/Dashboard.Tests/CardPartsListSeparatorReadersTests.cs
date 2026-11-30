using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="HistoryText" />, <see cref="FreezeText" /> and <see cref="NamedList" /> read their comma list separator
/// from the owner <c>CardParts.PartSeparator</c> instead of keeping their own quoted literal, so the history strip,
/// the freeze's covered names and the named list never drift from the card line. The app declares
/// <c>InternalsVisibleTo</c>, so the internal owner is referenced directly; the private consts on the readers are
/// pinned by reflection, the way <see cref="CardPartsSeparatorOwnerTests" /> pins its aliases.
/// </summary>
public class CardPartsListSeparatorReadersTests
{
    private static FieldInfo ListSeparatorOf(Type type) =>
        type.GetField("ListSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static string Source(string fileName) =>
        File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Health", fileName));

    // ---------------------------------------------------------------- the aliases

    /// <summary>Each reader's private name is a compile-time const alias of the owner's value, not a second literal.</summary>
    [Theory]
    [InlineData(typeof(HistoryText))]
    [InlineData(typeof(FreezeText))]
    [InlineData(typeof(NamedList))]
    public void TheReaderAliasesTheOwner(Type reader)
    {
        var field = ListSeparatorOf(reader);

        Assert.True(field.IsLiteral, $"{reader.Name}.ListSeparator is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator, field.GetValue(null));
    }

    // ---------------------------------------------------------------- behaviour pins

    /// <summary>
    /// A mixed history - healthy, healthy, unreachable - counts as <c>Last 3 checks: 2 healthy, 1 unreachable</c>,
    /// split on the owner's separator into the counted parts in order.
    /// </summary>
    [Fact]
    public void TheCountedHistorySplitsOnTheOwnerSeparator()
    {
        var at = new DateTimeOffset(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
        var history = new[]
        {
            new ProbeResult(HealthState.Healthy, 200, 85, at),
            new ProbeResult(HealthState.Healthy, 200, 90, at),
            new ProbeResult(HealthState.Unreachable, null, null, at)
        };

        var text = HistoryText.Describe(history);
        var afterCount = text.Split(':').Last();

        var parts = afterCount.Trim().Split(CardParts.PartSeparator);

        Assert.Equal(2, parts.Length);
        Assert.Equal("2 healthy", parts[0]);
        Assert.Equal("1 unreachable", parts[1]);
    }

    /// <summary>A freeze covering two names, <c>demo-ui, demo-system</c>, joined by the owner's separator.</summary>
    [Fact]
    public void TheFreezeCoveredJoinsOnTheOwnerSeparator()
    {
        Assert.Equal("demo-ui, demo-system", FreezeText.Covered(["demo-ui", "demo-system"]));
    }

    /// <summary>Three names joined as a sentence, <c>a, b and c</c>, where the list separator is the owner's.</summary>
    [Fact]
    public void TheNamedListJoinUsesTheOwnerSeparator()
    {
        Assert.Equal("a, b and c", NamedList.Join(["a", "b", "c"]));
    }

    // ---------------------------------------------------------------- source guard

    /// <summary>Each reader's source names the owner and holds no quoted <c>", "</c> const literal.</summary>
    [Theory]
    [InlineData("HistoryText.cs")]
    [InlineData("FreezeText.cs")]
    [InlineData("NamedList.cs")]
    public void TheReaderNamesTheOwnerAndHoldsNoQuotedCommaLiteral(string fileName)
    {
        var source = Source(fileName);

        Assert.Contains("CardParts.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain("const string ListSeparator = \", \"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("= \", \";", source, StringComparison.Ordinal);
    }
}
