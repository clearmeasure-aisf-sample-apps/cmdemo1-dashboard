namespace Dashboard.Tests;

/// <summary>
/// The exact words of the Delivery card's behind, frequency and failover lines, pinned so that naming the words as
/// consts in <see cref="DeliveryText" /> keeps every line byte-for-byte the same.
/// </summary>
public class DeliveryTextLineWordsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    /// <summary>Versions only, days only, both, and the level answer.</summary>
    [Theory]
    [InlineData(2, null, "2 versions behind tdd")]
    [InlineData(1, null, "1 version behind tdd")]
    [InlineData(null, 3d, "3 days behind tdd")]
    [InlineData(null, 1d, "1 day behind tdd")]
    [InlineData(2, 3d, "2 versions, 3 days behind tdd")]
    [InlineData(0, 3d, "same as tdd")]
    [InlineData(null, 0.2d, "same as tdd")]
    public void BehindSaysItsWords(int? versions, double? days, string expected) =>
        Assert.Equal(expected, DeliveryText.Behind(new BehindFirst(versions, days), "uat", "tdd"));

    /// <summary>
    /// Null failed, a zero count, none failed and a failed count; four-digit counts are said ungrouped and invariant,
    /// as <see cref="Plural.Of(int, string, string?)" /> and the failed arm's invariant interpolation say them today.
    /// </summary>
    [Theory]
    [InlineData(4, null, "4 deployments")]
    [InlineData(0, 0, "0 deployments")]
    [InlineData(1, 0, "1 deployment, none failed")]
    [InlineData(4, 0, "4 deployments, none failed")]
    [InlineData(4, 1, "4 deployments, 1 failed")]
    [InlineData(5000, 1234, "5000 deployments, 1234 failed")]
    public void FrequencySaysItsWords(int count, int? failed, string expected) =>
        Assert.Equal(expected, DeliveryText.Frequency(Entry(count, failed)));

    /// <summary>With and without the environment and age parts, with and without the seconds.</summary>
    [Theory]
    [InlineData("uat", 17d, 44d, "uat, 17 h ago: the standby answered after 44 s")]
    [InlineData("uat", 17d, 4.5d, "uat, 17 h ago: the standby answered after 4.5 s")]
    [InlineData("uat", 17d, null, "uat, 17 h ago")]
    [InlineData(null, null, 44d, "the standby answered after 44 s")]
    [InlineData(null, null, null, "")]
    public void FailoverSaysItsWords(string? environment, double? hoursAgo, double? seconds, string expected) =>
        Assert.Equal(expected, DeliveryText.Failover(new FailoverTest(environment, hoursAgo is { } h ? Now.AddHours(-h) : null, seconds), Now));

    private static DeliveryEntry Entry(int count, int? failed) =>
        new("ui", null, null, null, null, null, null, null, null, count, failed, null);
}
