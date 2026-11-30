using System.Globalization;
using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="Plural.Of(long, string, string?)" /> groups its count with the one owner, <see cref="Shares.CountFormat" />,
/// read through its own private <c>CountFormat</c> alias the way <see cref="BuildText" />'s and <see cref="DatabaseText" />'s
/// private <c>CountFormat</c> aliases do, so the phrase can never drift from the owner. The app declares
/// <c>InternalsVisibleTo</c> for <c>Dashboard.Tests</c>, so the internal owner is referenced directly; the private
/// alias is pinned by reflection.
/// </summary>
public class PluralCountFormatOwnerTests
{
    // ---------------------------------------------------------------- the reader's alias

    /// <summary><see cref="Plural" />'s private <c>CountFormat</c> is a const alias of the owner's value.</summary>
    [Fact]
    public void PluralCountFormatReadsTheOwner()
    {
        var field = typeof(Plural).GetField("CountFormat", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, "Plural.CountFormat is a compile-time const.");
        Assert.Equal(Shares.CountFormat, field.GetValue(null));
    }

    // ---------------------------------------------------------------- the phrase's words

    /// <summary>The grouped phrase keeps its words: <c>84,210 rows</c>, <c>1 row</c>, and <c>0 rows</c>.</summary>
    [Theory]
    [InlineData(0L, "0 rows")]
    [InlineData(1L, "1 row")]
    [InlineData(84210L, "84,210 rows")]
    public void ThePhraseKeepsItsWords(long count, string expected) =>
        Assert.Equal(expected, Plural.Of(count, "row"));

    /// <summary>The given plural keeps its place in the phrase: <c>1,234,567 assemblies</c>.</summary>
    [Fact]
    public void ThePhraseKeepsTheGivenPlural() =>
        Assert.Equal("1,234,567 assemblies", Plural.Of(1234567L, "assembly", "assemblies"));

    /// <summary>The number the phrase says is the number the owner writes, out to the end of the number, so the
    /// phrase can never drift from <see cref="Shares.CountFormat" />.</summary>
    [Theory]
    [InlineData(0L)]
    [InlineData(1L)]
    [InlineData(999L)]
    [InlineData(1000L)]
    [InlineData(84210L)]
    [InlineData(12345678L)]
    [InlineData(long.MaxValue)]
    public void ThePhraseStartsWithTheOwnersNumber(long count) =>
        Assert.StartsWith(count.ToString(Shares.CountFormat, CultureInfo.InvariantCulture), Plural.Of(count, "row"));

    // ---------------------------------------------------------------- the source

    /// <summary>The grouped-count literal no longer lives in the phrase's own home: <c>Health/Plural.cs</c> says
    /// <c>#,0</c> nowhere, so its number reads the owner's format instead of typing it.</summary>
    [Fact]
    public void ThePluralHomeDoesNotWriteTheGroupedCountLiteral()
    {
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Health", "Plural.cs"));

        Assert.DoesNotContain("#,0", source);
    }
}
