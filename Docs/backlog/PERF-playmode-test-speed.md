---
id: PERF-playmode-test-speed
title: Shorten PlayMode Test Suite Without Losing Accuracy
status: In Progress
assignee: SeongminHwang
branch: feature/perf-playmode-test-speed
area: PERF
depends_on: []
created: 2026-12-10
---

# PERF-playmode-test-speed — Shorten PlayMode Test Suite Without Losing Accuracy

## Context & Baseline (2026-12-10)

Follow-up to [PERF-playmode-game-scene](../history/PERF/PERF-playmode-game-scene.md) (where 399 PlayMode tests took 546s / ~9.1 min after limiting the `Game.unity` NavMesh volume). EditMode (128 files, 1,233 tests) stays fast, while PlayMode has grown to 93 files (479 tests).

Static bottlenecks identified across `Assets/Tests/PlayMode/`:

- **Repeated `Game.unity` loads (~13,700 objects, ~1.5s/load)**: 43 of 45 `Game`-only files load and unload `Game.unity` per test in `[UnitySetUp]` (193 cases; >200 loads including `Title`+`Game` suites).
- **Prototype scene reloads**: ~144 cases reload legacy prototype scenes per test (`SiegePrototype`: 73, `ConstructionPrototype`: 37, `UnitBattlePrototype`: 21, `SquadCommandPrototype`: 8, `WallCommandPrototype`: 5).
- **Fixed waits & exhaustive frame sweeps**: 31 `WaitForSeconds` occurrences, 5 `timeScale` adjustments, ~289 frame-wait/loop patterns, and 16-case frame-delay sweeps (`ConstructionPlayTests` loading `ConstructionPrototype` 16 times).
- **No execution tiers**: 0 `[Category]` and 0 `[Explicit]` attributes across PlayMode suites, preventing fast vs full tiered runs.

## Implementation Plan

1. **Profile per-suite timings**: Run a baseline timing pass on PlayMode tests and rank the top 10-15 slowest files/cases so optimization targets real hotspots first.
2. **Introduce NUnit `[Category]` tiers & CLI support**: Tag PlayMode tests (e.g., `Fast` no-scene runtime, `GameScene`, `Prototype`, `Heavy` sweeps) and expose category selection in `Tools/Agent/unity-verify.ps1` ([UnityCLI](../workflow/UnityCLI.md)) so iterative checks run fast while full regression stays one command before commit/merge.
3. **Reduce full-scene reloads without losing assertions**:
   - Separate read-only / UI-layout / scene-wiring tests from world-mutating tests; load `Game.unity` once per class/fixture with strict state cleanup (`GameSession.Reset()`, UI reset) in `[UnityTearDown]` to prevent cross-test leakage.
   - Consolidate tightly related setup-heavy flows into staged journey tests with clear per-step assertion messages where appropriate.
4. **Decouple unnecessary `Game.unity` dependencies**:
   - Promote pure rule/state checks to EditMode ([Principles](../workflow/Principles.md)).
   - Move component/prefab interaction tests that do not need basin scenery or NavMesh to empty-scene runtime fixtures (matching the existing 28 no-scene PlayMode files).
   - Reserve `Game.unity` loads strictly for scene wiring, basin terrain/NavMesh/wall paths, and production HUD layout verification.
5. **Replace fixed waits & trim redundant cases**:
   - Replace `WaitForSeconds` with condition-driven waits (bounded frame limits) and deterministic fixed-step acceleration (`Time.captureDeltaTime` / `Time.timeScale`) where physics and animation remain stable.
   - Run boundary values (e.g., frames `0, 1, 7`) by default for sweep tests like `ConstructionPlayTests`, keeping full intermediate sweeps under `Heavy`.
   - Audit legacy prototype tests (`ConstructionPrototype`, `UnitBattlePrototype`, `SquadCommandPrototype`, `WallCommandPrototype`) for coverage already verified in `Game.unity`; coordinate any `SiegePrototype` edits with its owner per [Team](../plan/Team.md).

## Scope & Completion Criteria

- Baseline vs post-change PlayMode total duration and top-10 suite timings recorded in `Docs/history/PERF/PERF-playmode-test-speed.md`.
- Zero loss of verification accuracy: every migrated or trimmed case is either preserved in EditMode/runtime fixture, retained in a `Heavy` category, or verified as covered by an existing `Game.unity` assertion.
- Any shared-scene fixture passes both in full-suite order and when executed individually via `--filter` (verifying no state contamination).
- Full `Tools/Agent/unity-verify.ps1 -Mode all` passes; updated test tiers and commands documented in [UnityCLI](../workflow/UnityCLI.md) and [EditorAndTests](../codemap/EditorAndTests.md).
- `SiegePrototype` tests are not deleted or modified without owner coordination ([Team](../plan/Team.md)).
