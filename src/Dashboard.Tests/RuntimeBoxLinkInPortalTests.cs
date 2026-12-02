namespace Dashboard.Tests;

/// <summary>
/// The titles of a namespace frame's link and of a workloads link reach their "… in the Azure portal" words through
/// <see cref="LinkText.InPortal" />, and their words stay the same character for character.
/// </summary>
public class RuntimeBoxLinkInPortalTests
{
    private const string PortalHint = " (opens in a new tab; the Azure portal asks you to sign in)";

    private static readonly Uri Namespaces = new("https://portal.example.net/#blade/HubBlade/namespaces");
    private static readonly Uri Workloads = new("https://portal.example.net/#blade/HubBlade/workloads");

    [Fact]
    public void ANamespaceFrameLeadsToTheClustersNamespacesInThePortal()
    {
        var frame = new RuntimeFrame("ns_tdd", "namespace", "demo-tdd", Links(RuntimeBoxLink.Namespaces, Namespaces));

        var link = Assert.IsType<RuntimeLink>(RuntimeBoxLink.Of(frame));

        Assert.Equal(Namespaces.ToString(), link.Href);
        Assert.Equal("The namespaces of the cluster in the Azure portal: demo-tdd is one of them" + PortalHint, link.Title);
        Assert.Equal(
            LinkText.Portal($"{LinkText.InPortal("The namespaces of the cluster")}: demo-tdd is one of them"),
            link.Title);
    }

    [Fact]
    public void AWorkloadsFrameLeadsToTheClustersWorkloadsInThePortal()
    {
        var frame = new RuntimeFrame("app_db", "application", "demo-tdd/db", Links(LinkSet.Workloads, Workloads));

        var link = Assert.IsType<RuntimeLink>(RuntimeBoxLink.Of(frame));

        Assert.Equal(Workloads.ToString(), link.Href);
        Assert.Equal("The workloads of the cluster in the Azure portal: demo-tdd/db is one of them" + PortalHint, link.Title);
        Assert.Equal(
            LinkText.Portal($"{LinkText.InPortal("The workloads of the cluster")}: demo-tdd/db is one of them"),
            link.Title);
    }

    private static LinkSet Links(string key, Uri address) => new([new KeyValuePair<string, Uri>(key, address)]);
}
