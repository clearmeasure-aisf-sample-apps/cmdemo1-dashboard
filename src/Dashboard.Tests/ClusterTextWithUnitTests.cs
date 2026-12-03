using System.Text.RegularExpressions;

namespace Dashboard.Tests;

/// <summary>
/// The seven number-and-unit joins of <see cref="ClusterText"/> - in <see cref="ClusterText.CoresOf" />,
/// <see cref="ClusterText.Cpu" />, <see cref="ClusterText.CpuOf" />, <see cref="ClusterText.NodeCpu" />,
/// <see cref="ClusterText.Memory" /> and <see cref="ClusterText.MemoryOf" /> - now all go through the one private
/// <c>ClusterText.WithUnit(number, unit)</c>, which keeps the space in the one private const <c>UnitSeparator</c>.
/// These tests pin that every output is exactly the string the hand-typed interpolations used to give.
/// </summary>
public partial class ClusterTextWithUnitTests
{
    [GeneratedRegex("^[0-9.]+ (of [0-9.]+ )?(m|core|cores|MiB|GiB)$|^[0-9.]+ (m|MiB) of [0-9.]+ (core|GiB)$")]
    private static partial Regex NumberAndUnit();

    private const double Mebibyte = 1024 * 1024;
    private const double Gibibyte = 1024 * Mebibyte;

    /// <summary>A node's CPU without anything it offers: the used cores alone, with the plural unit.</summary>
    private static string NodeCpuWithoutAllocatable() =>
        ClusterText.NodeCpu(new ResourceUse(810, null, null)) ?? throw new InvalidOperationException("NodeCpu gave null");

    public static TheoryData<string, string> Outputs() => new()
    {
        { "14 m", ClusterText.Cpu(14) },
        { "1 core", ClusterText.Cpu(1000) },
        { "1.25 cores", ClusterText.Cpu(1250) },
        { "14 of 500 m", ClusterText.CpuOf(14, 500) },
        { "38 m of 1 core", ClusterText.CpuOf(38, 1000) },
        { "0.81 of 3.86 cores", ClusterText.CoresOf(810, 3860) },
        { "2 MiB", ClusterText.Memory(2 * Mebibyte) },
        { "258 of 512 MiB", ClusterText.MemoryOf(258 * Mebibyte, 512 * Mebibyte) },
        { "258 MiB of 2 GiB", ClusterText.MemoryOf(258 * Mebibyte, 2 * Gibibyte) },
        { "0.81 cores", NodeCpuWithoutAllocatable() }
    };

    [Fact]
    public void CpuBelowOneCoreSaysMillicores() => Assert.Equal("14 m", ClusterText.Cpu(14));

    [Fact]
    public void CpuOfExactlyOneCoreSaysTheSingularUnit() => Assert.Equal("1 core", ClusterText.Cpu(1000));

    [Fact]
    public void CpuAboveOneCoreSaysCores() => Assert.Equal("1.25 cores", ClusterText.Cpu(1250));

    [Fact]
    public void CpuOfTwoMillicoreAmountsSaysTheUnitOnceAtTheEnd() =>
        Assert.Equal("14 of 500 m", ClusterText.CpuOf(14, 500));

    [Fact]
    public void CpuOfMixedUnitsSaysEachNumberWithItsUnit() =>
        Assert.Equal("38 m of 1 core", ClusterText.CpuOf(38, 1000));

    [Fact]
    public void CoresOfSaysTheUnitAfterTheWhole() =>
        Assert.Equal("0.81 of 3.86 cores", ClusterText.CoresOf(810, 3860));

    [Fact]
    public void MemorySaysTheNumberWithItsUnit() => Assert.Equal("2 MiB", ClusterText.Memory(2 * Mebibyte));

    [Fact]
    public void MemoryOfTheSameUnitSaysTheUnitOnceAtTheEnd() =>
        Assert.Equal("258 of 512 MiB", ClusterText.MemoryOf(258 * Mebibyte, 512 * Mebibyte));

    [Fact]
    public void MemoryOfMixedUnitsSaysEachNumberWithItsUnit() =>
        Assert.Equal("258 MiB of 2 GiB", ClusterText.MemoryOf(258 * Mebibyte, 2 * Gibibyte));

    [Fact]
    public void NodeCpuWithoutAllocatableSaysTheUsedCoresWithThePluralUnit() =>
        Assert.Equal("0.81 cores", NodeCpuWithoutAllocatable());

    /// <summary>Every output has exactly one plain space between each number and its unit, and no double space.</summary>
    [Theory]
    [MemberData(nameof(Outputs))]
    public void EveryOutputHasExactlyOneSpaceBetweenTheNumberAndTheUnit(string expected, string actual)
    {
        Assert.Equal(expected, actual);
        Assert.DoesNotContain("  ", actual, StringComparison.Ordinal);
        Assert.Matches(NumberAndUnit(), actual);
    }
}
