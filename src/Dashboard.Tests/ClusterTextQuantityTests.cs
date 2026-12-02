namespace Dashboard.Tests;

/// <summary>
/// The one owner of the "<c>&lt;number&gt; &lt;unit&gt;</c>" quantity the cluster card says -
/// <see cref="ClusterText" />'s private <c>Quantity</c> - pinned here through the public members, one example per
/// arm. The exact words agree with <see cref="ClusterTextTests" />, <see cref="ClusterTextCoresUnitTests" />,
/// <see cref="ClusterMonitorMemoryUnitTests" /> and <see cref="ClusterTextUseAgainstTests" />, so the quantity
/// cannot drift from any of them.
/// </summary>
public class ClusterTextQuantityTests
{
    private const double Kibibyte = 1024;
    private const double Mebibyte = Kibibyte * 1024;
    private const double Gibibyte = Mebibyte * 1024;

    /// <summary>The pod's CPU quantity below one core, in millicores: <c>14 m</c>.</summary>
    [Fact]
    public void ASubCoreCpuIsSaidInMillicores() =>
        Assert.Equal("14 m", ClusterText.Cpu(14));

    /// <summary>The pod's CPU quantity from one core on, in cores: <c>1.25 cores</c>.</summary>
    [Fact]
    public void ACpuFromOneCoreOnIsSaidInCores() =>
        Assert.Equal("1.25 cores", ClusterText.Cpu(1250));

    /// <summary>A pod's CPU against its limit, the millicore arm: <c>38 m of 1 core</c>.</summary>
    [Fact]
    public void ASubCoreCpuOfIsSaidInMillicoresAgainstTheCoresItIsOf() =>
        Assert.Equal("38 m of 1 core", ClusterText.CpuOf(38, 1000));

    /// <summary>Bytes said in each binary unit the memory quantity reaches: <c>512 KiB</c>, <c>258 MiB</c>, <c>9.2 GiB</c>.</summary>
    [Theory]
    [InlineData(512 * Kibibyte, "512 KiB")]
    [InlineData(258 * Mebibyte, "258 MiB")]
    [InlineData(9.2 * Gibibyte, "9.2 GiB")]
    public void MemoryIsSaidInTheUnitItReaches(double bytes, string words) =>
        Assert.Equal(words, ClusterText.Memory(bytes));

    /// <summary>Memory against its whole in the same unit: the unit stands once, after the whole: <c>258 of 512 MiB</c>.</summary>
    [Fact]
    public void AMemoryOfInTheSameUnitSaysTheUnitOnce() =>
        Assert.Equal("258 of 512 MiB", ClusterText.MemoryOf(258 * Mebibyte, 512 * Mebibyte));

    /// <summary>Memory against its whole in a different unit: each number keeps its own unit: <c>258 MiB of 1 GiB</c>.</summary>
    [Fact]
    public void AMemoryOfInMixedUnitsSaysEachUnit() =>
        Assert.Equal("258 MiB of 1 GiB", ClusterText.MemoryOf(258 * Mebibyte, Gibibyte));
}
