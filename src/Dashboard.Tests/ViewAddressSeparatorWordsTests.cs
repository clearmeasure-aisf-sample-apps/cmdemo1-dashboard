using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The two characters that frame and separate the words of a hash - the segment separator <c>/</c> and the hash
/// mark <c>#</c> - are named once on <c>ViewAddress</c> as private consts beside the five name consts, so a
/// rename or a change to another character cannot silently break the round trip between the reading side
/// (<see cref="ViewAddress.Parse(string)" />) and the writing side (<see cref="ViewAddress.ToHash" />).
/// <para>
/// The consts are private and the app declares no <c>InternalsVisibleTo</c>, so their value is pinned by
/// reflection under each name (as <see cref="DeploymentStateWordsTests" /> does for the deployment state words);
/// the round trip is pinned through the public <see cref="ViewAddress.Parse(string)" /> and
/// <see cref="ViewAddress.ToHash" /> pair: every address the page can hold writes a hash that reads back as the
/// same address, and a hash mark in front of that hash is walked past by the reader.
/// </para>
/// </summary>
public class ViewAddressSeparatorWordsTests
{
    /// <summary>The value of one private const of <see cref="ViewAddress" />, reached by reflection under its own name.</summary>
    private static char CharOf(string name)
    {
        var field = typeof(ViewAddress).GetField(name, BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, $"{name} is a const.");
        Assert.True(field.IsPrivate, $"{name} is private.");
        Assert.Null(typeof(ViewAddress).GetField(name, BindingFlags.Public | BindingFlags.Static));
        return (char)field.GetRawConstantValue()!;
    }

    /// <summary>
    /// The two separator characters are the ones the page's bar uses: the slash between the words of a hash and
    /// the mark that opens it.
    /// </summary>
    [Theory]
    [InlineData("SegmentSeparator", '/')]
    [InlineData("HashMark", '#')]
    public void EachSeparatorConstIsTheCharacterItNames(string name, char expected)
    {
        Assert.Equal(expected, CharOf(name));
    }

    /// <summary>
    /// Every address the page can hold round-trips through <see cref="ViewAddress.ToHash" /> and
    /// <see cref="ViewAddress.Parse(string)" />: the hash an address writes opens that same address again, and a
    /// hash mark in front of that hash is walked past by the reader so the same address comes out. The six
    /// addresses covered are the plain runtime view, an environment's runtime view, its database view, its
    /// application view, the cluster view, and the work items view with no filter, bot and team.
    /// </summary>
    [Theory]
    [InlineData("runtime")]
    [InlineData("runtime/uat")]
    [InlineData("runtime/uat/database")]
    [InlineData("runtime/uat/app/ui")]
    [InlineData("cluster")]
    [InlineData("work-items")]
    [InlineData("work-items/bot")]
    [InlineData("work-items/team")]
    public void EveryAddressRoundTripsThroughHashAndParse(string expectedHash)
    {
        var address = ViewAddress.Parse(expectedHash);

        // The address writes the hash that opened it.
        Assert.Equal(expectedHash, address.ToHash());

        // The hash reads back as the same address.
        Assert.Equal(address, ViewAddress.Parse(address.ToHash()));

        // A hash mark in front is walked past: the same address comes out.
        Assert.Equal(address, ViewAddress.Parse("#" + address.ToHash()));
    }
}
