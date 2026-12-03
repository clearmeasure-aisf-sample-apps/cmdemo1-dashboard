using Dashboard.Health;
using Dashboard.Runtime;

namespace Dashboard.Tests;

/// <summary>
/// The tile, edge, and region states as enums (<see cref="TileState"/>, <see cref="EdgeState"/>, <see cref="RegionState"/>),
/// written as the words <c>js/runtime.js</c> draws by only at the JSON boundary (<see cref="RuntimeStateWords"/>).
/// </summary>
public sealed class RuntimeStatesTests
{
    [Theory]
    [InlineData(TileState.Healthy, "healthy")]
    [InlineData(TileState.Unhealthy, "unhealthy")]
    [InlineData(TileState.Unreachable, "unreachable")]
    [InlineData(TileState.Checking, "checking")]
    [InlineData(TileState.Neutral, "neutral")]
    public void ATileStateIsWrittenAsTheWordTheScriptDrawsBy(TileState state, string word) =>
        Assert.Equal(word, state.Word());

    [Theory]
    [InlineData(EdgeState.Active, "active", "Carries the traffic.")]
    [InlineData(EdgeState.Idle, "idle", "Idle: no traffic expected.")]
    [InlineData(EdgeState.Down, "down", "Down: its end is not healthy.")]
    [InlineData(EdgeState.Checking, "checking", "Being checked.")]
    [InlineData(EdgeState.Neutral, "neutral", "Not checked.")]
    public void AnEdgeStateIsWrittenAsItsWordAndSaidAsItsSentence(EdgeState state, string word, string sentence) =>
        Assert.Equal((word, sentence), (state.Word(), state.Sentence()));

    [Fact]
    public void TheWordsAreTheSameCalledAsStaticMethods()
    {
        Assert.Equal("unreachable", RuntimeStateWords.Word(TileState.Unreachable));
        Assert.Equal(RuntimeStateWords.Idle, RuntimeStateWords.Word(EdgeState.Idle));
        Assert.Equal("Down: its end is not healthy.", RuntimeStateWords.Sentence(EdgeState.Down));
    }

    [Theory]
    [InlineData(RegionState.Serving, "serving")]
    [InlineData(RegionState.Standby, "standby")]
    [InlineData(RegionState.Down, "down")]
    [InlineData(RegionState.Checking, "checking")]
    [InlineData(RegionState.Neutral, "neutral")]
    public void ARegionStateIsWrittenAsTheWordTheScriptDrawsBy(RegionState state, string word) =>
        Assert.Equal(word, state.Word());

    [Fact]
    public void EveryStateHasItsOwnWord()
    {
        Assert.Equal(Enum.GetValues<TileState>().Length, Enum.GetValues<TileState>().Select(state => state.Word()).Distinct().Count());
        Assert.Equal(Enum.GetValues<EdgeState>().Length, Enum.GetValues<EdgeState>().Select(state => state.Word()).Distinct().Count());
        Assert.Equal(Enum.GetValues<RegionState>().Length, Enum.GetValues<RegionState>().Select(state => state.Word()).Distinct().Count());
    }

    [Fact]
    public void AStateTheEnumDoesNotNameFailsLoud()
    {
        Assert.Equal("state", Assert.Throws<ArgumentOutOfRangeException>(() => ((TileState)99).Word()).ParamName);
        Assert.Equal("state", Assert.Throws<ArgumentOutOfRangeException>(() => ((EdgeState)99).Word()).ParamName);
        Assert.Equal("state", Assert.Throws<ArgumentOutOfRangeException>(() => ((EdgeState)99).Sentence()).ParamName);
        Assert.Equal("state", Assert.Throws<ArgumentOutOfRangeException>(() => ((RegionState)99).Word()).ParamName);
    }

    [Fact]
    public void TheBuildersStateWordsAreTheWordsOfTheTileStates()
    {
        Assert.Equal(RuntimeStateWords.Healthy, TileState.Healthy.Word());
        Assert.Equal(RuntimeStateWords.Unhealthy, TileState.Unhealthy.Word());
        Assert.Equal(RuntimeStateWords.Unreachable, TileState.Unreachable.Word());
        Assert.Equal(RuntimeStateWords.Checking, TileState.Checking.Word());
        Assert.Equal(RuntimeStateWords.Neutral, TileState.Neutral.Word());
    }

    [Fact]
    public void TheRegionStatesWordsMatchTheBuilderConstantsAndTheWordsOfTheSharedStates()
    {
        Assert.Equal(RuntimeStateWords.Serving, RegionState.Serving.Word());
        Assert.Equal(RuntimeStateWords.Standby, RegionState.Standby.Word());
        Assert.Equal(RuntimeStateWords.Down, RegionState.Down.Word());
        Assert.Equal(RuntimeStateWords.Checking, RegionState.Checking.Word());
        Assert.Equal(RuntimeStateWords.Neutral, RegionState.Neutral.Word());
    }

