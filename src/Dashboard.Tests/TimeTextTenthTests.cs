using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="TimeText" />'s <c>Tenth</c>: the one home of a length said to its tenth - the number in the invariant
/// culture, a space, then the shared unit word from <see cref="TimeText" />. The one-decimal counterpart of
/// <see cref="TimeText" />'s <c>Whole</c>. <c>Tenth</c> is internal to a public class and the app declares no
/// <c>InternalsVisibleTo</c>, so the member is reached by reflection the way <see cref="FreezeTextCoveredTests" />
/// pins <c>FreezeText.Covered</c> - and the hours and days arms of <see cref="DeliveryText.LeadTime" /> are checked
/// against it through the public door.
/// </summary>
public class TimeTextTenthTests
{
    /// <summary>The internal <see cref="TimeText" /> <c>Tenth</c> method, reached by reflection under its own name.</summary>
    private static readonly MethodInfo TenthMethod =
        typeof(TimeText).GetMethod("Tenth", BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly)!;

    /// <summary>Call the internal <c>Tenth</c> with one amount and one unit word, the way the page would.</summary>
    private static string Tenth(double amount, string unit) => (string)TenthMethod.Invoke(null, [amount, unit])!;

    /// <summary>
    /// <c>Tenth</c> is an internal static on <see cref="TimeText" /> - not a public door, which is why the class's
    /// surface stays the five ways of saying a moment and nothing else - and it takes the amount and the unit word.
    /// </summary>
    [Fact]
    public void TenthIsInternalAndStaticOnTimeText()
    {
        Assert.NotNull(TenthMethod);
        Assert.True(TenthMethod.IsAssembly, "Tenth is internal: the one home the page and this test name it.");
        Assert.True(TenthMethod.IsStatic, "Tenth is static: a pure wording rule, no state.");
        Assert.Equal(typeof(string), TenthMethod.ReturnType);
        var parameters = TenthMethod.GetParameters();

        Assert.Equal(2, parameters.Length);
        Assert.Equal(typeof(double), parameters[0].ParameterType);
        Assert.Equal(typeof(string), parameters[1].ParameterType);

        // A public door of that name is not there: the surface of TimeText keeps to its five ways.
        Assert.Null(typeof(TimeText).GetMethod("Tenth", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly));
    }

    /// <summary>
    /// A tenth is kept when the number has one and dropped when it is whole, in the invariant culture with the shared
    /// unit word from <see cref="TimeText" />.
    /// </summary>
    [Theory]
    [InlineData(5.2, TimeText.HoursUnit, "5.2 h")]
    [InlineData(2.0, TimeText.HoursUnit, "2 h")]
    [InlineData(3.46, TimeText.DaysUnit, "3.5 d")]
    [InlineData(1.5, TimeText.SecondsUnit, "1.5 s")]
    public void TheLengthIsSaidToItsTenthWithTheSharedUnitWord(double amount, string unit, string expected) =>
        Assert.Equal(expected, Tenth(amount, unit));

    /// <summary>
    /// A comma-decimal reader still reads the tenth with a point: <c>5.2 h</c>, not <c>5,2 h</c> - the number is
    /// written in the invariant culture no matter whose culture the thread holds, the same way the lead time and the
    /// failover seconds keep their point for a Finnish reader.
    /// </summary>
    [Theory]
    [InlineData(5.2, TimeText.HoursUnit, "5.2 h")]
    [InlineData(2.0, TimeText.HoursUnit, "2 h")]
    [InlineData(3.46, TimeText.DaysUnit, "3.5 d")]
    [InlineData(1.5, TimeText.SecondsUnit, "1.5 s")]
    public void TheTenthKeepsTheInvariantPointForAFinnishReader(double amount, string unit, string expected) =>
        Assert.Equal(expected, CultureScope.Says("fi-FI", () => Tenth(amount, unit)));

    /// <summary>
    /// The hours arm of <see cref="DeliveryText.LeadTime" /> is <see cref="TimeText" />'s <c>Tenth</c> of the hours:
    /// a lead under one hour says minutes, but a lead under two days says its hours to the tenth, and that is exactly
    /// <c>Tenth</c> of the hours with the hours word.
    /// </summary>
    [Theory]
    [InlineData(5.2)]
    [InlineData(2.0)]
    [InlineData(47.95)]
    public void TheLeadTimeHoursArmIsTheTenthOfTheHours(double hours) =>
        Assert.Equal(Tenth(hours, TimeText.HoursUnit), DeliveryText.LeadTime(hours));

    /// <summary>
    /// The days arm of <see cref="DeliveryText.LeadTime" /> is <see cref="TimeText" />'s <c>Tenth</c> of the hours
    /// over the hours a day holds: a lead of two days or more says its days to the tenth, and that is exactly
    /// <c>Tenth</c> of the divided hours with the days word.
    /// </summary>
    [Theory]
    [InlineData(84)]
    [InlineData(8760)]
    [InlineData(48)]
    public void TheLeadTimeDaysArmIsTheTenthOfTheDays(double hours) =>
        Assert.Equal(Tenth(hours / 24.0, TimeText.DaysUnit), DeliveryText.LeadTime(hours));
}
