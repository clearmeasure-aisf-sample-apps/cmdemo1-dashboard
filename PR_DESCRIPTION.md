# Shared wait-choreography helper for SignallingTimeProvider timeout tests

## What this does

Adds one small instance method to `SignallingTimeProvider` and converts the test sites that repeat the same two-step timeout choreography inline.

## The helper

**`src/Dashboard.Tests/TestSupport.cs`** — `SignallingTimeProvider` gains:

```csharp
/// <summary>Waits until a timer was created and then advances the clock by <paramref name="by" />.</summary>
public async Task AwaitTimerAndAdvance(TimeSpan by)
{
    await TimerCreatedAsync();
    Advance(by);
}
```

It is exactly `await TimerCreatedAsync(); Advance(by);` — wait for the code under test to start its timer, then advance the fake clock by a named span. It does not start any work: the caller starts the probe/read first, as before, and the same provider, the same wait span, and the same assertions are kept at every converted site.

## Converted sites (each: the inline `TimerCreatedAsync()` + `Advance(…)` pair becomes `AwaitTimerAndAdvance(…)`; nothing else in the test changes)

- `ClusterMonitorTests.cs`
- `ClusterReaderEdgeCaseTests.cs` (two sites: the 3 s and the 1.5 s timeouts)
- `ContainerAppProbeTests.cs`
- `HealthDetailTests.cs`
- `NodeProberLatencyTests.cs`
- `NodeProberNoAnswerTests.cs` — `AContainerAppThatTimesOutAnswersWithNullsAndTheTimeoutSentence` (advances `NodeProber.DefaultTimeout`)
- `NodeProberSendWrapperTests.cs` (the wait-before-advance step of its send timeout)
- `PinnedVersionsReaderEdgeCaseTests.cs` (two sites: the 3 s and the 1.5 s timeouts)
- `ProbeDefaultsEdgeCaseTests.cs` — the private `LetTheTimeoutPass` local in `TheNodeProberAndBothReadersSayTheSharedTimeoutClause` now delegates to the helper; the local stays because it is the only "fresh provider per sub-call" variant the instance method cannot express
- `ProbeTransportEdgeCaseTests.cs`
- `ProbeTransportSendAsyncTests.cs`

## Deliberately left manual

Sites that do more than "wait for the timer, advance one span" keep their manual steps, unchanged:

- The caller-cancel-after-timer choreography in `ProbeTransportEdgeCaseTests.OnlyTheCallersOwnCancellationThrows`, `ClusterReaderEdgeCaseTests` (the caller-cancels test) and `ProbeTransportSendAsyncTests` (the caller-cancels test).
- The partial 9 s + 1 s advances in `NodeProberSendWrapperTests` and `NodeProberResourceHealthTests`.
- The poller/interval choreography.

## Behavior

Unchanged. No production code is touched (all changes are under `src/Dashboard.Tests`); no test is skipped, weakened or deleted, and every converted site keeps its wait span, its provider, and its assertions.
