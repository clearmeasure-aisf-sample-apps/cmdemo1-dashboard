using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// Pins that <see cref="HealthDetailText.Duration" /> says its digits only through <see cref="TimeText" />'s
/// <c>Tenth</c> - the milliseconds arm is <c>Tenth</c> of the milliseconds with <c>ms</c>, and the seconds arm is
/// <c>Tenth</c> of the milliseconds over a thousand with <see cref="TimeText.SecondsUnit" />. The same pins hold
/// under a culture that writes the decimal comma (de-DE), set and restored the way
/// <see cref="HealthDetailTextCultureTests" /> does it.
/// </summary>
public class HealthDetailTextTenthTests
{
    /// <summary>The internal <see cref="TimeText" /> <c>Tenth</c> method, reached by reflection under its own name.</summary>
    private static readonly MethodInfo TenthMethod =
        typeof(TimeText).GetMethod("Tenth", BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly)!;

    /// <summary>Call the internal <c>Tenth</c> with one amount and one unit word, the way the page would.</summary>
    private static string Tenth(double amount, string unit) => (string)TenthMethod.Invoke(null, [amount, unit])!;

    /// <summary>
    /// The milliseconds arm of <see cref="HealthDetailText.Duration" /> is <see cref="TimeText" />'s <c>Tenth</c> of
    /// the milliseconds with the word <c>ms</c>: a duration under a second says its milliseconds to the tenth, and
    /// that is exactly <c>Tenth</c> of the milliseconds with the milliseconds word.
    /// </summary>
    [Theory]
    [InlineData(0.05)]
    [InlineData(0.06)]
    [InlineData(1)]
    [InlineData(42.14)]
    [InlineData(42.15)]
    [InlineData(999.94)]
    [InlineData(999.96)]
    public void TheMillisecondsArmIsTheTenthOfTheMilliseconds(double milliseconds) =>
        Assert.Equal(Tenth(milliseconds, "ms"), HealthDetailText.Duration(milliseconds));

    /// <summary>
    /// The seconds arm of <see cref="HealthDetailText.Duration" /> is <see cref="TimeText" />'s <c>Tenth</c> of the
    /// milliseconds over the milliseconds a second holds: a duration of a second or more says its seconds to the
    /// tenth, and that is exactly <c>Tenth</c> of the divided milliseconds with the seconds word.
    /// </summary>
    [Theory]
    [InlineData(1000)]
    [InlineData(1049)]
    [InlineData(1050)]
    [InlineData(12345)]
    [InlineData(60000)]
    public void TheSecondsArmIsTheTenthOfTheSeconds(double milliseconds) =>
        Assert.Equal(Tenth(milliseconds / 1000, TimeText.SecondsUnit), HealthDetailText.Duration(milliseconds));

    /// <summary>
    /// The same pins hold under a culture that writes the decimal comma (de-DE): the milliseconds arm and the
    /// seconds arm of <see cref="HealthDetailText.Duration" /> still equal <see cref="TimeText" />'s <c>Tenth</c> -
    /// the number is written in the invariant culture no matter whose culture the thread holds.
    /// </summary>
    [Theory]
    [InlineData(0.05)]
    [InlineData(42.14)]
    [InlineData(999.94)]
    [InlineData(1000)]
    [InlineData(1050)]
    [InlineData(12345)]
    public void TheArmsAreTheTenthUnderACultureThatWritesTheDecimalComma(double milliseconds)
    {
        var expected = milliseconds < 1000
            ? Tenth(milliseconds, "ms")
            : Tenth(milliseconds / 1000, TimeText.SecondsUnit);

        var said = CultureScope.Says("de-DE", () => HealthDetailText.Duration(milliseconds));

        Assert.Equal(expected, said);
    }
}
