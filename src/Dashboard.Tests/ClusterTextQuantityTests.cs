namespace Dashboard.Tests;

/// <summary>
/// The quantity a cluster card says — a number and its unit, separated by one space — is now owned by the one private
/// <c>ClusterText.Quantity</c> that <see cref="ClusterText.CoresOf" />, <see cref="ClusterText.Cpu" />,
/// <see cref="ClusterText.CpuOf" />, <see cref="ClusterText.NodeCpu" />, <see cref="ClusterText.Memory" /> and
/// <see cref="ClusterText.MemoryOf" /> all read through. Through the public members, each arm pins one example, and
/// every expected value is the one the existing <see cref="ClusterTextTests" />, <see cref="ClusterTextCoresUnitTests" />,
/// <see cref="ClusterMonitorMemoryUnitTests" /> and <see cref="ClusterTextUseAgainstTests" /> already agree with.
/// </summary>
public class ClusterTextQuantityTests
{

    /// <summary>The pod's plain CPU: the millicore arm below one core, then the cores arm.</summary>
    [Fact]
    public void ThePodsCpuSaysTheNumberAndTheUnit()
    {
        Assert.Equal("14 m", ClusterText.Cpu(14));
        Assert.Equal("1.25 cores", ClusterText.Cpu(1250));
    }

    /// <summary>The node's plain CPU reads what it offers and says it in cores: <c>0.81 cores</c>.</summary>
    [Fact]
    public void TheNodesCpuSaysTheNumberAndTheUnit()
    {
        Assert.Equal("0.81 cores", ClusterText.NodeCpu(ResourceUses.Node(usage: 812)));
    }

    /// <summary>The pod's CPU against its limit: the mixed-unit arm, each side in its own unit - <c>38 m of 1 core</c>.</summary>
    [Fact]
    public void ThePodsCpuAgainstItsLimitSaysEachSideInItsOwnUnit()
    {
        Assert.Equal("38 m of 1 core", ClusterText.CpuOf(38, 1000));
    }

    /// <summary>The node's CPU against what it offers, the <c>of</c> phrase built on the quantity: <c>0.81 of 3.86 cores</c>.</summary>
    [Fact]
    public void TheNodesCpuAgainstWhatItOffersSaysTheQuantityOfTheQuantity()
    {
        Assert.Equal("0.81 of 3.86 cores", ClusterText.NodeCpu(ResourceUses.Node(usage: 812, allocatable: 3860)));
    }

    /// <summary>Memory says a number and its unit in each of the three binary units it names: KiB, MiB, GiB.</summary>
    [Fact]
    public void MemorySaysTheNumberAndTheUnitInEachBinaryUnit()
    {
        Assert.Equal("512 KiB", ClusterText.Memory(524288));
        Assert.Equal("258 MiB", ClusterText.Memory(271000000));
        Assert.Equal("9.2 GiB", ClusterText.Memory(9876543210));
    }

    /// <summary>Memory against a limit or a capacity: both sides in one unit say the unit once, and two sides in
    /// different units each say their own.</summary>
    [Fact]
    public void MemoryAgainstALimitSaysOneUnitWhereBothShareItAndBothOtherwise()
    {
        Assert.Equal("258 of 512 MiB", ClusterText.MemoryOf(271000000, 536870912));
        Assert.Equal("258 MiB of 2 GiB", ClusterText.MemoryOf(271000000, 2147483648));
    }

    /// <summary>The memory use of a node, the <c>of</c> phrase built on the quantity: <c>9.2 of 12.5 GiB</c>.</summary>
    [Fact]
    public void TheNodesMemoryAgainstWhatItOffersSaysTheQuantityOfTheQuantity()
    {
        Assert.Equal("9.2 of 12.5 GiB", ClusterText.NodeMemory(ResourceUses.Node(usage: 9876543210, allocatable: 13400000000)));
    }
}