    [Theory]
    [InlineData(HealthState.Healthy, TileState.Healthy)]
    [InlineData(HealthState.Unhealthy, TileState.Unhealthy)]
    [InlineData(HealthState.Unreachable, TileState.Unreachable)]
    [InlineData(HealthState.Pending, TileState.Checking)]
    public void AHealthStateHasItsTileStateAndTheWordIsThatStatesWord(HealthState health, TileState tile)
    {
        Assert.Equal(tile, RuntimeStateMapping.TileStateOf(health));
        Assert.Equal(tile.Word(), RuntimeStateMapping.StateOf(health));
    }

    [Theory]
    [InlineData(ContainerAppState.Probing, TileState.Checking)]
    [InlineData(ContainerAppState.Waking, TileState.Checking)]
    [InlineData(ContainerAppState.Healthy, TileState.Healthy)]
    [InlineData(ContainerAppState.Responding, TileState.Healthy)]
    [InlineData(ContainerAppState.Unhealthy, TileState.Unhealthy)]
    [InlineData(ContainerAppState.NotResponding, TileState.Unreachable)]
    public void AContainerAppsProbeHasItsTileStateAndTheWordIsThatStatesWord(ContainerAppState probe, TileState tile)
    {
        Assert.Equal(tile, RuntimeStateMapping.TileStateOf(probe));
        Assert.Equal(tile.Word(), RuntimeStateMapping.StateOf(probe));
    }

    [Fact]
    public void EveryHealthAndProbeStateHasATileStateAndAnUnnamedOneFailsLoud()
    {
        Assert.All(Enum.GetValues<HealthState>(), state => Assert.True(Enum.IsDefined(RuntimeStateMapping.TileStateOf(state))));
        Assert.All(Enum.GetValues<ContainerAppState>(), state => Assert.True(Enum.IsDefined(RuntimeStateMapping.TileStateOf(state))));
        Assert.Throws<ArgumentOutOfRangeException>(() => RuntimeStateMapping.TileStateOf((HealthState)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => RuntimeStateMapping.TileStateOf((ContainerAppState)99));
    }

    // ---------------------------------------------------------------- StateOf word pins (moved from RuntimePayloadHelperTests)

    /// <summary>
    /// Each current state of a container app's probe, pinned to the word <see cref="RuntimeStateMapping.StateOf(ContainerAppState)"/>
    /// gives it: Healthy and Responding give healthy, Unhealthy gives unhealthy, NotResponding gives unreachable, and
    /// the other states give checking.
    /// </summary>
    [Theory]
    [InlineData(ContainerAppState.Probing, "checking")]
    [InlineData(ContainerAppState.Waking, "checking")]
    [InlineData(ContainerAppState.Healthy, "healthy")]
    [InlineData(ContainerAppState.Responding, "healthy")]
    [InlineData(ContainerAppState.Unhealthy, "unhealthy")]
    [InlineData(ContainerAppState.NotResponding, "unreachable")]
    public void TheWordOfEachStateOfAContainerAppIsPinned(ContainerAppState state, string word) =>
        Assert.Equal(word, RuntimeStateMapping.StateOf(state));

    /// <summary>
    /// The word each state of a container app's probe carries, one row per state, walked over the enum so a new
    /// state is pinned the day it is added; the words are the tiles' own, so a state the payload does not know of
    /// fails the build.
    /// </summary>
    [Theory]
    [MemberData(nameof(StatesOfContainerApps))]
    public void EveryStateOfAContainerAppHasAWordOfItsOwn(ContainerAppState state, string word) =>
        Assert.Equal(word, RuntimeStateMapping.StateOf(state));

    public static IEnumerable<object[]> StatesOfContainerApps()
    {
        foreach (var state in Enum.GetValues<ContainerAppState>())
        {
            yield return state switch
            {
                ContainerAppState.Probing => [state, "checking"],
                ContainerAppState.Waking => [state, "checking"],
                ContainerAppState.Healthy => [state, "healthy"],
                ContainerAppState.Responding => [state, "healthy"],
                ContainerAppState.Unhealthy => [state, "unhealthy"],
                ContainerAppState.NotResponding => [state, "unreachable"],
                _ => throw new ArgumentOutOfRangeException(nameof(state), state, null),
            };
        }
    }

    /// <summary>
    /// Each current state of a health check, pinned to the word <see cref="RuntimeStateMapping.StateOf(HealthState)"/>
    /// gives it: Healthy gives healthy, Unhealthy gives unhealthy, Unreachable gives unreachable, and Pending
    /// gives checking.
    /// </summary>
    [Theory]
    [InlineData(HealthState.Pending, "checking")]
    [InlineData(HealthState.Healthy, "healthy")]
    [InlineData(HealthState.Unhealthy, "unhealthy")]
    [InlineData(HealthState.Unreachable, "unreachable")]
    public void TheWordOfEachHealthStateIsPinned(HealthState state, string word) =>
        Assert.Equal(word, RuntimeStateMapping.StateOf(state));
}
