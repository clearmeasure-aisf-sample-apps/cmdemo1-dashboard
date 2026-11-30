using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The one owner of the thousands-grouped count format: <see cref="Shares.CountFormat" /> (<c>#,0</c>).
/// <see cref="BuildText" />'s and <see cref="DatabaseText" />'s private <c>CountFormat</c> each keep a name for it
/// but read the value from the owner, the way <c>VitalsText.WholeFormat</c> reads <see cref="Shares.WholeFormat" />.
/// The app declares <c>InternalsVisibleTo</c> for <c>Dashboard.Tests</c>, so the internal const is referenced
/// directly and the private consts are pinned by reflection; the rest is pinned through the public output of
/// <see cref="BuildText.Count" /> and <see cref="DatabaseText.Number" />.
/// </summary>
public class SharesCountFormatOwnerTests
{
    // ---------------------------------------------------------------- the owner's value

    /// <summary>The owner holds <c>#,0</c> as a compile-time const: thousands grouped, no decimal.</summary>
    [Fact]
    public void TheOwnerHoldsTheCountFormatConst()
    {
        var field = typeof(Shares).GetField("CountFormat", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, "Shares.CountFormat is a compile-time const.");
        Assert.Equal("#,0", field.GetValue(null));
    }

    // ---------------------------------------------------------------- the readers

    /// <summary><see cref="BuildText" />'s private <c>CountFormat</c> is a const alias of the owner's value.</summary>
    [Fact]
    public void BuildTextCountFormatReadsTheOwner()
    {
        var field = typeof(BuildText).GetField("CountFormat", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, "BuildText.CountFormat is a compile-time const.");
        Assert.Equal(Shares.CountFormat, field.GetValue(null));
    }

    /// <summary><see cref="DatabaseText" />'s private <c>CountFormat</c> is a const alias of the owner's value.</summary>
    [Fact]
    public void DatabaseTextCountFormatReadsTheOwner()
    {
        var field = typeof(DatabaseText).GetField("CountFormat", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, "DatabaseText.CountFormat is a compile-time const.");
        Assert.Equal(Shares.CountFormat, field.GetValue(null));
    }

    // ---------------------------------------------------------------- the public output

    /// <summary>A build count and a table's row count say the same number the same way.</summary>
    [Theory]
    [InlineData(0L)]
    [InlineData(999L)]
    [InlineData(1000L)]
    [InlineData(84210L)]
    [InlineData(-1234L)]
    [InlineData(long.MaxValue)]
    public void BuildCountAndDatabaseNumberAgree(long number) =>
        Assert.Equal(BuildText.Count(number), DatabaseText.Number(number));

    /// <summary>The readers keep their words: <c>84,210</c>, <c>1,234</c>, and the not-said mark for no count.</summary>
    [Fact]
    public void TheReadersKeepTheirWords()
    {
        Assert.Equal("84,210", BuildText.Count(84210));
        Assert.Equal("1,234", DatabaseText.Number(1234));
        Assert.Equal(DatabaseText.NotSaid, DatabaseText.Number(null));
        Assert.Equal("9,223,372,036,854,775,807", BuildText.Count(long.MaxValue));
        Assert.Equal("-1,234", DatabaseText.Number(-1234));
    }
}
