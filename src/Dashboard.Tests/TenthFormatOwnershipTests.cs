namespace Dashboard.Tests;

/// <summary>
/// <see cref="Shares.TenthFormat" /> is the one owner of the one-decimal number format <c>"0.#"</c>: at most one
/// decimal, none for a whole number. <see cref="Health.TimeText.Tenth" /> and <see cref="Health.BuildText.Number" />
/// (through it, <see cref="Health.BuildText.Percent" />) read it through local aliases, so a length said to its
/// tenth and a number said to one decimal can never drift apart. Pinned here are the aliases, the absence of the
/// re-typed literal, and the behaviour of the two readers in the invariant culture.
/// </summary>
public class TenthFormatOwnershipTests
{
    /// <summary>Each holdout now reads the format through <c>Shares.TenthFormat</c> and no longer spells the literal.</summary>
    [Theory]
    [InlineData("Health/TimeText.cs")]
    [InlineData("Health/BuildText.cs")]
    public void TheHoldoutsReadTheFormatThroughShares(string file)
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(file));

        Assert.Contains("Shares.TenthFormat", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"0.#\"", source, StringComparison.Ordinal);
    }

    /// <summary><see cref="Health.TimeText.Tenth" /> says the tenth in the invariant culture: <c>5.2 h</c>, <c>2 h</c>.</summary>
    [Theory]
    [InlineData(5.2, "5.2 h")]
    [InlineData(2d, "2 h")]
    [InlineData(1.5, "1.5 s")]
    [InlineData(3.5, "3.5 d")]
    public void TimeTextTenthSaysTheTenthInInvariantCulture(double amount, string words) =>
        Assert.Equal(words, TimeText.Tenth(amount, amount switch
        {
            5.2 or 2d => TimeText.HoursUnit,
            1.5 => TimeText.SecondsUnit,
            _ => TimeText.DaysUnit,
        }));

    /// <summary><see cref="Health.BuildText.Number" /> says at most one decimal, none for a whole number.</summary>
    [Theory]
    [InlineData(80d, "80")]
    [InlineData(81.24, "81.2")]
    [InlineData(0d, "0")]
    [InlineData(4.24, "4.2")]
    public void BuildTextNumberSaysAtMostOneDecimal(double number, string words) =>
        Assert.Equal(words, BuildText.Number(number));

    /// <summary><see cref="Health.BuildText.Percent" /> appends the <see cref="Shares.PercentSign" /> to the number.</summary>
    [Theory]
    [InlineData(81.2, "81.2 %")]
    [InlineData(80d, "80 %")]
    [InlineData(0d, "0 %")]
    public void BuildTextPercentSaysTheNumberWithTheSign(double percent, string words) =>
        Assert.Equal(words, BuildText.Percent(percent));

    /// <summary>A comma-decimal viewer still reads the tenth with a point, in both readers.</summary>
    [Theory]
    [InlineData(5.2, "5.2 h")]
    [InlineData(2d, "2 h")]
    public void AGermanViewerReadsTheTenthWithAPoint(double amount, string words) =>
        ViewerCulture.German(() =>
        {
            Assert.Equal(words, TimeText.Tenth(amount, TimeText.HoursUnit));
            Assert.Equal(words[..^2], BuildText.Number(amount));
        });

    /// <summary><see cref="Shares.TenthFormat" /> is the value every reader writes, and it is <c>0.#</c>.</summary>
    [Fact]
    public void TheFormatIsOneDecimalAndWholeNumbersDropTheDot()
    {
        Assert.Equal("0.#", Shares.TenthFormat);
        Assert.Equal("100", (100d).ToString(Shares.TenthFormat, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal("95.8", (95.8d).ToString(Shares.TenthFormat, System.Globalization.CultureInfo.InvariantCulture));
    }
}
