namespace Dashboard.Tests;

using Dashboard.Cluster;
using Dashboard.Health;
using Dashboard.Work;

/// <summary>
/// The dashboard's empty-cell mark has one owner (#2410): <see cref="TargetStatus.NotGiven" />. The cluster tables
/// (<see cref="ClusterText.NotGiven" />), the work cells (<see cref="WorkItemsText.Missing" />) and the cost numbers
/// (<see cref="CostText.NoNumber" />) read it as aliases instead of typing the em-dash by hand, so a change to the
/// mark in one place cannot quietly split the pages.
/// </summary>
public class EmptyCellMarkOwnershipTests
{
    /// <summary>The owner is the em-dash it has always been.</summary>
    [Fact]
    public void TheTargetStatusOwnsTheEmDash() =>
        Assert.Equal("—", TargetStatus.NotGiven);

    /// <summary>Every page reads the one owner, so the four marks cannot drift apart.</summary>
    [Fact]
    public void EveryPageReadsTheOneOwner()
    {
        Assert.Equal(TargetStatus.NotGiven, ClusterText.NotGiven);
        Assert.Equal(TargetStatus.NotGiven, WorkItemsText.Missing);
        Assert.Equal(TargetStatus.NotGiven, CostText.NoNumber);
    }

    /// <summary>The work cell keeps its neighbour distinct: cost uses <see cref="WorkItemsText.NotMetered" />, not the dash.</summary>
    [Fact]
    public void CostStillUsesNotMeteredNotTheDash() =>
        Assert.NotEqual(WorkItemsText.Missing, WorkItemsText.NotMetered);
}
