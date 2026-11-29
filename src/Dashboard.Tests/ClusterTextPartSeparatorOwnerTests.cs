using System.Reflection;
using Dashboard.Cluster;
using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="ClusterText" /> reads its part separator from the owner <c>HourlyCheckText.PartSeparator</c>
/// instead of keeping its own quoted literal, so the cluster lines never drift from the box lines.
/// The app declares <c>InternalsVisibleTo</c>, so the internal const is referenced directly; the private
/// const on <c>ClusterText</c> is pinned by reflection, the way <see cref="AvailabilityTextPartSeparatorOwnerTests" />
/// pins <c>AvailabilityText.PartSeparator</c>.
/// </summary>
public class ClusterTextPartSeparatorOwnerTests
{
    private static FieldInfo ClusterField =>
        typeof(ClusterText).GetField("PartSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    // ---------------------------------------------------------------- the alias

    /// <summary>
    /// The cluster line's private name is a const alias of the owner's value, not a second literal.
    /// </summary>
    [Fact]
    public void ClusterTextReadsTheBoxLineOwner()
    {
        Assert.True(ClusterField.IsLiteral, "ClusterText.PartSeparator is a compile-time const.");
        Assert.Equal(HourlyCheckText.PartSeparator, ClusterField.GetValue(null));
    }

    // ---------------------------------------------------------------- behavior pin

    /// <summary>
    /// A namespace summary line shaped like the fixture in <see cref="ClusterGroupsTests" />:
    /// <c>3 of 3 ready · 1 finished · 1 restart · CPU 53 m · memory 1.5 GiB</c>. Splitting on the owner's
    /// separator gives exactly five parts.
    /// </summary>
    [Fact]
    public void TheSummarySplitsOnTheOwnerSeparatorIntoTheExpectedParts()
    {
        var environments = new EnvironmentInfo[]
        {
            ClusterFixture.Environment("tdd", "cmdemo3-tdd"),
            ClusterFixture.Environment("uat", "cmdemo3-uat"),
            ClusterFixture.Environment("prod", "cmdemo3-prod", "prod"),
        };

        var groups = ClusterGroups.Of(ClusterFixture.SampleStatus, environments, ClusterFixture.Generated);
        var prod = Assert.Single(groups.Environments, g => g.Name == "cmdemo3-prod");

        var summary = ClusterText.Summary(prod);
        var parts = summary.Split(HourlyCheckText.PartSeparator);

        Assert.Equal(5, parts.Length);
        Assert.Equal("3 of 3 ready", parts[0]);
        Assert.Equal("1 finished", parts[1]);
        Assert.Equal("1 restart", parts[2]);
        Assert.Equal("CPU 53 m", parts[3]);
        Assert.Equal("memory 1.5 GiB", parts[4]);
    }

    /// <summary>
    /// A two-volume volume line: <c>data-db-0 8 GiB, Bound · logs 1 GiB</c>. Splitting on the owner's separator
    /// gives exactly two parts.
    /// </summary>
    [Fact]
    public void TheVolumesSplitOnTheOwnerSeparatorIntoTheExpectedParts()
    {
        var volumes = new ClusterVolume[]
        {
            ClusterFixture.Volume("data-db-0", 8589934592d, "Bound"),
            ClusterFixture.Volume("logs", 1073741824d, null),
        };

        var line = ClusterText.Volumes(volumes);
        var parts = line.Split(HourlyCheckText.PartSeparator);

        Assert.Equal(2, parts.Length);
        Assert.Equal("data-db-0 8 GiB, Bound", parts[0]);
        Assert.Equal("logs 1 GiB", parts[1]);
    }

    // ---------------------------------------------------------------- source guard

    /// <summary>
    /// <c>ClusterText.cs</c> names the owner and holds no quoted <c>" · "</c> literal.
    /// Doc comments use <c>·</c> inside <c>&lt;c&gt;</c> without quotes, so the guard checks the quoted form only.
    /// </summary>
    [Fact]
    public void ClusterTextNamesTheOwnerAndHoldsNoQuotedDotLiteral()
    {
        const string literal = "\" · \"";
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Cluster", "ClusterText.cs"));

        Assert.Contains("HourlyCheckText.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain(literal, source, StringComparison.Ordinal);
    }
}
