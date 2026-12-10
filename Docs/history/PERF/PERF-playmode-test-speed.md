# PERF-playmode-test-speed | 2026-12-10 | PERF - Shorten PlayMode Test Suite Without Losing Accuracy

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-12-10: PERF-playmode-test-speed - Shorten PlayMode Test Suite Without Losing Accuracy

- **Assignee**: `SeongminHwang` | **Branch**: `feature/perf-playmode-test-speed`
- **Problem**: PlayMode grew to 499 cases across 93 files and took **706.82s (~11.8 min)** in batchmode profiling. Primary hotspots were `GameStageLoopPlayTests` (124.22s stepping ~16,800 frames across 7 stage wave schedules), repeated `Game.unity` loads (~1.5s/load across 43+ fixtures), slow courtyard/stair walks at `1/30s` capture steps, wall-clock `WaitForSecondsRealtime` sleeps, and no NUnit `[Category]` tiering.
- **Implementation**:
  - **Category tiers & CLI wrapper**: added `Assets/Tests/PlayMode/PlayModeCategories.cs` (`Fast`, `Prototype`, `GameScene`) and tagged 73 non-`SiegePrototype` PlayMode suites (`Fast`: 91 cases / 3.55s leaf; `Prototype`: 103 cases / 9.61s leaf; `GameScene`: 230 cases / 382.95s leaf; `SiegePrototype` untouched: 73 cases / 15.35s leaf; `Benchmark`: 2 `[Explicit]` cases). Extended `Tools/Agent/unity-verify.ps1` with `-Category <Fast|Prototype|GameScene>` (filtering PlayMode via `--filter-type category` while keeping full EditMode on `-Mode all`) and `-PlayTimeoutSeconds` (default `600`).
  - **Simulation acceleration & wait elimination**: accelerated empty-field wave-timer waiting in `GameStageLoopPlayTests` (`Time.captureDeltaTime = 0.1f`, `Time.timeScale = 10f`, `Time.fixedDeltaTime = 0.1f`, restored in `finally`/`TearDown`); accelerated long courtyard/stair walks in `GameArtisanNpcPlayTests`, `GameSquadMovePlayTests`, `GameTownPlayTests`, `GameWallAccessStairPlayTests`, `StackedConstructionPlayTests`, and cooldown waits in `GameConsumablePlayTests`; replaced wall-clock `WaitForSecondsRealtime` sleeps with `Time.captureDeltaTime`-stepped loops in `GameFlowPlayTests`, `GamePrepTimePlayTests`, `PrepHudPlayTests`, `MinimapHudPlayTests`, and `GameViewPlayTests`; added `Time.captureDeltaTime = 1f / 30f` to `CombatPrototypePlayTests`, `MeleeSwingPlayTests`, and `VfxPoolDirectorPlayTests`.
  - **Shared-scene fixtures with dirty-reload guards**: converted 16 `Game.unity` fixtures (`GamePlayerGuardPlayTests`, `GamePlayerBowPlayTests`, `GamePlayerMeleePlayTests`, `GameViewPlayTests`, `GameFacilityPlayTests`, `GameEquipmentPlayTests`, `GameWallAccessStairPlayTests`, `GameTownPlayTests`, `GameSquadCapsPlayTests`, `GameUnlockPlayTests`, `GameConsumablePlayTests`, `GamePerkWindowPlayTests`, `MinimapHudPlayTests`, `PlayerAnimationPlayTests`, `PlayerHealthHudPlayTests`, `PrepHudPlayTests`, plus the 4 stair-rotation cases in `StackedConstructionPlayTests`) to `[UnityOneTimeSetUp]`/`[UnityOneTimeTearDown]` with strict per-test state cleanup and lazy reload when dirty/wrong phase, preserving 100% of test cases and assertions.
  - **Team boundary respected**: `SiegePrototype` suites were left untouched per [Team](../../plan/Team.md).
- **Measurements (Unity 6000.6.8f1 batchmode, 2026-12-10)**:
  - **Full PlayMode total duration**: **706.82s -> 438.55s** (**-268.27s, -38.0%**); all 499 cases retained (`0` tests removed, `0` new regressions).
  - **Top fixture reductions (leaf sum before -> after)**:
    - `GameStageLoopPlayTests`: `124.22s -> 6.61s` (`-117.61s`)
    - `GamePlayerGuardPlayTests`: `20.99s -> 3.19s` (`-17.80s`)
    - `GameViewPlayTests`: `14.61s -> 0.56s` (`-14.05s`)
    - `GameArtisanNpcPlayTests`: `25.40s -> 12.99s` (`-12.41s`)
    - `GamePlayerBowPlayTests`: `12.69s -> 0.62s` (`-12.07s`)
    - `GameWallAccessStairPlayTests`: `19.05s -> 7.97s` (`-11.08s`)
    - `GameFacilityPlayTests`: `24.14s -> 13.40s` (`-10.74s`)
    - `GameTownPlayTests`: `10.51s -> 2.39s` (`-8.12s`)
    - `PlayerAnimationPlayTests`: `10.61s -> 2.68s` (`-7.93s`)
    - `MinimapHudPlayTests`: `7.25s -> 0.31s` (`-6.94s`)
    - `GameEquipmentPlayTests`: `7.20s -> 0.29s` (`-6.91s`)
    - `CombatPrototypePlayTests`: `6.38s -> 0.21s` (`-6.17s`)
    - `GameSquadMovePlayTests`: `10.32s -> 4.79s` (`-5.53s`)
    - `GameConsumablePlayTests`: `7.96s -> 2.57s` (`-5.39s`)
    - `PlayerHealthHudPlayTests`: `5.56s -> 0.20s` (`-5.36s`)
    - `GamePlayerMeleePlayTests`: `5.51s -> 0.47s` (`-5.04s`)
- **Verification**:
  - EditMode (`unity test --mode EditMode`): **1256/1256 passed** (`1.70s`).
  - PlayMode (`unity test --mode PlayMode` headless batchmode): **476/499 passed**, `3` `[Explicit]` skipped, `20` pre-existing batchmode-only cursor-lock/input failures (baseline had `21` failures; `0` new regressions). Standalone `--filter` run on shared-scene tests (`Parry_BossInWindow_IsBlockedWithoutBreaking_AndNotStaggered`, `SquareMapResourcesAndEnemyIntelHaveSeparateScreenAreas`, `Bow_LadderClimb_HidesBowAndRestoresIt`) verified clean isolation.
  - Open-Editor run (`Tools/Agent/unity-verify.ps1 -Mode all`) was not executed because no Unity Editor GUI instance was open during the session; open-Editor verification of the 20 cursor-lock/input tests and `-Category Fast` is included in the manual check steps.
  - Docs updated: [UnityCLI](../../workflow/UnityCLI.md), [EditorAndTests](../../codemap/EditorAndTests.md).
