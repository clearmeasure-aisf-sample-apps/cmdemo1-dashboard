using System.Reflection;
using Dashboard.Health;
using Dashboard.Runtime;

namespace Dashboard.Tests;

/// <summary>
/// The one owner of the runtime box's line separator, <c>HourlyCheckText.PartSeparator</c> (<see cref="BoxLineSeparatorTests" />),
/// is read by the tile line's own name: <c>RuntimePayloadBuilder.PartSeparator</c> (the middle dot <c> · </c> that joins
/// the parts of one tile line, and of the hourly-result text it hands to <see cref="HistoryText.ResultFacts" />). The value
/// is the one the owner holds, the way <c>WorkCostText.PartSeparator</c> reads <c>Work.WorkMeasureText.PartSeparator</c>
/// (<see cref="CostPartSeparatorOwnerTests" />). <c>Dashboard</c> declares <c>InternalsVisibleTo Dashboard.Tests</c>, so
/// both names are referenced directly, and a source guard asserts the builder's file holds no second quoted copy of the dot.
/// </summary>
public class RuntimeTilePartSeparatorOwnerTests
{
    private static FieldInfo OwnerField =>
        typeof(HourlyCheckText).GetField("PartSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static FieldInfo BuilderField =>
        typeof(RuntimePayloadBuilder).GetField("PartSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>The tile line's name and the owner are both compile-time consts, and the tile name reads the owner's value.</summary>
    [Fact]
    public void TheTileLineReadsTheOwner()
    {
        Assert.True(OwnerField.IsLiteral, "HourlyCheckText.PartSeparator is a compile-time const.");
        Assert.True(BuilderField.IsLiteral, "RuntimePayloadBuilder.PartSeparator is a compile-time const.");
        Assert.Equal(HourlyCheckText.PartSeparator, RuntimePayloadBuilder.PartSeparator);
    }

    /// <summary>
    /// <c>src/Dashboard/Runtime/RuntimePayloadBuilder.cs</c> holds no quoted <c>" · "</c> literal and names the owner
    /// instead, so the quoted dot stays in <c>ContainerAppReports.cs</c> alone (the owner is pinned by
    /// <see cref="BoxLineSeparatorTests"/>).
    /// </summary>
    [Fact]
    public void TheBuilderFileHoldsNoQuotedCopyOfTheDot()
    {
        const string literal = "\" · \"";
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Runtime", "RuntimePayloadBuilder.cs"));

        Assert.DoesNotContain(literal, source, StringComparison.Ordinal);
        Assert.Contains("HourlyCheckText.PartSeparator", source, StringComparison.Ordinal);
    }
}
