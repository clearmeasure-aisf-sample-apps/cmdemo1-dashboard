namespace Dashboard.Tests;

/// <summary>
/// <see cref="Shares.TenthFormat" /> is the one home of the "at most one decimal, none for a whole number" format
/// (<c>0.#</c>): the tenth percent (<see cref="Shares.TenthPercent" />), a length said to its tenth
/// (<see cref="TimeText.Tenth" />) and the build's percent and number (<see cref="BuildText.Percent" />,
/// <see cref="BuildText.Number" />) all cut by it, so none of them types the format string by hand again.
/// </summary>
public class TenthFormatOwnershipTests
{
    /// <summary>Each reader holds the one format, and none spells <c>"0.#"</c> by hand anymore.</summary>
    [Theory]
    [InlineData("Health/TimeText.cs")]
    [InlineData("Health/BuildText.cs")]
    public void TheHoldersDoNotRetypeTheFormat(string file)
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(file));

        Assert.Contains("Shares.TenthFormat", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"0.#\"", source, StringComparison.Ordinal);
    }

    /// <summary>A length said to its tenth keeps at most one decimal and drops the one that has nothing to say.</summary>
    [Theory]
    [InlineData(5.2, TimeText.HoursUnit, "5.2 h")]
    [InlineData(2d, TimeText.HoursUnit, "2 h")]
    [InlineData(1.5, TimeText.SecondsUnit, "1.5 s")]
    public void ALengthSaysItsTenth(double amount, string unit, string words) =>
        Assert.Equal(words, TimeText.Tenth(amount, unit));

    /// <summary>A build number keeps at most one decimal and drops the one that has nothing to say.</summary>
    [Theory]
    [InlineData(80d, "80")]
    [InlineData(81.24, "81.2")]
    [InlineData(0d, "0")]
    [InlineData(1.24, "1.2")]
    public void ABuildNumberSaysItsTenth(double number, string words) =>
        Assert.Equal(words, BuildText.Number(number));

    /// <summary>A build percent is the number with the one percent sign.</summary>
    [Theory]
    [InlineData(81.2, "81.2 %")]
    [InlineData(80d, "80 %")]
    public void ABuildPercentSaysItsTenth(double percent, string words) =>
        Assert.Equal(words, BuildText.Percent(percent));
}
