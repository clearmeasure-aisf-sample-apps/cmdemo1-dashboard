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
    public void TheMarkOfANamedStateIsTheLiteralWordTheScriptDrawsBy(CheckState state, string word) =>
        Assert.Equal(word, RuntimeStateMapping.MarkOf(state));

    /// <summary>
    /// The word a mark of a detailed health check carries, pinned per state: the pin that used to live next to the
    /// payload helpers, now owned here next to <see cref="RuntimeStateMapping.MarkOf"/>.
    /// </summary>
    [Theory]
    [InlineData(CheckState.Healthy, "healthy")]
    [InlineData(CheckState.Degraded, "degraded")]
    [InlineData(CheckState.Unhealthy, "failed")]
    [InlineData(CheckState.Unknown, "unknown")]
    public void AMarkCarriesTheWordOfItsState(CheckState state, string word) =>
        Assert.Equal(word, RuntimeStateMapping.MarkOf(state));

    /// <summary>Every state of a check yields a mark word of its own, in order, so a word that drifts is seen once, here.</summary>
    [Fact]
    public void EveryStateOfACheckHasAWordOfItsOwn() =>
        Assert.Equal(
            ["degraded", "failed", "healthy", "unknown"],
            Enum.GetValues<CheckState>().Select(RuntimeStateMapping.MarkOf).Order(StringComparer.Ordinal));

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
