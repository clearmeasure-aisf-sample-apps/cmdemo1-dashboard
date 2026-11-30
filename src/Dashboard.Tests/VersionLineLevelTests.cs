using Dashboard.Components;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="Dashboard.Components.VersionLine.Level" /> maps a <see cref="VersionState" /> to the
/// <see cref="RuntimeLineTone" /> word the page draws the version line with. The mapping must stay in lockstep:
/// <c>InSync</c> → <see cref="RuntimeLineTone.InSync" />, <c>Differs</c> → <see cref="RuntimeLineTone.Differs" />,
/// everything else → <see cref="RuntimeLineTone.Unknown" />. The source guard pins that <c>VersionLine.razor</c>
/// reads the named consts and holds no quoted tone literal, so the two copies can never drift apart.
/// </summary>
public class VersionLineLevelTests
{
    /// <summary>
    /// Every <see cref="VersionState" /> value maps to the matching <see cref="RuntimeLineTone" /> const:
    /// <c>InSync</c> to <see cref="RuntimeLineTone.InSync" />, <c>Differs</c> to
    /// <see cref="RuntimeLineTone.Differs" />, and every other member (including any future value) to
    /// <see cref="RuntimeLineTone.Unknown" />.
    /// </summary>
    [Theory]
    [InlineData(VersionState.InSync)]
    [InlineData(VersionState.Differs)]
    [InlineData(VersionState.Pending)]
    [InlineData(VersionState.PinnedUnknown)]
    [InlineData(VersionState.NotDeployed)]
    [InlineData(VersionState.NodesUnknown)]
    public void LevelReturnsTheMatchingRuntimeLineToneConst(VersionState state)
    {
        var expected = state switch
        {
            VersionState.InSync => RuntimeLineTone.InSync,
            VersionState.Differs => RuntimeLineTone.Differs,
            _ => RuntimeLineTone.Unknown
        };

        Assert.Equal(expected, VersionLine.Level(state));
    }

    /// <summary>
    /// The rendered CSS class names are byte-for-byte the same as before the refactor:
    /// <c>Level(InSync) == "insync"</c>, <c>Level(Differs) == "differs"</c>, everything else <c>"unknown"</c>.
    /// </summary>
    [Fact]
    public void LevelWordsMatchTheCssClassNames()
    {
        Assert.Equal("insync", VersionLine.Level(VersionState.InSync));
        Assert.Equal("differs", VersionLine.Level(VersionState.Differs));
        Assert.Equal("unknown", VersionLine.Level(VersionState.Pending));
        Assert.Equal("unknown", VersionLine.Level(VersionState.PinnedUnknown));
        Assert.Equal("unknown", VersionLine.Level(VersionState.NotDeployed));
        Assert.Equal("unknown", VersionLine.Level(VersionState.NodesUnknown));
    }

    /// <summary>
    /// <c>VersionLine.razor</c> reads the <c>RuntimeLineTone.</c> consts and holds no quoted
    /// <c>"insync"</c>, <c>"differs"</c> or <c>"unknown"</c> literal, so the vocabulary cannot drift
    /// from its named owner.
    /// </summary>
    [Fact]
    public void VersionLineRazorNamesRuntimeLineToneAndHoldsNoQuotedToneLiteral()
    {
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Components", "VersionLine.razor"));

        Assert.Contains("RuntimeLineTone.", source, StringComparison.Ordinal);
        Assert.DoesNotMatch("\"(insync|differs|unknown)\"", source);
    }
}
