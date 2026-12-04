using System.Globalization;

namespace Dashboard.Tests;

/// <summary>
/// The words of the Delivery card's behind, frequency and failover lines, pinned exactly: the lines read their words
/// from <see cref="DeliveryText" />'s private consts and their <c>", "</c> from <see cref="CardParts.PartSeparator" />,
/// and these pins keep every line byte-for-byte what the card said when the words were typed inline.
/// </summary>
public class DeliveryTextLineWordsTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);

    /// <summary>The behind line for versions only, days only, both, and level with the first environment.</summary>
    [Theory]
    [InlineData(2, null, "2 versions behind tdd")]
    [InlineData(1, null, "1 version behind tdd")]
    [InlineData(null, 3d, "3 days behind tdd")]
    [InlineData(null, 1d, "1 day behind tdd")]
    [InlineData(2, 3d, "2 versions, 3 days behind tdd")]
    [InlineData(0, 3d, "same as tdd")]
    [InlineData(null, 0.2d, "same as tdd")]
    public void TheBehindLineSaysItsWordsExactly(int? versions, double? days, string expected)
    {
        Assert.Equal(expected, DeliveryText.Behind(new BehindFirst(versions, days), "uat", "tdd"));
    }

    /// <summary>The frequency line for an uncounted failure, zero deployments, none failed and some failed.</summary>
    [Theory]
    [InlineData(4, null, "4 deployments")]
    [InlineData(1, null, "1 deployment")]
    [InlineData(0, 0, "0 deployments")]
    [InlineData(4, 0, "4 deployments, none failed")]
    [InlineData(4, 1, "4 deployments, 1 failed")]
    [InlineData(1234, 1200, "1234 deployments, 1200 failed")]
    public void TheFrequencyLineSaysItsWordsExactly(int count, int? failed, string expected)
    {
        Assert.Equal(expected, DeliveryText.Frequency(Entry(count, failed)));
    }

    /// <summary>
    /// The failed count is written in the invariant culture with no thousands separator, whatever the current culture
    /// groups its numbers with.
    /// </summary>
    [Fact]
    public void TheFrequencyLineWritesItsCountsWithoutGroupingInAnyCulture()
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            Assert.Equal("12345 deployments, 2345 failed", DeliveryText.Frequency(Entry(12345, 2345)));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    /// <summary>The failover line with and without its environment and age parts, with and without the seconds.</summary>
    [Theory]
    [InlineData("uat", 17d, 44d, "uat, 17 h ago: the standby answered after 44 s")]
    [InlineData("uat", 17d, 44.5d, "uat, 17 h ago: the standby answered after 44.5 s")]
    [InlineData("uat", 17d, null, "uat, 17 h ago")]
    [InlineData(null, null, 44d, "the standby answered after 44 s")]
    [InlineData(null, null, null, "")]
    public void TheFailoverLineSaysItsWordsExactly(string? environment, double? hoursAgo, double? seconds, string expected)
    {
        var test = new FailoverTest(environment, hoursAgo is { } h ? Now.AddHours(-h) : null, seconds);

        Assert.Equal(expected, DeliveryText.Failover(test, Now));
    }

    private static DeliveryEntry Entry(int count, int? failed) =>
        new("ui", null, null, null, null, null, null, null, null, count, failed, null);
}
