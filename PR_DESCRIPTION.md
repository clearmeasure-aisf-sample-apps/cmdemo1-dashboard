# Refactor: extract shared ValueObjectBase for LineKey and MethodKey in Write-BuildFacts.ps1

## What this does

Extracts a shared `ValueObjectBase` class in `scripts/Write-BuildFacts.ps1` so that `LineKey` and `MethodKey` both inherit value-object equality and hashing from one base, rather than each carrying its own `Equals` and `GetHashCode`.

## The change

**`scripts/Write-BuildFacts.ps1`** — a new `class ValueObjectBase` holds the ordered string `Parts` array and implements:

- `Equals([object]$obj)` — ordinal, part-by-part comparison; returns `$false` when the other object is a different concrete type, has no `Parts`, or has a different part count.
- `[int] GetHashCode()` — `[System.HashCode]::new()`, then `.Add($part)` for each part in order, then `.ToHashCode()`.

`LineKey` and `MethodKey` are changed to `: ValueObjectBase` and define only their constructors (which populate `Parts` and their named fields). They carry no `Equals` or `GetHashCode` of their own. The two `Merge-CoberturaClass` call sites and the `New-CoverageTotals` generic arguments are updated to the new key types.

The old single `StringKey` class (introduced in #2829) is gone; the key types can no longer compare equal across types because `Equals` checks `$obj.GetType() -ne $this.GetType()`.

## Tests

`src/Dashboard.Tests/CoberturaKeyRegressionTests.cs` gains guard assertions (pure string/regex checks on the script source):

- `ScriptDefinesTheValueObjectBaseClass` — the base class is present.
- `LineKeyInheritsValueObjectBase` / `MethodKeyInheritsValueObjectBase` — both keys inherit the base.
- `LineKeyDoesNotDefineItsOwnEqualsOrGetHashCode` / `MethodKeyDoesNotDefineItsOwnEqualsOrGetHashCode` — the key class bodies carry no `Equals(` or `GetHashCode()`; both come from the base.
- `ValueObjectBaseUsesOrdinalComparisonAndHashCode` — the base body uses `[StringComparison]::Ordinal` and `[System.HashCode]`.

## Behavior

Unchanged. The keys are built from the same ordered parts, `Equals` stays ordinal part-by-part, and `GetHashCode` keeps the same `System.HashCode` combine order. No production code outside the script is touched.
