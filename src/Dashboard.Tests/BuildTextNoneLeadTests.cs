using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The build card's zero-CRAP lead word - <c>NoneLead</c> in <see cref="BuildText" /> - reads the one owner
/// <c>NoneCounted</c> in <see cref="AvailabilityText" />, so the two words cannot drift apart. These tests render
/// the build card for a <see cref="CrapFacts" /> with <c>OverThreshold = 0</c>, both with and without a threshold,
/// and assert that the text starts with the <c>NoneCounted</c> value (read by reflection, the way
/// <see cref="NoneCountedWordTests.NoneCounted()" /> does, since the app declares no <c>InternalsVisibleTo</c>)
/// followed by <c> over</c>.
/// </summary>
public class BuildTextNoneLeadTests
{
    /// <summary>The <c>NoneCounted</c> constant, reached by reflection under its own name.</summary>
    private static string NoneCounted()
    {
        var field = typeof(AvailabilityText).GetField("NoneCounted", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral);
        Assert.True(field.IsAssembly, "NoneCounted is internal, so the build card's word can read it.");
        Assert.Null(typeof(AvailabilityText).GetField("NoneCounted", BindingFlags.Public | BindingFlags.Static));
        return (string)field.GetRawConstantValue()!;
    }

    /// <summary>
    /// With a threshold and no worst score, the rendered CRAP text for zero methods over starts with
    /// <c>NoneCounted</c> followed by <c> over</c>: <c>none over 30</c>.
    /// </summary>
    [Fact]
    public void CrapOverWithZeroOverThresholdSaysNoneCountedThenOverWithThreshold()
    {
        var word = NoneCounted();
        var text = BuildText.Crap(new CrapFacts(null, 30, 0));

        Assert.StartsWith($"{word} over", text);
    }

    /// <summary>
    /// Without a threshold and no worst score, the rendered CRAP text for zero methods over starts with
    /// <c>NoneCounted</c> followed by <c> over</c>: <c>none over the threshold</c>.
    /// </summary>
    [Fact]
    public void CrapOverWithZeroOverThresholdSaysNoneCountedThenOverWithoutThreshold()
    {
        var word = NoneCounted();
        var text = BuildText.Crap(new CrapFacts(null, null, 0));

        Assert.StartsWith($"{word} over", text);
    }
}
