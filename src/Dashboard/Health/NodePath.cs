namespace Dashboard.Health;

/// <summary>
/// The path of an endpoint the page probes, held in one place so a probe path has a single home: the record is
/// constructed from the path as it was written and from nothing else, so where these signatures are used a
/// wrong-shape argument - a bare address - is unconstructible: <see cref="AddressOf"/> and <see cref="SiteAddressOf"/>
/// take the address they ask at as their own argument, and the record holds only the path, never an address.
/// The two addresses the path stands in are said through the two delegates the record holds:
/// <list type="bullet">
/// <item><description><see cref="AddressOf"/> - a node's base address and the path, joined with exactly one
/// slash, the join <see cref="ProbeUrl.Combine(Uri, string)" /> says.</description></item>
/// <item><description><see cref="SiteAddressOf"/> - the path resolved against the address the page is served from,
/// the resolution <see cref="ProbeUrl.ResolveRelative(Uri?, string)" /> says.</description></item>
/// </list>
/// The path is wrapped as it was written: the record trims nothing and settles nothing; the front slashes are
/// settled where the path is asked at, through the two delegates, the same way
/// <see cref="SitePath.FromRoot(string)" /> says it.
/// </summary>
/// <param name="Value">The path of the endpoint, as it was written, with or without its front slash.</param>
public sealed record NodePath(string Value)
{
    /// <summary>
    /// The path as it was written; never null: a path that is not there is refused at the door, by the name of
    /// the parameter that would have held it, and the address is refused at the door, not halfway through the
    /// join.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="Value"/> is null.</exception>
    public string Value { get; init; } = Value ?? throw new ArgumentNullException(nameof(Value));

    /// <summary>
    /// The address the path is asked at: the node's base address and the path, joined with exactly one slash,
    /// said through the join <see cref="ProbeUrl.Combine(Uri, string)" /> says: the base up to its path, one slash,
    /// and the path taken from the root it is joined to.
    /// </summary>
    /// <param name="baseAddress">The node's base address. It must be absolute.</param>
    /// <exception cref="ArgumentNullException"><paramref name="baseAddress"/> is null.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="baseAddress"/> is relative, and neither argument is null.</exception>
    public Uri AddressOf(Uri baseAddress) => ProbeUrl.Combine(baseAddress, Value);

    /// <summary>
    /// The address the path is asked at, resolved against the address the page is served from, said through the
    /// resolution <see cref="ProbeUrl.ResolveRelative(Uri?, string)" /> says: the path taken from the site's root
    /// whatever it starts with. A path that names another site or carries a scheme of its own is no address at
    /// all and answers null; a page with no address of its own leaves the path relative for the client to answer
    /// for.
    /// </summary>
    /// <param name="pageAddress">The address the page is served from; null when nothing serves it.</param>
    public Uri? SiteAddressOf(Uri? pageAddress) => ProbeUrl.ResolveRelative(pageAddress, Value);
}
