using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// The words a detailed health check's entry carries as a mark (<see cref="RuntimeStateMapping.MarkOf"/>): the four
/// mark words are named once (the consts of <see cref="RuntimeStateWords"/>) and the mark of each state is that word.
/// </summary>
public sealed class RuntimeCheckMarkWordsTests
{
    [Theory]
    [InlineData(CheckState.Healthy, "healthy")]
    [InlineData(CheckState.Degraded, "degraded")]
    [InlineData(CheckState.Unhealthy, "failed")]
    [InlineData(CheckState.Unknown, "unknown")]
    public void TheMarkOfANamedStateIsTheLiteralWordTheScriptDrawsBy(CheckState state, string word) =>
        Assert.Equal(word, RuntimeStateMapping.MarkOf(state));

    [Fact]
    public void TheMarkOfAnOutOfRangeStateIsTheNamedConstUnknown() =>
        Assert.Equal(RuntimeStateWords.Unknown, RuntimeStateMapping.MarkOf((CheckState)999));

    private static readonly string[] AllMarkWords = { "degraded", "failed", "healthy", "unknown" };

    [Fact]
    public void EveryStateOfACheckHasAWordOfItsOwn()
    {
        Assert.Equal(
            AllMarkWords,
            Enum.GetValues<CheckState>().Select(RuntimeStateMapping.MarkOf).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void AFailedCheckIsMarkedFailedAndNotWithTheWordUnhealthy()
    {
        var mark = RuntimeStateMapping.MarkOf(CheckState.Unhealthy);

        Assert.Equal(RuntimeStateWords.Failed, mark);
        Assert.Equal("failed", mark);
        Assert.NotEqual(RuntimeStateWords.Unhealthy, mark);
    }

    [Fact]
    public void TheMarkWordConstsAreTheLiteralsTheMarkOfARespectiveStateReturns()
    {
        Assert.Equal(RuntimeStateWords.Healthy, RuntimeStateMapping.MarkOf(CheckState.Healthy));
        Assert.Equal(RuntimeStateWords.Degraded, RuntimeStateMapping.MarkOf(CheckState.Degraded));
        Assert.Equal(RuntimeStateWords.Failed, RuntimeStateMapping.MarkOf(CheckState.Unhealthy));
        Assert.Equal(RuntimeStateWords.Unknown, RuntimeStateMapping.MarkOf(CheckState.Unknown));
    }

    [Fact]
    public void TheFourMarkWordsAreDistinct()
    {
        var words = new[]
        {
            RuntimeStateMapping.MarkOf(CheckState.Healthy),
            RuntimeStateMapping.MarkOf(CheckState.Degraded),
            RuntimeStateMapping.MarkOf(CheckState.Unhealthy),
            RuntimeStateMapping.MarkOf((CheckState)999),
        };
        Assert.Equal(words.Length, words.Distinct().Count());
    }
}
