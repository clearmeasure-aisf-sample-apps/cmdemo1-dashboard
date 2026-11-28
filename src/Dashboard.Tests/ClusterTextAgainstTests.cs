using System.Globalization;

namespace Dashboard.Tests;

/// <summary>
/// The six "use against a whole" interpolations of <see cref="ClusterText"/> - <see cref="ClusterText.Of" />,
/// <see cref="ClusterText.CoresOf" />, the two arms of <see cref="ClusterText.CpuOf" /> and the two arms of
/// <see cref="ClusterText.MemoryOf" /> - now all build their phrase through the one private
/// <c>ClusterText.Against(used, whole)</c>, which keeps the word <c> of </c> in the one private const
/// <c>OfWord</c>. These tests pin that the six outputs are exactly the same strings the hand-typed
/// interpolations used to give, and that <see cref="ClusterText.Of" /> keeps the invariant culture
/// for the numbers it formats.
/// </summary>
public class ClusterTextAgainstTests
{
    private const double Mebibyte = 1024 * 1024;
    private const double Gibibyte = 1024 * Mebibyte;

    /// <summary>The integer <c>n of m</c>: <c>3 of 4</c>.</summary>
    [Fact]
    public void OfSaysThePartAndTheWholeWithTheWordBetweenThem() =>
        Assert.Equal("3 of 4", ClusterText.Of(3, 4));

    /// <summary>
    /// The two numbers of <see cref="ClusterText.Of" /> are formatted in the invariant culture even when the
    /// ambient culture is not - the <c> of </c> phrase is one string the whole dashboard shares.
    /// </summary>
    [Fact]
    public void OfKeepsTheInvariantCultureForItsNumbersUnderADifferentAmbientCulture()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal("3 of 4", ClusterText.Of(3, 4));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    /// <summary>A node's or the cluster's CPU in cores against what they offer: <c>0.81 of 3.86 cores</c>.</summary>
    [Fact]
    public void CoresOfSaysTheCoresAgainstTheCoresWithTheUnitAfterTheWhole() =>
        Assert.Equal("0.81 of 3.86 cores", ClusterText.CoresOf(810, 3860));

    /// <summary>
    /// The pod's CPU against its limit, when both are below one core: the two whole numbers of millicores and one
    /// unit after the whole - <c>14 of 500 m</c>.
    /// </summary>
    [Fact]
    public void CpuOfSaysBothMillicoresWithOneUnitWhenBothAreBelowOneCore() =>
        Assert.Equal("14 of 500 m", ClusterText.CpuOf(14, 500));

    /// <summary>
    /// The pod's CPU against its limit, when the usage is below one core and the limit is at least one: each side
    /// in its own unit - <c>38 m of 1 core</c>.
    /// </summary>
    [Fact]
    public void CpuOfSaysEachSideInItsOwnUnitWhenOnlyTheUsageIsBelowOneCore() =>
        Assert.Equal("38 m of 1 core", ClusterText.CpuOf(38, 1000));

    /// <summary>
    /// The pod's CPU against its limit, when both are at least one core: both sides in cores - <c>1.2 of 2 cores</c>.
    /// </summary>
    [Fact]
    public void CpuOfSaysBothCoresWhenBothAreAtLeastOneCore() =>
        Assert.Equal("1.2 of 2 cores", ClusterText.CpuOf(1200, 2000));

    /// <summary>
    /// The pod's memory against a limit or a capacity, when both sides are said in the same unit: the number of the
    /// used side, the word, then the whole with its unit - <c>258 of 512 MiB</c>.
    /// </summary>
    [Fact]
    public void MemoryOfSaysTheUsedNumberAndTheWholeWithTheUnitWhenBothSidesAreInOneUnit() =>
        Assert.Equal("258 of 512 MiB", ClusterText.MemoryOf(258 * Mebibyte, 512 * Mebibyte));

    /// <summary>
    /// The pod's memory against a limit or a capacity, when the two sides are said in different units: each side in
    /// its own unit - <c>258 MiB of 2 GiB</c>.
    /// </summary>
    [Fact]
    public void MemoryOfSaysEachSideInItsOwnUnitWhenTheTwoSidesAreInDifferentUnits() =>
        Assert.Equal("258 MiB of 2 GiB", ClusterText.MemoryOf(258 * Mebibyte, 2 * Gibibyte));
}
