namespace Dashboard.Tests;

/// <summary>
/// <see cref="NodePath" /> is the path of an endpoint the page probes, wrapped as it was written, and the two
/// addresses it stands in - the one it is asked at against a node's base address, and the one it is resolved
/// against the page's own address - said through the two delegates <see cref="ProbeUrl" /> holds:
/// <see cref="ProbeUrl.Combine" /> for the join, <see cref="ProbeUrl.ResolveRelative" /> for the resolution.
/// This file pins what the delegates say of the path the record holds: the join with the base with and without
/// its trailing slash and the path with and without its leading slashes - <c>https://node.example/</c> and
/// <c>health</c> making <c>https://node.example/health</c> - the refusals, each by the name of the parameter
/// refused, and the relative base refused in the address's own words; and the resolution under a page that stands
/// under a path of its own, the path that names another site answering null, and the page with no address of its
/// own leaving the path relative.
/// <para>
/// Nothing here reaches the network and nothing asks a clock what time it is: the record holds a path and says
/// an address, and every address below is one the test brought.
/// </para>
/// </summary>
public class NodePathTests
{
    // ---------------------------------------------------------------- the join: the base and the path, one slash

    /// <summary>The base, without its trailing slash, one slash, and the path, without its leading one: the base
    /// with and without its trailing slash, the path with and without its leading slashes, and the path that
    /// fronts a run of slashes, which the join collapses to the one it adds.</summary>
    [Theory]
    [InlineData("https://node.example/", "health", "https://node.example/health")]
    [InlineData("https://node.example/", "/health", "https://node.example/health")]
    [InlineData("https://node.example", "health", "https://node.example/health")]
    [InlineData("https://node.example", "//health", "https://node.example/health")]
    [InlineData("https://node.example/base/", "/_version", "https://node.example/base/_version")]
    [InlineData("http://localhost:5000", "health/ready", "http://localhost:5000/health/ready")]
    public void TheBaseAndThePathAreJoinedWithExactlyOneSlash(string baseAddress, string path, string asked) =>
        Assert.Equal(asked, new NodePath(path).AddressOf(new Uri(baseAddress)).AbsoluteUri);

    /// <summary>The join takes the base up to its path, so the query and the fragment the base carried stand in
    /// the address it says not at all.</summary>
    [Theory]
    [InlineData("https://node.example/p?q=1", "health", "https://node.example/p/health")]
    [InlineData("https://node.example/p#frag", "/health", "https://node.example/p/health")]
    public void TheQueryAndTheFragmentOfTheBaseAddressDoNotStandInTheJoinedAddress(string baseAddress, string path, string asked)
    {
        var joined = new NodePath(path).AddressOf(new Uri(baseAddress));

        Assert.Equal(asked, joined.AbsoluteUri);
        Assert.Empty(joined.Query);
        Assert.Empty(joined.Fragment);
    }

    // ---------------------------------------------------------------- the refusals, by the names of their parameters

    /// <summary>The base address that is not there is refused by the name of the parameter it would have
    /// filled, and the path that is not there is refused by the name of its own: the address is refused at the
    /// door, not halfway through the join.</summary>
    [Fact]
    public void ANullBaseAddressIsRefusedByTheNameBaseAddress()
    {
        var refused = Assert.Throws<ArgumentNullException>(() => new NodePath("/health").AddressOf(null!));

        Assert.Equal("baseAddress", refused.ParamName);
    }

    /// <summary>The path that is not there is refused at the door, by the name of the parameter that would have
    /// held it: the record holds only the path and never a null, and the refusal stands before any address the
    /// path is asked at.</summary>
    [Fact]
    public void ANullPathIsRefusedByTheNameValue()
    {
        var refused = Assert.Throws<ArgumentNullException>(() => new NodePath(null!));

        Assert.Equal("Value", refused.ParamName);
    }

