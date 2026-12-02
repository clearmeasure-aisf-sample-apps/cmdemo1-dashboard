using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="TimeText" /> keeps every word it puts on the page in a named const beside its
/// siblings; the word for a moment within a minute of the clock (or ahead of it) is <c>JustNowWord</c>, private
/// beside <c>AgoSuffix</c>, the one home of the phrase the page reads. The const is private and the app declares
/// no <c>InternalsVisibleTo</c>, so its text is pinned by reflection under its own name (as
/// <see cref="DeploymentStateWordsTests" /> does for the state words); <see cref="TimeText.Ago" />
/// is pinned through the public method, which is the only reader.
/// </summary>
public class TimeTextJustNowWordTests
{
    /// <summary>The text of <c>JustNowWord</c> on <see cref="TimeText" />, reached by reflection under its own name.</summary>
    private static string JustNowWordOf()
    {
        var field = typeof(TimeText).GetField("JustNowWord", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, "JustNowWord is a const.");
        Assert.True(field.IsPrivate, "JustNowWord is private, so Ago is the only reader.");
        Assert.Null(typeof(TimeText).GetField("JustNowWord", BindingFlags.Public | BindingFlags.Static));
        return (string)field.GetRawConstantValue()!;
    }

    /// <summary>The const is the phrase the page reads, pinned as a literal so a retyped word cannot slip in.</summary>
    [Fact]
    public void JustNowWordIsThePhraseThePageReads()
    {
        Assert.Equal("just now", JustNowWordOf());
    }

    /// <summary>A moment under a minute old, the same instant, or ahead of the clock is said as the const's word.</summary>
    [Theory]
    [InlineData(-30)]
    [InlineData(0)]
    [InlineData(5)]
    public void AMomentWithinTheMinuteIsSaidAsJustNowWord(int secondsOffsetFromNow)
    {
        var now = DateTimeOffset.UtcNow;
        var then = now.AddSeconds(secondsOffsetFromNow);

        Assert.Equal(JustNowWordOf(), TimeText.Ago(then, now));
    }

    /// <summary>A moment a full minute old is no longer said as the word: the boundary rolls up to <c>1 min ago</c>.</summary>
    [Fact]
    public void AFullMinuteOldIsNotSaidAsJustNowWord()
    {
        var now = DateTimeOffset.UtcNow;

        Assert.NotEqual(JustNowWordOf(), TimeText.Ago(now.AddMinutes(-1), now));
    }
}
