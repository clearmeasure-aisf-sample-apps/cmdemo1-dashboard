namespace Dashboard.Tests;

/// <summary>
/// The namespaces and workloads links of a runtime box say "… in the Azure portal" through
/// <see cref="LinkText.InPortal" />; their tooltips stay the exact words they always were.
/// </summary>
public class RuntimeBoxLinkInPortalTests
{
    private static readonly Uri NamespacesAddress = new("https://portal.example.net/#blade/HubBlade/namespaces");
    private static readonly Uri WorkloadsAddress = new("https://portal.example.net/#blade/HubBlade/workloads");

    [Fact]
    public void ANamespaceFrameLeadsToTheClustersNamespacesInThePortal()
    {
        var frame = new RuntimeFrame("ns_tdd", "namespace", "demo-tdd", Links(RuntimeBoxLink.Namespaces, NamespacesAddress));

        var link = Assert.IsType<RuntimeLink>(RuntimeBoxLink.Of(frame));

        Assert.Equal(NamespacesAddress.AbsoluteUri, link.Href);
        Assert.Equal(
            "The namespaces of the cluster in the Azure portal: demo-tdd is one of them" + LinkText.PortalSuffix,
            link.Title);
        Assert.Equal(LinkText.Portal($"{LinkText.InPortal("The namespaces of the cluster")}: demo-tdd is one of them"), link.Title);
    }

    [Fact]
    public void AWorkloadsFrameLeadsToTheClustersWorkloadsInThePortal()
    {
        var frame = new RuntimeFrame("ns_tdd", "namespace", "demo-tdd/db", Links(LinkSet.Workloads, WorkloadsAddress));

        var link = Assert.IsType<RuntimeLink>(RuntimeBoxLink.Of(frame));

        Assert.Equal(WorkloadsAddress.AbsoluteUri, link.Href);
        Assert.Equal(
            "The workloads of the cluster in the Azure portal: demo-tdd/db is one of them" + LinkText.PortalSuffix,
            link.Title);
        Assert.Equal(LinkText.Portal($"{LinkText.InPortal("The workloads of the cluster")}: demo-tdd/db is one of them"), link.Title);
    }

    private static LinkSet Links(string key, Uri address) => new([new KeyValuePair<string, Uri>(key, address)]);
}
