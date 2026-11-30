namespace Dashboard.Tests;

/// <summary>
/// <see cref="Shares.TenthFormat" /> is the one owner of the one-decimal number format, "at most one decimal, none
/// for a whole number" (<c>95.8</c>, <c>100</c>, not <c>100.0</c>). Pinned here are the two readers that used to
/// type the format themselves - <see cref="TimeText.Tenth" /> and <see cref="BuildText.Number" /> - and the words
/// they say in the invariant culture.
/// </summary>
public class TenthFormatOwnershipTests
{
    /// <summary>The one-decimal format has one owner: neither reader retypes "0.#" or keeps its own literal.</summary>
    [Theory]
    [InlineData("Health/TimeText.cs")]
    [InlineData("Health/BuildText.cs")]
    public void TheReadersNoLongerRetypeTheFormat(string file)
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(file));

        Assert.Contains("Shares.TenthFormat", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"0.#\"", source, StringComparison.Ordinal);
    }

    /// <summary>A length at a tenth says its decimal; a whole number says it without the decimal.</summary>
    [Theory]
    [InlineData(5.2, "5.2 h")]
    [InlineData(2d, "2 h")]
    [InlineData(1.5, "1.5 h")]
    [InlineData(0.74, "0.7 h")]
    public void TimeTextSaysTheTenthOfALength(double amount, string words) =>
        Assert.Equal(words, TimeText.Tenth(amount, TimeText.HoursUnit));

    /// <summary>A number says at most one decimal, none for a whole number, in the invariant culture.</summary>
    [Theory]
    [InlineData(80d, "80")]
    [InlineData(81.24, "81.2")]
    [InlineData(-2.24, "-2.2")]
    public void BuildTextNumberKeepsTheOneDecimalWord(double number, string words) =>
        Assert.Equal(words, BuildText.Number(number));

    /// <summary>A percent says the one-decimal number, then the space and the sign.</summary>
    [Theory]
    [InlineData(81.2, "81.2 %")]
    [InlineData(80d, "80 %")]
    public void BuildTextPercentKeepsTheOneDecimalWord(double percent, string words) =>
        Assert.Equal(words, BuildText.Percent(percent));
}
