namespace Dashboard.Tests;

/// <summary>
/// One owner for the shape of a quantity the cluster card says: a number, one space, its unit - <c>258 MiB</c>,
/// <c>1.25 cores</c>, <c>14 m</c>. These pins go through the public members and agree with the values the existing
/// <c>ClusterTextTests</c>, <c>ClusterTextCoresUnitTests</c>, <c>ClusterMonitorMemoryUnitTests</c> and
/// <c>ClusterTextUseAgainstTests</c> pin, so the shape cannot drift from any of its readers.
/// </summary>
public class ClusterTextQuantityTests
{
    private const double Kibibyte = 1024;
    private const double Mebibyte = Kibibyte * 1024;
    private const double Gibibyte = Mebibyte * 1024;

    /// <summary>The pod's CPU says millicores below one core and cores from one core on: one space between number and unit.</summary>
    [Fact]
    public void APodCpuSaysItsNumberThenItsUnit()
    {
        Assert.Equal("14 m", ClusterText.Cpu(14));
        Assert.Equal("1.25 cores", ClusterText.Cpu(1250));
    }

    /// <summary>A pod against its limit: the used number, the whole, then the whole's unit - <c>38 m of 1 core</c>.</summary>
    [Fact]
    public void APodCpuAgainstItsLimitSaysTheUnitOnceWhereBothShareIt()
    {
        Assert.Equal("38 m of 1 core", ClusterText.CpuOf(38, 1000));
    }

    /// <summary>A node's plain CPU says its cores then the unit: <c>0.81 cores</c>.</summary>
    [Fact]
    public void ANodesPlainCpuSaysItsNumberThenItsUnit()
    {
        Assert.Equal("0.81 cores", ClusterText.NodeCpu(ResourceUses.Node(usage: 812)));
    }

    /// <summary>Memory says its number then its unit, in KiB, MiB and GiB alike.</summary>
    [Fact]
    public void MemorySaysItsNumberThenItsUnitInEveryUnit()
    {
        Assert.Equal("512 KiB", ClusterText.Memory(524288));
        Assert.Equal("258 MiB", ClusterText.Memory(271000000));
        Assert.Equal("9.2 GiB", ClusterText.Memory(9876543210));
    }

    /// <summary>Memory against a whole says the unit once where both share it, and both units where they do not.</summary>
    [Fact]
    public void MemoryAgainstAWholeSaysTheUnitOnceOrTwice()
    {
        Assert.Equal("258 of 512 MiB", ClusterText.MemoryOf(271000000, 536870912));
        Assert.Equal("258 MiB of 2 GiB", ClusterText.MemoryOf(271000000, 2147483648));
        Assert.Equal("1 MiB of 1 GiB", ClusterText.MemoryOf(Mebibyte, Gibibyte));
    }
}
