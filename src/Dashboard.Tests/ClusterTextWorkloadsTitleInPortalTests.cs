namespace Dashboard.Tests;

/// <summary>
/// The tooltip of the link to the cluster's workloads reaches its "… in the Azure portal" words through
/// <see cref="LinkText.InPortal" />, and its words stay the same character for character.
/// </summary>
public class ClusterTextWorkloadsTitleInPortalTests
{
    [Fact]
    public void WithoutAClusterNameTheTitleIsTheClustersWorkloadsInThePortal()
    {
        Assert.Equal(LinkText.Portal(LinkText.InPortal("The cluster's workloads")), ClusterText.WorkloadsTitle(null));
        Assert.Equal(
            "The cluster's workloads in the Azure portal (opens in a new tab; the Azure portal asks you to sign in)",
            ClusterText.WorkloadsTitle(null));
    }

    [Fact]
    public void WithAClusterNameTheTitleNamesItAndWhatItsWorkloadsHold()
    {
        Assert.Equal(
            "The workloads of aks-tdd in the Azure portal: deployments, pods and their logs" + LinkText.PortalSuffix,
            ClusterText.WorkloadsTitle("aks-tdd"));
        Assert.Equal(
            LinkText.Portal($"{LinkText.InPortal("The workloads of aks-tdd")}: deployments, pods and their logs"),
            ClusterText.WorkloadsTitle("aks-tdd"));
    }
}
