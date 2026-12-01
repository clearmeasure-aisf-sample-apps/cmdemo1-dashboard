namespace Dashboard.Tests;

/// <summary>
/// <see cref="ClusterText.WorkloadsTitle" /> reaches the words "in the Azure portal" through
/// <see cref="LinkText.InPortal" />, and its tooltip stays the same words for no cluster and for a named one.
/// </summary>
public class ClusterTextWorkloadsTitleInPortalTests
{
    [Fact]
    public void WithoutAClusterTheTitleIsTheClusterWorkloadsInPortal()
    {
        Assert.Equal(LinkText.Portal(LinkText.InPortal("The cluster's workloads")), ClusterText.WorkloadsTitle(null));
        Assert.Equal("The cluster's workloads in the Azure portal" + LinkText.PortalSuffix, ClusterText.WorkloadsTitle(null));
    }

    [Fact]
    public void ANamedClusterKeepsItsExactWords()
    {
        Assert.Equal(
            "The workloads of aks-tdd in the Azure portal: deployments, pods and their logs" + LinkText.PortalSuffix,
            ClusterText.WorkloadsTitle("aks-tdd"));
        Assert.Equal(
            LinkText.Portal($"{LinkText.InPortal("The workloads of aks-tdd")}: deployments, pods and their logs"),
            ClusterText.WorkloadsTitle("aks-tdd"));
    }
}
