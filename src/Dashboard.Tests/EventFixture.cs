namespace Dashboard.Tests;

/// <summary>
/// The events-side sibling of <see cref="ClusterFixture" />: the one moment the event vocabulary's edge tests stand
/// on, and the <see cref="DashboardEvent" /> they build, so no test asks a clock what time it is or spells the six
/// parts of an event out by position.
/// </summary>
internal static class EventFixture
{
    /// <summary>The moment every event here is observed at, on the meridian.</summary>
    public static readonly DateTimeOffset Now = new(2026, 11, 19, 12, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// An event at <see cref="Now" /> of the kind and the level it is told, every part said by name: no environment,
    /// no node and a text of no letters, so a kind or a level is the only thing it brings.
    /// </summary>
    public static DashboardEvent Event(EventKind kind = EventKind.Health, EventLevel level = EventLevel.Info) =>
        new(At: Now, Kind: kind, Level: level, Environment: null, Node: null, Text: string.Empty);
}
