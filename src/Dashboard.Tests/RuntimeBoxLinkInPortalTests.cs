namespace Dashboard.Tests;

/// <summary>
/// The namespaces and workloads links of <see cref="RuntimeBoxLink" /> reach the words "in the Azure portal" through
/// <see cref="LinkText.InPortal" />, and their tooltips stay the same words.
/// </summary>
public class RuntimeBoxLinkInPortalTests
{
    private static readonly Uri Address = new("https://portal.example.net/#blade/HubBlade/list");

    private static string? TitleOf(string key) =>
        RuntimeBoxLink.Of(new RuntimeFrame("ns_tdd", "namespace", "demo-tdd", new LinkSet([new KeyValuePair<string, Uri>(key, Address)])))?.Title;

    [Fact]
    public void ANamespaceFrameKeepsItsExactWords()
    {
        Assert.Equal(
            "The namespaces of the cluster in the Azure portal: demo-tdd is one of them" + LinkText.PortalSuffix,
            TitleOf(RuntimeBoxLink.Namespaces));
        Assert.Equal(
            LinkText.Portal($"{LinkText.InPortal("The namespaces of the cluster")}: demo-tdd is one of them"),
            TitleOf(RuntimeBoxLink.Namespaces));
    }

    [Fact]
    public void AWorkloadsFrameKeepsItsExactWords()
    {
        Assert.Equal(
            "The workloads of the cluster in the Azure portal: demo-tdd is one of them" + LinkText.PortalSuffix,
            TitleOf(LinkSet.Workloads));
        Assert.Equal(
            LinkText.Portal($"{LinkText.InPortal("The workloads of the cluster")}: demo-tdd is one of them"),
            TitleOf(LinkSet.Workloads));
    }
}
