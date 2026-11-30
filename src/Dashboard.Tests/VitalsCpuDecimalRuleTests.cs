namespace Dashboard.Tests;

/// <summary>
/// <see cref="VitalsText.Cpu" /> keeps one decimal only below ten, and only when the tenth survives rounding to one
/// digit: a whole number stays whole. Pinned here through the public sayer are both clauses of that rule and the
/// boundaries on either side of them, in the invariant culture.
/// </summary>
public class VitalsCpuDecimalRuleTests
{
    /// <summary>
    /// Below ten a surviving tenth is said (<c>3.2</c>, <c>9.94</c>); a tenth that rounds away is not
    /// (<c>3.04</c>, <c>9.96</c>, <c>0</c>); from ten on the percent is whole (<c>10</c>, <c>12.6</c>).
    /// </summary>
    [Theory]
    [InlineData(3.2, "3.2 %")]
    [InlineData(3.04, "3 %")]
    [InlineData(9.94, "9.9 %")]
    [InlineData(9.96, "10 %")]
    [InlineData(10, "10 %")]
    [InlineData(12.6, "13 %")]
    [InlineData(0, "0 %")]
    public void TheCpuTileKeepsATenthOnlyBelowTenAndOnlyWhenItSurvivesRounding(double percent, string words) =>
        Assert.Equal(words, VitalsText.Cpu(percent));
}
