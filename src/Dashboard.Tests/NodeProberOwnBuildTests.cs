using System.Net;

namespace Dashboard.Tests;

public class NodeProberOwnBuildTests
{
    private readonly SignallingTimeProvider _time = NodeProberMother.Time();

    // ---------------------------------------------------------------- #1142: the dashboard's own build file, read from its own address

    /// <summary>The path the page's own build file was asked for, or nothing when nothing was asked.</summary>
    private static string? Asked(StubHandler handler) => handler.RequestedUrls.SingleOrDefault();

    [Theory]
    [InlineData("/build-facts.json")]
    [InlineData("build-facts.json")]
    [InlineData("///build-facts.json")]
    public async Task TheOwnBuildIsReadFromThePageAddressWhateverItsFrontSlashes(string buildPath)
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, NodeProberMother.OwnBuildFacts));

        var build = await NodeProberMother.Prober(handler, _time).ReadOwnBuildAsync(new Uri(Optics.Page), new NodePath(buildPath), CancellationToken.None);

        Assert.Equal("https://dashboard.example.net/build-facts.json", Asked(handler));
        Assert.NotNull(build);
        Assert.Equal("1.0.57", build.Version);
        Assert.Equal("5c0ffee5c0ffee5c0ffee", build.Commit);
    }

    [Theory]
    [InlineData("/build-facts.json")]
    [InlineData("build-facts.json")]
    public async Task TheOwnBuildIsReadFromTheRootOfTheSiteThePageIsServedUnder(string buildPath)
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, NodeProberMother.OwnBuildFacts));

        var build = await NodeProberMother.Prober(handler, _time).ReadOwnBuildAsync(new Uri("https://dashboard.example.net/dash/"), new NodePath(buildPath), CancellationToken.None);

        Assert.Equal("https://dashboard.example.net/dash/build-facts.json", Asked(handler));
        Assert.NotNull(build);
    }

    [Theory]
    [InlineData("https://elsewhere.example/build-facts.json")]
    [InlineData("HTTP://elsewhere.example/build-facts.json")]
    [InlineData("ftp://elsewhere.example/build-facts.json")]
    [InlineData("mailto:build-facts.json")]
    public async Task APathThatNamesAnotherSiteOrCarriesASchemeIsNoOwnBuildAndAsksNothing(string buildPath)
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, NodeProberMother.OwnBuildFacts));

        var build = await NodeProberMother.Prober(handler, _time).ReadOwnBuildAsync(new Uri(Optics.Page), new NodePath(buildPath), CancellationToken.None);

        Assert.Null(build);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task TheOwnBuildPathIsRefusedByTheNameBuildPath()
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, NodeProberMother.OwnBuildFacts));

        var refused = await Assert.ThrowsAsync<ArgumentNullException>(
            () => NodeProberMother.Prober(handler, _time).ReadOwnBuildAsync(new Uri(Optics.Page), new NodePath(null!), CancellationToken.None));

        Assert.Equal("Value", refused.ParamName);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task TheOwnBuildPageAddressIsRefusedByTheNamePageAddress()
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, NodeProberMother.OwnBuildFacts));

        var refused = await Assert.ThrowsAsync<ArgumentNullException>(
            () => NodeProberMother.Prober(handler, _time).ReadOwnBuildAsync(null!, new NodePath("/build-facts.json"), CancellationToken.None));

        Assert.Equal("pageAddress", refused.ParamName);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task TheOwnBuildIsAskedWithoutTheBrowserCache()
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, NodeProberMother.OwnBuildFacts));

        await NodeProberMother.Prober(handler, _time).ReadOwnBuildAsync(new Uri(Optics.Page), new NodePath("/build-facts.json"), CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("no-store", NodeProberMother.FetchOption(request, "cache"));
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, NodeProberMother.OwnBuildFacts)]
    [InlineData(HttpStatusCode.OK, "not json")]
    [InlineData(HttpStatusCode.OK, "")]
    public async Task AnOwnBuildFileThatIsNotThereOrNotItsJSONIsNoBuildFacts(HttpStatusCode status, string body)
    {
        var handler = new StubHandler(_ => StubHandler.Answer(status, body));

        Assert.Null(await NodeProberMother.Prober(handler, _time).ReadOwnBuildAsync(new Uri(Optics.Page), new NodePath("/build-facts.json"), CancellationToken.None));
    }

    [Fact]
    public async Task AnOwnBuildPathOfAPageWithNoAddressOfItsOwnIsRefusedByTheAddress()
    {
        // The app always gives the monitor the page's own address, absolute; a page with no address of its own (a
        // relative one, without a scheme) cannot resolve the path, and the address refuses it in the framework's
        // own words, before anything is asked of the client (#1142).
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.OK, NodeProberMother.OwnBuildFacts));

        var refused = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => NodeProberMother.Prober(handler, _time).ReadOwnBuildAsync(new Uri("/dash/", UriKind.Relative), new NodePath("/build-facts.json"), CancellationToken.None));

        Assert.Equal("baseUri", refused.ParamName);
        Assert.Empty(handler.Requests);
    }
}
