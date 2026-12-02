namespace Dashboard.Tests;

/// <summary>
/// <see cref="ClusterText.WorkloadsTitle" /> says "… in the Azure portal" through <see cref="LinkText.InPortal" />, so
/// the cluster's workloads tooltip keeps the portal wording the rest of the dashboard uses, character for character.
/// </summary>
public class ClusterTextWorkloadsTitleInPortalTests
{
    [Fact]
    public void WithoutAClusterTheTitleIsTheInPortalPhraseOfTheClustersWorkloads()
    {
        Assert.Equal(LinkText.Portal(LinkText.InPortal("The cluster's workloads")), ClusterText.WorkloadsTitle(null));
        Assert.Equal("The cluster's workloads in the Azure portal" + LinkText.PortalSuffix, ClusterText.WorkloadsTitle(null));
    }

    [Fact]
    public void WithAClusterTheTitleNamesItAndKeepsTheTail()
    {
        Assert.Equal(
            "The workloads of aks-tdd in the Azure portal: deployments, pods and their logs" + LinkText.PortalSuffix,
            ClusterText.WorkloadsTitle("aks-tdd"));
        Assert.Equal(
            LinkText.Portal($"{LinkText.InPortal("The workloads of aks-tdd")}: deployments, pods and their logs"),
            ClusterText.WorkloadsTitle("aks-tdd"));
    }
}
