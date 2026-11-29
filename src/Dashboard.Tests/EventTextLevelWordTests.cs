using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// The four tooltip words <see cref="EventText.LevelWord" /> hands out are named consts in that class; these tests
/// pin the invariants the const names promise: an undefined level says the same word as <see cref="EventLevel.Info" />,
/// and no two of the four words (or the page's own word) collide.
/// </summary>
public class EventTextLevelWordTests
{
    /// <summary>A level no detector hands out says the information word, the same word <see cref="EventLevel.Info" /> says.</summary>
    [Fact]
    public void AnUndefinedLevelSaysTheSameWordAsInfo() =>
        Assert.Equal(EventText.LevelWord(EventLevel.Info), EventText.LevelWord((EventLevel)999));

    /// <summary>The four tooltip words are distinct from each other and from the page word <c>page</c>.</summary>
    [Fact]
    public void TheFourTooltipWordsAreDistinctFromEachOtherAndFromThePageWord()
    {
        string[] words =
        [
            EventText.LevelWord(EventLevel.Good),
            EventText.LevelWord(EventLevel.Warning),
            EventText.LevelWord(EventLevel.Problem),
            EventText.LevelWord(EventLevel.Info),
        ];

        Assert.Equal(4, words.Distinct().Count());
        Assert.DoesNotContain("page", words);
    }
}
