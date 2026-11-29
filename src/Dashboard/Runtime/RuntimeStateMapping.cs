using Dashboard.Health;

namespace Dashboard.Runtime;

/// <summary>
/// The maps of a health state and a container app's probe onto the tile state, and the word of a check's entry:
/// moved out of <see cref="RuntimePayloadBuilder"/> unchanged. The state words themselves live on
/// <see cref="RuntimeStateWords"/>, the single owner of the JSON-boundary vocabulary. One arm per
/// state so a new state fails the build.
/// </summary>
public static class RuntimeStateMapping
{
    /// <summary>The state word of a health state, as the payload carries it, one arm per state so a new state fails the build.</summary>
    public static string StateOf(HealthState state) => TileStateOf(state).Word();

    /// <summary>The tile state of a health state, one arm per state so a new state fails the build.</summary>
    public static TileState TileStateOf(HealthState state) => state switch
    {
        HealthState.Healthy => TileState.Healthy,
        HealthState.Unhealthy => TileState.Unhealthy,
        HealthState.Unreachable => TileState.Unreachable,
        HealthState.Pending => TileState.Checking,
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, null),
    };

    /// <summary>The state word of a container app's probe, one arm per state so a new state fails the build: the
    /// colours of the other states, none of its own.</summary>
    public static string StateOf(ContainerAppState state) => TileStateOf(state).Word();

    /// <summary>The tile state of a container app's probe, one arm per state so a new state fails the build.</summary>
    public static TileState TileStateOf(ContainerAppState state) => state switch
    {
        ContainerAppState.Probing => TileState.Checking,
        ContainerAppState.Waking => TileState.Checking,
        ContainerAppState.Healthy => TileState.Healthy,
        ContainerAppState.Responding => TileState.Healthy,
        ContainerAppState.Unhealthy => TileState.Unhealthy,
        ContainerAppState.NotResponding => TileState.Unreachable,
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, null),
    };

    /// <summary>The state word of a mark, as the payload carries it: the check-mark words of <see cref="RuntimeStateWords"/> (<see cref="RuntimeStateWords.Healthy"/>, <see cref="RuntimeStateWords.Degraded"/>, <see cref="RuntimeStateWords.Failed"/>, <see cref="RuntimeStateWords.Unknown"/>).</summary>
    public static string MarkOf(CheckState state) => state switch
    {
        CheckState.Healthy => RuntimeStateWords.Healthy,
        CheckState.Degraded => RuntimeStateWords.Degraded,
        CheckState.Unhealthy => RuntimeStateWords.Failed,
        _ => RuntimeStateWords.Unknown,
    };
}
