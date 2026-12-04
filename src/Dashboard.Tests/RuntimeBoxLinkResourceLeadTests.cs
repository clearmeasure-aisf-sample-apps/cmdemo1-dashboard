namespace Dashboard.Tests;

/// <summary>
/// The portal titles of <see cref="RuntimeBoxLink" /> for each kind of frame and node it names as a resource: the
/// words of each kind, written out here rather than taken from the app, so a changed word breaks a test instead of
/// quietly moving along with it. A kind it does not name is said by its name alone.
/// </summary>
public class RuntimeBoxLinkResourceLeadTests
{
    private static readonly Uri Portal = new("https://portal.example.net/#/overview");

    private static LinkSet PortalLink() => new([new KeyValuePair<string, Uri>(LinkSet.Portal, Portal)]);

    [Theory]
    [InlineData(RuntimeFrameKinds.Subscription, "sub-x", "The Azure subscription in the Azure portal")]
    [InlineData(RuntimeFrameKinds.ResourceGroup, "rg-x", "The resource group rg-x in the Azure portal")]
    [InlineData(RuntimeFrameKinds.FrontDoorProfile, "afd-x", "The Front Door profile afd-x in the Azure portal")]
    [InlineData(RuntimeFrameKinds.Plan, "asp-x", "The App Service plan asp-x in the Azure portal")]
    [InlineData(RuntimeFrameKinds.Cluster, "aks-x", "The AKS cluster aks-x in the Azure portal")]
    [InlineData(RuntimeFrameKinds.Runtime, "ns-x", "ns-x in the Azure portal")]
    [InlineData("somethingElse", "other-x", "other-x in the Azure portal")]
    public void AFrameIsTitledByTheWordsOfItsKindAndItsName(string kind, string name, string subject)
    {
        var link = RuntimeBoxLink.Of(new RuntimeFrame("frame_x", kind, name, PortalLink()));

        Assert.NotNull(link);
        Assert.Equal(Portal.AbsoluteUri, link.Href);
        Assert.Equal(LinkText.Portal(subject), link.Title);
    }

    [Theory]
    [InlineData(RuntimeNodeKind.StaticSite, "stapp-x", "The Static Web App stapp-x in the Azure portal")]
    [InlineData(RuntimeNodeKind.Sql, "sqldb-x", "The database sqldb-x in the Azure portal")]
    [InlineData(RuntimeNodeKind.WebApp, "app-x", "app-x in the Azure portal")]
    [InlineData(RuntimeNodeKind.Resource, "kv-x", "kv-x in the Azure portal")]
    public void ANodeIsTitledByTheWordsOfItsKindAndItsName(RuntimeNodeKind kind, string name, string subject)
    {
        var link = RuntimeBoxLink.Of(new RuntimeNode("node_x", kind, name, Links: PortalLink()));

        Assert.NotNull(link);
        Assert.Equal(Portal.AbsoluteUri, link.Href);
        Assert.Equal(LinkText.Portal(subject), link.Title);
    }

    /// <summary>The Front Door words of a profile's frame are the words the app calls Front Door everywhere else.</summary>
    [Fact]
    public void TheFrontDoorProfileTitleSaysTheFrontDoorNameTheAppUses()
    {
        var link = RuntimeBoxLink.Of(new RuntimeFrame("afd", RuntimeFrameKinds.FrontDoorProfile, "afd-x", PortalLink()));

        Assert.NotNull(link);
        Assert.StartsWith($"The {TargetStatus.FrontDoorName} profile afd-x", link.Title, StringComparison.Ordinal);
    }
}
