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
    public void TheMarkOfAnOutOfRangeStateIsTheLiteralWordUnknown() =>
        Assert.Equal("unknown", RuntimeStateMapping.MarkOf((CheckState)999));

    [Theory]
    [InlineData(CheckState.Healthy)]
    [InlineData(CheckState.Degraded)]
    [InlineData(CheckState.Unhealthy)]
    public void TheMarkOfANamedStateIsThatStatesNamedConst(CheckState state)
    {
        var named = state switch
        {
            CheckState.Healthy => RuntimeStateWords.Healthy,
            CheckState.Degraded => RuntimeStateWords.Degraded,
            CheckState.Unhealthy => RuntimeStateWords.Failed,
            _ => throw new ArgumentOutOfRangeException(nameof(state)),
        };
        Assert.Equal(named, RuntimeStateMapping.MarkOf(state));
    }

    [Fact]
    public void TheMarkOfAnOutOfRangeStateIsTheNamedConstUnknown() =>
        Assert.Equal(RuntimeStateWords.Unknown, RuntimeStateMapping.MarkOf((CheckState)999));

    private static readonly string[] AllMarkWords = { "degraded", "failed", "healthy", "unknown" };

    [Fact]
    public void EveryStateOfACheckHasAWordOfItsOwn()
    {
        Assert.Equal(
            AllMarkWords,
            Enum.GetValues<CheckState>().OrderBy(state => RuntimeStateMapping.MarkOf(state)).Select(RuntimeStateMapping.MarkOf).ToArray());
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
