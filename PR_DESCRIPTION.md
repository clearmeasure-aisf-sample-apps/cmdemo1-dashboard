# Pin each runtime state word in one test class

## What changed

The runtime state words (the words a health check's entry carries as a mark, and the words a health state and a
container app's probe carry as a tile state) were pinned in two test classes at once. This change folds each
state→word fact into the single class that already owns the walk of its enum, so one fact is pinned in exactly one
place.

No test is skipped, weakened or deleted; where a fact is de-duplicated the remaining pin asserts the same thing, and
the ordinal ordering the mark-word enumeration carried is preserved.

## Changed tests (each with its argument)

- **`src/Dashboard.Tests/RuntimeCheckMarkWordsTests.cs`** — the single owner of the `CheckState` mark words
  (`RuntimeStateMapping.MarkOf`).
  - `TheMarkOfANamedStateIsTheLiteralWordTheScriptDrawsBy` gains the `CheckState.Unknown → "unknown"` row that the
    moved mark-word pin carried, so every named state is pinned to its literal word here.
  - `EveryStateOfACheckHasAWordOfItsOwn` (moved from `RuntimePayloadHelperTests`) walks the `CheckState` enum and
    orders the mark words with `StringComparer.Ordinal`, keeping the ordinal strictness of the pin it replaces.
  - `TheMarkOfANamedStateIsThatStatesNamedConst` is dropped: its test-local `state switch` re-encoded the
    `CheckState`→`RuntimeStateWords`-const mapping that is the production switch under test, and it covered only 3 of
    the 4 named states. The named-const relationship is pinned by the literal rows above (the consts of
    `RuntimeStateWords` are the literals those rows name).
  - `TheMarkOfAnOutOfRangeStateIsTheLiteralWordUnknown` is dropped in favour of
    `TheMarkOfAnOutOfRangeStateIsTheNamedConstUnknown`: the two asserted the same out-of-range fact two ways, so one
    pin per fact keeps the named-const form.

- **`src/Dashboard.Tests/RuntimeStatesTests.cs`** — the single owner of the `HealthState` / `ContainerAppState`
  state words. It already pinned the enum walk + tile mapping via
  `AHealthStateHasItsTileStateAndTheWordIsThatStatesWord` and
  `AContainerAppsProbeHasItsTileStateAndTheWordIsThatStatesWord`, each asserting
  `Assert.Equal(tile.Word(), RuntimeStateMapping.StateOf(state))` — the same state→word rows the
  `TheWordOfEachHealthStateIsPinned` / `TheWordOfEachContainerAppStateIsPinned` theories would have added a second
  time. The duplicated theories are dropped; the existing tile-mapping rows are the single pin.
  - `EveryHealthStateYieldsAWordAndAValueOutsideTheEnumThrows` and
    `EveryContainerAppStateYieldsAWordAndAValueOutsideTheEnumThrows` are kept (non-empty words + out-of-range throws),
    as are `AnUndefinedHealthStateThrowsWithTheValueItWasGiven` and
    `AnUndefinedContainerAppStateThrowsWithTheValueItWasGiven` (undefined state throws, naming the value).

- **`src/Dashboard.Tests/RuntimePayloadHelperTests.cs`** — no longer pins state→word facts.
  - The `AMarkCarriesTheWordOfItsState` theory, the `EveryStateOfACheckHasAWordOfItsOwn` fact, and the whole
    `StateOf` / `StateOf (HealthState)` / `StateOf (ContainerAppState)` sections (word pins, enum walks, undefined
    throws) move to `RuntimeCheckMarkWordsTests` / `RuntimeStatesTests`.
  - `AFailingCheckIsMarkedFailedAndNotWithTheWordOfATile` keeps its `NotEqual` mark-vs-tile assertions (the fact it
    exists for) and drops the `Assert.Equal("failed", …)` row, which re-pinned a mark word already owned by
    `RuntimeCheckMarkWordsTests`.
  - `AStatusTheDashboardDoesNotKnowIsMarkedUnknown` keeps `Assert.Equal(CheckState.Unknown, entry.State)` and drops the
    `Assert.Equal("unknown", …)` word pin, which re-pinned the mark word already owned by
    `RuntimeCheckMarkWordsTests`.
