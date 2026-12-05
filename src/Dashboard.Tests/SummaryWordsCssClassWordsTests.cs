namespace Dashboard.Tests;

/// <summary>
/// The CSS class word <see cref="SummaryWords.CssClass" /> gives each <see cref="SummaryLevel" />, read from counts a
/// viewer would recognise. The words are a markup contract (<c>summary--&lt;word&gt;</c>), so naming them as consts
/// must never change what the page carries.
/// </summary>
public class SummaryWordsCssClassWordsTests
{
    /// <summary>No nodes is <c>empty</c>, checks still running is <c>pending</c>, every node healthy is
    /// <c>allhealthy</c>, and a node not healthy is <c>problems</c>.</summary>
    [Theory]
    [InlineData(0, 0, 0, "empty")]
    [InlineData(3, 1, 2, "pending")]
    [InlineData(7, 7, 0, "allhealthy")]
    [InlineData(7, 5, 0, "problems")]
    public void EachLevelKeepsItsClassWord(int total, int healthy, int pending, string expected) =>
        Assert.Equal(expected, SummaryWords.CssClass(HealthSummary.Of(total, healthy, pending)));
}
