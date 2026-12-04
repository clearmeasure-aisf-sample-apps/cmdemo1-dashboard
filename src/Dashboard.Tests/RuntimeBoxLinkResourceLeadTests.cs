namespace Dashboard.Tests;

/// <summary>
/// The words a box of the runtime diagram is said by in the Azure portal: each frame kind and node kind the
/// vocabulary knows leads with its own words and then the box's name (the subscription's words stand alone), and
/// any other kind is said by its name alone. Pinned byte for byte, so naming the words changes no title.
/// </summary>
public sealed class RuntimeBoxLinkResourceLeadTests
{
    private static readonly Uri Portal = new("https://portal.example.net/#/overview");

    private static readonly LinkSet PortalOnly = new([new KeyValuePair<string, Uri>(LinkSet.Portal, Portal)]);

    [Theory]
    [InlineData(RuntimeFrameKinds.Subscription, "sub-x", "The Azure subscription in the Azure portal")]
    [InlineData(RuntimeFrameKinds.ResourceGroup, "rg-x", "The resource group rg-x in the Azure portal")]
    [InlineData(RuntimeFrameKinds.FrontDoorProfile, "fd-x", "The Front Door profile fd-x in the Azure portal")]
    [InlineData(RuntimeFrameKinds.Plan, "asp-x", "The App Service plan asp-x in the Azure portal")]
    [InlineData(RuntimeFrameKinds.Cluster, "aks-x", "The AKS cluster aks-x in the Azure portal")]
    [InlineData(RuntimeFrameKinds.Runtime, "web-x", "web-x in the Azure portal")]
    [InlineData("somethingElse", "other-x", "other-x in the Azure portal")]
    public void AFrameLedToThePortalIsSaidByTheLeadOfItsKind(string kind, string name, string subject)
    {
        var link = RuntimeBoxLink.Of(new RuntimeFrame("demo", kind, name, PortalOnly));

        Assert.NotNull(link);
        Assert.Equal(Portal.AbsoluteUri, link.Href);
        Assert.Equal(LinkText.Portal(subject), link.Title);
    }

    [Theory]
    [InlineData(RuntimeNodeKind.StaticSite, "stapp-x", "The Static Web App stapp-x in the Azure portal")]
    [InlineData(RuntimeNodeKind.Sql, "sqldb-x", "The database sqldb-x in the Azure portal")]
    [InlineData(RuntimeNodeKind.WebApp, "app-x", "app-x in the Azure portal")]
    [InlineData(RuntimeNodeKind.Other, "thing-x", "thing-x in the Azure portal")]
    public void ANodeLedToThePortalIsSaidByTheLeadOfItsKind(RuntimeNodeKind kind, string name, string subject)
    {
        var link = RuntimeBoxLink.Of(new RuntimeNode("demo", kind, name, Links: PortalOnly));

        Assert.NotNull(link);
        Assert.Equal(Portal.AbsoluteUri, link.Href);
        Assert.Equal(LinkText.Portal(subject), link.Title);
    }

    [Fact]
    public void TheFrontDoorProfileLeadSaysTheNameTheTileOwns()
    {
        var link = RuntimeBoxLink.Of(new RuntimeFrame("fd", RuntimeFrameKinds.FrontDoorProfile, "fd-x", PortalOnly));

        Assert.NotNull(link);
        Assert.StartsWith("The " + TargetStatus.FrontDoorName + " profile fd-x", link.Title, StringComparison.Ordinal);
    }
}
