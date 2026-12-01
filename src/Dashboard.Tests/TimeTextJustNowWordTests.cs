using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The word <see cref="TimeText.Ago" /> says for a moment within a minute of the clock (or ahead of it) is named
/// once on <see cref="TimeText" /> as the private const <c>JustNowWord</c>, beside <c>AgoSuffix</c>, so the class's
/// own rule - one home for each word it puts on the page - holds for this word too. The const is private and the
/// app declares no <c>InternalsVisibleTo</c>, so its text is pinned by reflection under its own name, as
/// <see cref="DeploymentStateWordsTests" /> pins the state words.
/// </summary>
public class TimeTextJustNowWordTests
{
    /// <summary>A fixed moment of the clock the moments below stand against, in UTC.</summary>
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    /// <summary>The text of one private const of <see cref="TimeText" />, reached by reflection under its own name.</summary>
    private static string ConstOf(string name)
    {
        var field = typeof(TimeText).GetField(name, BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, $"{name} is a const.");
        Assert.True(field.IsPrivate, $"{name} is private, so Ago is the only reader.");
        Assert.Null(typeof(TimeText).GetField(name, BindingFlags.Public | BindingFlags.Static));
        return (string)field.GetRawConstantValue()!;
    }

    /// <summary>
    /// <c>JustNowWord</c> is the text the page says for a fresh moment, and is a private literal: the other words
    /// of the class are internal or public, the just-now word is the phrase <see cref="TimeText.Ago" /> alone says.
    /// </summary>
    [Fact]
    public void JustNowWordIsTheTextOfTheFreshMoment()
    {
        Assert.Equal("just now", ConstOf("JustNowWord"));
    }

    /// <summary>
    /// <see cref="TimeText.Ago" /> says the const's word for a moment within a minute of the clock - including the
    /// exact moment and a moment ahead of it, where the difference is negative - and the threshold beside the
    /// field is the one the phrase hangs on.
    /// </summary>
    [Theory]
    [InlineData(-30)]
    [InlineData(0)]
    [InlineData(5)]
    public void AgoSaysJustNowWordForAMomentWithinAMinute(int secondsFromNow)
    {
        Assert.Equal(ConstOf("JustNowWord"), TimeText.Ago(Now.AddSeconds(secondsFromNow), Now));
    }

    /// <summary>
    /// The boundary: one minute old to the second it stops being the just-now word and becomes a length with the
    /// ago suffix.
    /// </summary>
    [Fact]
    public void AgoSaysALengthOneMinuteOld()
    {
        Assert.NotEqual(ConstOf("JustNowWord"), TimeText.Ago(Now.AddMinutes(-1), Now));
        Assert.Equal("1 min ago", TimeText.Ago(Now.AddMinutes(-1), Now));
    }
}
