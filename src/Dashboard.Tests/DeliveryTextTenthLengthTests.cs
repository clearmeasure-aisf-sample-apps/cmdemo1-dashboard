namespace Dashboard.Tests;

/// <summary>
/// The one-decimal lengths of <see cref="DeliveryText" /> said through <see cref="DeliveryText.LeadTime" /> and
/// <see cref="DeliveryText.Failover" />: the hours and days of a lead time, and the standby seconds of the failover
/// sentence. Every value goes through the one private home <c>Tenth(amount, unit)</c>, so the number is in the
/// invariant culture, the space is the separator, and the unit word is the shared word from <see cref="TimeText" />.
/// </summary>
public class DeliveryTextTenthLengthTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Hours and days through the public <see cref="DeliveryText.LeadTime" />: a tenth is kept when the number has
    /// one, the unit boundary rolls at two days, and the rounding happens after the branch is taken.
    /// </summary>
    [Theory]
    [InlineData(1.05, "1.1 h")]
    [InlineData(47.95, "48 h")]
    [InlineData(48.04, "2 d")]
    [InlineData(71.9, "3 d")]
    public void LeadTimeSaysHoursAndDaysToTheTenth(double hours, string expected) =>
        Assert.Equal(expected, DeliveryText.LeadTime(hours));

    /// <summary>
    /// The invariant culture under a comma-decimal reader: <c>5.2 h</c>, not <c>5,2 h</c> - the tenth is said with a
    /// point no matter whose culture the thread is holding.
    /// </summary>
    [Fact]
    public void LeadTimeKeepsTheInvariantPointForAFinnishReader() =>
        Assert.Equal("5.2 h", CultureScope.Says("fi-FI", () => DeliveryText.LeadTime(5.2)));

    /// <summary>
    /// The failover sentence's standby seconds through its public entry point: a whole value keeps no decimal, a
    /// value with a tenth keeps it, and the unit word is the shared <see cref="TimeText.SecondsUnit" />.
    /// </summary>
    [Theory]
    [InlineData(4, "the standby answered after 4 s")]
    [InlineData(4.2, "the standby answered after 4.2 s")]
    public void FailoverSaysTheStandbySecondsToTheTenth(double seconds, string expected) =>
        Assert.Equal(expected, DeliveryText.Failover(new FailoverTest(null, null, seconds), Now));
}
