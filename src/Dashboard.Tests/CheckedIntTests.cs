namespace Dashboard.Tests;

/// <summary>
/// <see cref="CheckedInt" /> is the running count <see cref="PodTally" /> keeps its restarts in: it adds each addend,
/// latches the overflow the moment the count goes past an <see cref="int" />, and throws when it is read after the
/// latch, the way a checked <c>Sum</c> does. <see cref="PodTallyTests" /> pins it through the tally; here its two
/// members are pinned on their own - the ordered adds, the two ends of the count staying themselves, the exact
/// message of the throw, and a later addend that cannot un-latch the overflow.
/// </summary>
public sealed class CheckedIntTests
{
    [Fact]
    public void TheEmptyCountIsZero()
    {
        Assert.Equal(0, new CheckedInt().Value);
    }

    [Fact]
    public void AddendsAreAddedInOrderAndALaterAddendCannotUnLatch()
    {
        var count = new CheckedInt();
        count = count.Add(3);
        count = count.Add(4);
        count = count.Add(-2);
        Assert.Equal(5, count.Value);

        count = count.Add(int.MaxValue);
        count = count.Add(1);
        count = count.Add(-5);

        Assert.Throws<OverflowException>(() => count.Value);
    }

    [Fact]
    public void ACountAtEitherEndOfTheCountStaysItself()
    {
        var top = new CheckedInt();
        top = top.Add(int.MaxValue);
        Assert.Equal(int.MaxValue, top.Value);

        var bottom = new CheckedInt();
        bottom = bottom.Add(int.MinValue);
        Assert.Equal(int.MinValue, bottom.Value);
    }

    [Fact]
    public void ACountPastEitherEndThrowsOnReadWithTheCheckedSumsMessage()
    {
        var overTop = new CheckedInt();
        overTop = overTop.Add(int.MaxValue);
        overTop = overTop.Add(1);

        var overBottom = new CheckedInt();
        overBottom = overBottom.Add(int.MinValue);
        overBottom = overBottom.Add(-1);

        var exception = Assert.Throws<OverflowException>(() => overTop.Value);
        Assert.Equal("The restarts of the rows add up to more than an int holds.", exception.Message);
        Assert.Throws<OverflowException>(() => overBottom.Value);
    }
}
