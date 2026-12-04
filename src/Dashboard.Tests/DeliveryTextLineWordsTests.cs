using System.Globalization;

namespace Dashboard.Tests;

/// <summary>
/// The exact words of the Delivery card's behind, frequency and failover lines, pinned byte for byte so the named
/// words <see cref="DeliveryText" /> builds them from - and the <see cref="CardParts.PartSeparator" /> the frequency
/// line reads - keep saying what the card said before they were named.
/// </summary>
public class DeliveryTextLineWordsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    /// <summary>Versions only, days only, both, and level with the first environment.</summary>
    [Theory]
    [InlineData(2, null, "2 versions behind tdd")]
    [InlineData(1, null, "1 version behind tdd")]
    [InlineData(null, 3d, "3 days behind tdd")]
    [InlineData(null, 1d, "1 day behind tdd")]
    [InlineData(2, 3d, "2 versions, 3 days behind tdd")]
    [InlineData(0, 3d, "same as tdd")]
    [InlineData(null, 0.2d, "same as tdd")]
    public void TheBehindLineSaysItsExactWords(int? versions, double? days, string expected)
    {
        Assert.Equal(expected, DeliveryText.Behind(new BehindFirst(versions, days), "uat", "tdd"));
    }

    /// <summary>The first environment itself and a file that does not say have no behind line.</summary>
    [Fact]
    public void TheBehindLineIsNullWhenThereIsNothingToSay()
    {
        Assert.Null(DeliveryText.Behind(new BehindFirst(2, 3), "tdd", "tdd"));
        Assert.Null(DeliveryText.Behind(null, "uat", "tdd"));
        Assert.Null(DeliveryText.Behind(new BehindFirst(2, 3), "uat", null));
        Assert.Null(DeliveryText.Behind(new BehindFirst(null, null), "uat", "tdd"));
    }

    /// <summary>
    /// The failed count unsaid, a zero count, none failed and some failed - the counts written digit by digit with
    /// no group separator, whatever the current culture.
    /// </summary>
    [Theory]
    [InlineData(4, null, "4 deployments")]
    [InlineData(0, 0, "0 deployments")]
    [InlineData(1, 0, "1 deployment, none failed")]
    [InlineData(4, 0, "4 deployments, none failed")]
    [InlineData(4, 1, "4 deployments, 1 failed")]
    [InlineData(12345, 1234, "12345 deployments, 1234 failed")]
    public void TheFrequencyLineSaysItsExactWords(int count, int? failed, string expected)
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        try
        {
            Assert.Equal(expected, DeliveryText.Frequency(Entry(count, failed)));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    /// <summary>A file that does not count the deployments has no frequency line.</summary>
    [Fact]
    public void TheFrequencyLineIsNullWithoutACount()
    {
        Assert.Null(DeliveryText.Frequency(Entry(null, 1)));
    }

    /// <summary>With and without the environment and age parts, with and without the seconds.</summary>
    [Theory]
    [InlineData("uat", 17d, 44d, "uat, 17 h ago: the standby answered after 44 s")]
    [InlineData("uat", null, 44.5d, "uat: the standby answered after 44.5 s")]
    [InlineData(null, null, 44d, "the standby answered after 44 s")]
    [InlineData("uat", 17d, null, "uat, 17 h ago")]
    [InlineData(null, null, null, "")]
    public void TheFailoverLineSaysItsExactWords(string? environment, double? hoursAgo, double? seconds, string expected)
    {
        var test = new FailoverTest(environment, hoursAgo is { } h ? Now.AddHours(-h) : null, seconds);

        Assert.Equal(expected, DeliveryText.Failover(test, Now));
    }

    private static DeliveryEntry Entry(int? deployments, int? failed) =>
        new("ui", null, null, null, null, null, null, null, null, deployments, failed, null);
}
