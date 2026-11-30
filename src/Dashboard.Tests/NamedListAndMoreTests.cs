namespace Dashboard.Tests;

/// <summary>
/// <see cref="NamedList.AndMore(int, int, string)"/> is the one place that says the tail after the first few
/// names of a list: the list's separator, then <c>and</c>, then <c>N more</c>; empty when none is left.
/// <see cref="FreezeText.Sentence"/> and <see cref="ClusterAssessment.Named"/> both read it (#3055).
/// </summary>
public class NamedListAndMoreTests
{
    [Fact]
    public void AndMoreOfThreeOfThreeIsEmpty() =>
        Assert.Equal(string.Empty, NamedList.AndMore(3, 3, ", "));

    [Fact]
    public void AndMoreOfZeroOfOneIsEmpty() =>
        Assert.Equal(string.Empty, NamedList.AndMore(0, 1, ", "));

    [Fact]
    public void AndMoreOfTwoOfOneWithCommaSeparator() =>
        Assert.Equal(", and 1 more", NamedList.AndMore(2, 1, ", "));

    [Fact]
    public void AndMoreOfFiveOfThreeWithSemicolonSeparator() =>
        Assert.Equal("; and 2 more", NamedList.AndMore(5, 3, "; "));

    [Fact]
    public void ANegativeMostThrowsArgumentOutOfRangeException() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => NamedList.AndMore(1, -1, ", "));

    [Fact]
    public void ANullSeparatorThrowsArgumentNullException() =>
        Assert.Throws<ArgumentNullException>(() => NamedList.AndMore(3, 1, null!));

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    public void FreezeTextSentenceEndsWithAndMoreOfTheCount(int count)
    {
        var freeze = new DeploymentFreeze("prod weekend", new DateTimeOffset(2026, 10, 9, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 10, 12, 0, 0, 0, TimeSpan.Zero), true, ["prod"], ["demo-ui"]);
        var now = new DateTimeOffset(2026, 10, 9, 12, 0, 0, TimeSpan.Zero);
        var sentence = FreezeText.Sentence(freeze, count, now, TimeZoneInfo.Utc);
        var expected = NamedList.AndMore(count, 1, ", ");
        if (expected.Length == 0)
        {
            Assert.DoesNotContain(", and", sentence);
        }
        else
        {
            Assert.EndsWith(expected, sentence);
        }
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void ClusterAssessmentNamedEndsWithAndMoreOfTheCount(int count)
    {
        var items = Enumerable.Range(0, count).Select(i => $"item{i}").ToList();
        var result = ClusterAssessment.Named(items);
        var expected = NamedList.AndMore(count, ClusterAssessment.NamedProblems, "; ");
        Assert.EndsWith(expected, result);
    }
}
