namespace Dashboard.Tests;

/// <summary>
/// The seconds arm of <see cref="HealthDetailText.Duration" /> reads the unit word from <see cref="TimeText.SecondsUnit" />
/// (not from a private copy in <see cref="HealthDetailText" />, which #2414 deleted): a duration from a second on is said
/// with the same unit word the rest of the dashboard uses, so <c>Duration(1500)</c> and the <c>Took</c> phrase of a
/// tooltip with <c>DurationMs = 2500</c> carry <see cref="TimeText.SecondsUnit" />, and a sub-second duration still carries
/// <see cref="MillisecondsUnit" /> without the seconds arm moving.
/// </summary>
public class HealthDetailTextSecondsUnitTests
{
    /// <summary>A duration of one and a half seconds is said with the unit <see cref="TimeText.SecondsUnit" /> reads from <see cref="TimeText" />.</summary>
    [Fact]
    public void DurationOfOneAndAHalfSecondIsSaidWithTheSecondsUnitFromTimeText() =>
        Assert.Equal($"1.5 {TimeText.SecondsUnit}", HealthDetailText.Duration(1500));

    /// <summary>The boundary: a thousandth millisecond is exactly one second, said with the same unit.</summary>
    [Fact]
    public void TheThousandthMillisecondIsOneSecondSaidWithTheSecondsUnitFromTimeText() =>
        Assert.Equal($"1 {TimeText.SecondsUnit}", HealthDetailText.Duration(1000));

    /// <summary>A tooltip of an entry that took two and a half seconds ends with the unit <see cref="TimeText.SecondsUnit" /> reads from <see cref="TimeText" />.</summary>
    [Fact]
    public void TheTooltipOfAnEntryThatTookTwoAndAHalfSecondEndsWithTheSecondsUnitFromTimeText()
    {
        var entry = new HealthCheckEntry("DataAccess", CheckState.Unhealthy, null, 2500);
        Assert.EndsWith($"Took 2.5 {TimeText.SecondsUnit}.", HealthDetailText.Title(entry), StringComparison.Ordinal);
    }

    /// <summary>A sub-second duration still ends with <see cref="MillisecondsUnit" />; only the seconds arm moved to <see cref="TimeText.SecondsUnit" />.</summary>
    [Fact]
    public void ASubSecondDurationStillEndsWithMilliseconds()
    {
        Assert.EndsWith(" ms", HealthDetailText.Duration(999), StringComparison.Ordinal);
        Assert.Equal("999 ms", HealthDetailText.Duration(999));
    }
}
