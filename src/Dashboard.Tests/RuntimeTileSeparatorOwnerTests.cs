using Dashboard.Health;
using Dashboard.Runtime;

namespace Dashboard.Tests;

/// <summary>
/// The one owner of the runtime box's line separator: <c>HourlyCheckText.PartSeparator</c> (the middle dot
/// <c> · </c> that joins the parts of a runtime box's lines). <see cref="RuntimePayloadBuilder.PartSeparator" /> keeps
/// the name the four tile call sites use, but its value is now the one <see cref="HourlyCheckText.PartSeparator" />
/// holds, the way <c>ContainerAppAnswer</c> and <c>ResourceHealthText</c> read the owner instead of keeping a second
/// copy of the dot (#2578). <c>Dashboard</c> declares <c>InternalsVisibleTo Dashboard.Tests</c>, so both internal
/// consts are referenced directly; a source guard then pins that the builder file holds no quoted copy of the dot.
/// </summary>
public class RuntimeTileSeparatorOwnerTests
{
    /// <summary>
    /// The tile line's name is a compile-time const whose value equals the owner's, so a tile line and the box's other
    /// lines never drift apart.
    /// </summary>
    [Fact]
    public void TheTileLineReadsTheOwner()
    {
        Assert.Equal(HourlyCheckText.PartSeparator, RuntimePayloadBuilder.PartSeparator);
        Assert.Equal(" · ", RuntimePayloadBuilder.PartSeparator);
    }

    /// <summary>
    /// <c>src/Dashboard/Runtime/RuntimePayloadBuilder.cs</c> names the owner and holds no quoted <c>" · "</c> literal,
    /// so the quoted dot stays in <c>ContainerAppReports.cs</c> alone (the owner is pinned by
    /// <see cref="BoxLineSeparatorTests.TheOwnerHoldsTheMiddleDotConst" />).
    /// </summary>
    [Fact]
    public void TheBuilderFileNamesTheOwnerAndHoldsNoQuotedCopyOfTheDot()
    {
        const string literal = "\" · \"";
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Runtime", "RuntimePayloadBuilder.cs"));

        Assert.DoesNotContain(literal, source, StringComparison.Ordinal);
        Assert.Contains("HourlyCheckText.PartSeparator", source, StringComparison.Ordinal);
    }
}
