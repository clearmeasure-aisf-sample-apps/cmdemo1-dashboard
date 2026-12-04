namespace Dashboard.Tests;

/// <summary>
/// The words a box led to the Azure portal says of itself: the five frame kinds and the two node kinds that name a
/// resource there are said by their words and the box's name (the subscription by its words alone), and every other
/// kind by the box's name alone. Each title is pinned exactly, so the words cannot drift.
/// </summary>
public sealed class RuntimeBoxLinkResourceLeadTests
{
    private static readonly Uri Portal = new("https://portal.example.net/#/overview");

    private static LinkSet PortalLinks() => new([new KeyValuePair<string, Uri>(LinkSet.Portal, Portal)]);

    [Theory]
    [InlineData(RuntimeFrameKinds.Subscription, "sub-x", "The Azure subscription in the Azure portal")]
    [InlineData(RuntimeFrameKinds.ResourceGroup, "rg-x", "The resource group rg-x in the Azure portal")]
    [InlineData(RuntimeFrameKinds.FrontDoorProfile, "afd-x", "The Front Door profile afd-x in the Azure portal")]
    [InlineData(RuntimeFrameKinds.Plan, "plan-x", "The App Service plan plan-x in the Azure portal")]
    [InlineData(RuntimeFrameKinds.Cluster, "aks-x", "The AKS cluster aks-x in the Azure portal")]
    [InlineData(RuntimeFrameKinds.Runtime, "cae-x", "cae-x in the Azure portal")]
    [InlineData("containerAppsEnvironment", "cae-y", "cae-y in the Azure portal")]
    public void AFrameLedToThePortalIsSaidByTheWordsOfItsKind(string kind, string name, string words)
    {
        var link = RuntimeBoxLink.Of(new RuntimeFrame("frame", kind, name, PortalLinks()));

        Assert.NotNull(link);
        Assert.Equal(Portal.AbsoluteUri, link.Href);
        Assert.Equal(LinkText.Portal(words), link.Title);
    }

    [Theory]
    [InlineData(RuntimeNodeKind.StaticSite, "swa-x", "The Static Web App swa-x in the Azure portal")]
    [InlineData(RuntimeNodeKind.Sql, "sql-x", "The database sql-x in the Azure portal")]
    [InlineData(RuntimeNodeKind.WebApp, "app-x", "app-x in the Azure portal")]
    [InlineData(RuntimeNodeKind.ContainerApp, "ca-x", "ca-x in the Azure portal")]
    public void ANodeLedToThePortalIsSaidByTheWordsOfItsKind(RuntimeNodeKind kind, string name, string words)
    {
        var link = RuntimeBoxLink.Of(new RuntimeNode("node", kind, name, Links: PortalLinks()));

        Assert.NotNull(link);
        Assert.Equal(Portal.AbsoluteUri, link.Href);
        Assert.Equal(LinkText.Portal(words), link.Title);
    }

    [Fact]
    public void TheFrontDoorProfileIsCalledByTheNameTheTileCallsFrontDoor()
    {
        var link = RuntimeBoxLink.Of(new RuntimeFrame("afd", RuntimeFrameKinds.FrontDoorProfile, "afd-z", PortalLinks()));

        Assert.NotNull(link);
        Assert.StartsWith($"The {TargetStatus.FrontDoorName} profile afd-z", link.Title, StringComparison.Ordinal);
    }
}