    /// <summary>The base that is relative to a page is no base at all: the address the path asks at must be
    /// absolute, and the refusal says it in the address's own words and names no argument.</summary>
    [Theory]
    [InlineData("rel/path")]
    [InlineData("./a")]
    [InlineData("x")]
    public void ABaseAddressThatIsRelativeToThePageIsRefused(string baseAddress)
    {
        var refused = Assert.Throws<InvalidOperationException>(
            () => new NodePath("/health").AddressOf(new Uri(baseAddress, UriKind.Relative)));

        Assert.Equal("This operation is not supported for a relative URI.", refused.Message);
    }

    // ---------------------------------------------------------------- the resolution, against the page's own address

    /// <summary>The path is taken from the site's root whatever it starts with - the front slash written, left
    /// out, or a run of them standing - and resolved against the page's address into the absolute address the
    /// request goes to: a page served under a path of its own keeps it, because the address of a page always
    /// ends in the slash that closes it.</summary>
    [Theory]
    [InlineData("https://dash.example.net/dash/", "build-facts.json", "https://dash.example.net/dash/build-facts.json")]
    [InlineData("https://dash.example.net/dash/", "/build-facts.json", "https://dash.example.net/dash/build-facts.json")]
    [InlineData("https://dash.example.net/dash/", "///build-facts.json", "https://dash.example.net/dash/build-facts.json")]
    [InlineData("https://dash.example.net/", "/topology.json", "https://dash.example.net/topology.json")]
    public void ASitePathIsResolvedAgainstThePageAddress(string pageAddress, string path, string asked)
    {
        var resolved = new NodePath(path).SiteAddressOf(new Uri(pageAddress));

        Assert.NotNull(resolved);
        Assert.True(resolved.IsAbsoluteUri, "the address of a request is absolute");
        Assert.Equal(asked, resolved.AbsoluteUri);
    }

    /// <summary>The page's address contributes its scheme, its host, its port, and the path the page stands
    /// under - and neither its query nor its fragment, which belong to the page being read and not to the file
    /// asked for.</summary>
    [Theory]
    [InlineData("https://dash.example.net/dash/?x=1", "build-facts.json", "https://dash.example.net/dash/build-facts.json")]
    [InlineData("https://dash.example.net/index.html?x=1#top", "/topology.json", "https://dash.example.net/topology.json")]
    public void TheQueryAndTheFragmentOfThePageAddressDoNotStandInTheAddressAsked(string pageAddress, string path, string asked)
    {
        var resolved = new NodePath(path).SiteAddressOf(new Uri(pageAddress));

        Assert.NotNull(resolved);
        Assert.Equal(asked, resolved.AbsoluteUri);
        Assert.Empty(resolved.Query);
        Assert.Empty(resolved.Fragment);
    }

    /// <summary>A path that names another site, or carries a scheme of its own, is no path of this site and so
    /// no address at all: null, and the caller reads nothing.</summary>
    [Theory]
    [InlineData("https://elsewhere.example/build-facts.json")]
    [InlineData("HTTP://elsewhere.example/build-facts.json")]
    [InlineData("ftp://elsewhere.example/build-facts.json")]
    [InlineData("a:b")]
    public void APathNamingAnotherSiteOrCarryingASchemeIsNoAddress(string path)
    {
        Assert.Null(new NodePath(path).SiteAddressOf(new Uri("https://dash.example.net/dash/")));
    }

    /// <summary>A page with no address of its own resolves nothing, and the path stands as the relative address
    /// it is, for the client to answer for as it answers for any relative request.</summary>
    [Theory]
    [InlineData("/build-facts.json", "build-facts.json")]
    [InlineData("build-facts.json", "build-facts.json")]
    [InlineData("///runtime/uat.svg", "runtime/uat.svg")]
    public void WithoutAPageAddressThePathStandsAsARelativeAddress(string path, string relative)
    {
        var resolved = new NodePath(path).SiteAddressOf(null!);

        Assert.NotNull(resolved);
        Assert.False(resolved.IsAbsoluteUri, "a path with nothing to resolve it against stays relative");
        Assert.Equal(relative, resolved.ToString());
    }
}
