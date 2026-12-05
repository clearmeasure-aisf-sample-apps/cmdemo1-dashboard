using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="TimeText" />'s <c>Rounded</c>: the one home of a length rounded to whole units - the number in the
/// invariant culture, a space, then the shared unit word from <see cref="TimeText" />. The third sibling of
/// <see cref="TimeText" />'s <c>Whole</c> (truncated) and <c>Tenth</c> (one decimal), for the minutes arm of
/// <see cref="DeliveryText.LeadTime" />. <c>Rounded</c> is internal to a public class and the app declares no
/// <c>InternalsVisibleTo</c>, so the member is reached by reflection the way <see cref="TimeTextTenthTests" />
/// pins <c>Tenth</c> - and the minutes arm of <see cref="DeliveryText.LeadTime" /> is checked against it through
/// the public door.
/// </summary>
public class TimeTextRoundedTests
{
    /// <summary>The internal <see cref="TimeText" /> <c>Rounded</c> method, reached by reflection under its own name.</summary>
    private static readonly MethodInfo RoundedMethod =
        typeof(TimeText).GetMethod("Rounded", BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly)!;

    /// <summary>Call the internal <c>Rounded</c> with one amount and one unit word, the way the page would.</summary>
    private static string Rounded(double amount, string unit) => (string)RoundedMethod.Invoke(null, [amount, unit])!;

    /// <summary>
    /// <c>Rounded</c> is an internal static on <see cref="TimeText" /> - not a public door, which is why the class's
    /// surface stays the five ways of saying a moment and nothing else - and it takes the amount and the unit word.
    /// </summary>
    [Fact]
    public void RoundedIsInternalAndStaticOnTimeText()
    {
        Assert.NotNull(RoundedMethod);
        Assert.True(RoundedMethod.IsAssembly, "Rounded is internal: the one home the page and this test name it.");
        Assert.True(RoundedMethod.IsStatic, "Rounded is static: a pure wording rule, no state.");
        Assert.Equal(typeof(string), RoundedMethod.ReturnType);
        var parameters = RoundedMethod.GetParameters();

        Assert.Equal(2, parameters.Length);
        Assert.Equal(typeof(double), parameters[0].ParameterType);
        Assert.Equal(typeof(string), parameters[1].ParameterType);

        // A public door of that name is not there: the surface of TimeText keeps to its five ways.
        Assert.Null(typeof(TimeText).GetMethod("Rounded", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly));
    }

    /// <summary>
    /// A length is rounded to its even whole, and a whole is written without a decimal, in the invariant culture with
    /// the shared unit word from <see cref="TimeText" />: <c>40 min</c>, <c>60 min</c> for 59.994, and a half goes to
    /// the even whole beside it - <c>2 min</c> for 2.5, not <c>3</c>.
    /// </summary>
    [Theory]
    [InlineData(40, TimeText.MinutesUnit, "40 min")]
    [InlineData(59.994, TimeText.MinutesUnit, "60 min")]
    [InlineData(2.5, TimeText.MinutesUnit, "2 min")]
    [InlineData(0.9999, TimeText.MinutesUnit, "1 min")]
    public void TheLengthIsRoundedToTheEvenWholeWithTheSharedUnitWord(double amount, string unit, string expected) =>
        Assert.Equal(expected, Rounded(amount, unit));

    /// <summary>
    /// The odd inputs the minutes arm of <see cref="DeliveryText.LeadTime" /> keeps: negative hours keep their mark
    /// and round to even (<c>-150 min</c> for -2.5), a tiny negative rounds to <c>-0 min</c>, and
    /// <see cref="double.Epsilon" /> is <c>0 min</c>. Not a cast through an <c>int</c> - that would turn
    /// <c>-0</c> into <c>0</c> - but <see cref="Math.Round(double)" /> of the minutes, to the even whole.
    /// </summary>
    [Theory]
    [InlineData(-2.5, "-150 min")]
    [InlineData(-0.0000000000000001, "-0 min")]
    [InlineData(double.Epsilon, "0 min")]
    public void RoundedKeepsTheMarkOfANegativeAndRoundsATinyNegativeToNegativeZero(double hours, string expected) =>
        Assert.Equal(expected, Rounded(hours * 60, TimeText.MinutesUnit));

    /// <summary>
    /// The minutes arm of <see cref="DeliveryText.LeadTime" /> is <see cref="TimeText" />'s <c>Rounded</c> of the
    /// hours over the minutes an hour holds: a lead under one hour says minutes, and that is exactly <c>Rounded</c>
    /// of the times-sixty with the minutes word.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(double.Epsilon)]
    [InlineData(0.004)]
    [InlineData(0.5)]
    [InlineData(0.9999)]
    [InlineData(-2.5)]
    public void TheLeadTimeMinutesArmIsTheRoundedOfTheMinutes(double hours) =>
        Assert.Equal(Rounded(hours * 60, TimeText.MinutesUnit), DeliveryText.LeadTime(hours));
}
