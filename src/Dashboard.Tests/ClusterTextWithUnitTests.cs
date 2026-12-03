namespace Dashboard.Tests;

/// <summary>
/// The seven "number and unit" phrases of <see cref="ClusterText"/> - in <see cref="ClusterText.CoresOf" />,
/// both arms of <see cref="ClusterText.Cpu" />, <see cref="ClusterText.CpuOf" />, <see cref="ClusterText.NodeCpu" />,
/// <see cref="ClusterText.Memory" /> and both units of <see cref="ClusterText.MemoryOf" /> - now all build their
/// phrase through the one private <c>ClusterText.WithUnit(number, unit)</c>, which keeps the space between them in
/// the one private const <c>UnitSeparator</c>. These tests pin that every output is exactly the string the hand-typed
/// interpolations used to give.
/// </summary>
public class ClusterTextWithUnitTests
{
    private const double Mebibyte = 1024 * 1024;
    private const double Gibibyte = 1024 * Mebibyte;

    [Fact]
    public void CpuBelowOneCoreSaysMillicores() => Assert.Equal("14 m", ClusterText.Cpu(14));

    [Fact]
    public void CpuOfExactlyOneCoreSaysCore() => Assert.Equal("1 core", ClusterText.Cpu(1000));

    [Fact]
    public void CpuAboveOneCoreSaysCores() => Assert.Equal("1.25 cores", ClusterText.Cpu(1250));

    [Fact]
    public void CpuOfTwoMillicoreAmountsSaysTheUnitOnce() => Assert.Equal("14 of 500 m", ClusterText.CpuOf(14, 500));

    [Fact]
    public void CpuOfMixedUnitsSaysEachUnit() => Assert.Equal("38 m of 1 core", ClusterText.CpuOf(38, 1000));

    [Fact]
    public void CoresOfSaysTheUnitAfterTheWhole() => Assert.Equal("0.81 of 3.86 cores", ClusterText.CoresOf(810, 3860));

    [Fact]
    public void MemorySaysTheNumberAndItsUnit() => Assert.Equal("2 MiB", ClusterText.Memory(2 * 1024 * 1024));

    [Fact]
    public void MemoryOfTheSameUnitSaysTheUnitOnce() =>
        Assert.Equal("258 of 512 MiB", ClusterText.MemoryOf(258 * Mebibyte, 512 * Mebibyte));

    [Fact]
    public void MemoryOfMixedUnitsSaysEachUnit() =>
        Assert.Equal("258 MiB of 2 GiB", ClusterText.MemoryOf(258 * Mebibyte, 2 * Gibibyte));

    [Fact]
    public void NodeCpuWithoutAllocatableSaysCores() =>
        Assert.Equal("0.81 cores", ClusterText.NodeCpu(new ResourceUse(810, null, null)));

    /// <summary>Every number-and-unit phrase has exactly one plain space between the number and its unit.</summary>
    [Theory]
    [InlineData("14 m", "14", "m")]
    [InlineData("1 core", "1", "core")]
    [InlineData("1.25 cores", "1.25", "cores")]
    [InlineData("2 MiB", "2", "MiB")]
    [InlineData("0.81 cores", "0.81", "cores")]
    public void EveryPhraseHasExactlyOneSpaceBetweenNumberAndUnit(string expected, string number, string unit)
    {
        string[] outputs =
        [
            ClusterText.Cpu(14),
            ClusterText.Cpu(1000),
            ClusterText.Cpu(1250),
            ClusterText.Memory(2 * Mebibyte),
            ClusterText.NodeCpu(new ResourceUse(810, null, null))!
        ];

        Assert.Contains(expected, outputs);
        Assert.Equal(number + " " + unit, expected);
        Assert.Single(expected, ' ');
    }

    /// <summary>The phrases against a whole keep one space before each unit they say, and none doubled.</summary>
    [Fact]
    public void AgainstPhrasesHaveNoDoubledSpace()
    {
        string[] outputs =
        [
            ClusterText.CpuOf(14, 500),
            ClusterText.CpuOf(38, 1000),
            ClusterText.CoresOf(810, 3860),
            ClusterText.MemoryOf(258 * Mebibyte, 512 * Mebibyte),
            ClusterText.MemoryOf(258 * Mebibyte, 2 * Gibibyte)
        ];

        Assert.All(outputs, output => Assert.DoesNotContain("  ", output, StringComparison.Ordinal));
        Assert.EndsWith(" m", outputs[0], StringComparison.Ordinal);
        Assert.Contains("38 m of", outputs[1], StringComparison.Ordinal);
        Assert.EndsWith(" cores", outputs[2], StringComparison.Ordinal);
        Assert.EndsWith(" MiB", outputs[3], StringComparison.Ordinal);
        Assert.Contains("258 MiB of 2 GiB", outputs[4], StringComparison.Ordinal);
    }
}
