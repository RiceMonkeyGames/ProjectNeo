# FLOW-05 | 2026-12-09 | Flow - Saved Runs on the 7.5m Castle Grid

Owner: youngho. Branch: `feature/flow-05`. Completed: the user confirmed the work was checked and approved completion, commit and push.

## Scope

The previously merged grid work restored the Game north wall to 7.5m cells, 5m storeys and a 28 x 8 band, with gate column 19. Run save version 5 rejects earlier 5m saves. This continuation implements the user's choice to preserve breach, rubble and portcullis state, including fallen-top heights needed by adjoining stairs and held-open preparation doors.

`CastleKitState` / `CastleKitCellState` contain values only. `CastleState` owns copied records, so battle inputs, run snapshots and disk records cannot share the mutable damage list. `GameRunLink` captures the scene; `GameRunRestorer` applies damage after rebuilding pieces and weapons. Rebuilt cells discard obsolete damage through the existing kit rules. Restoring preparation preserves the saved gate target through component startup. Normal phase transitions still lower the portcullis and close held-open gates at battle start, then raise the portcullis for the next preparation. No animation-progress or in-battle save was added. Version-5 saves lacking the added fields default to empty damage records and a raised portcullis.

Rules: [PrepEconomyMeta](../../design/PrepEconomyMeta.md). Map: [FlowRunEconomy](../../codemap/FlowRunEconomy.md).

## Verification

- Static coding rules, documentation links/frontmatter/codemap checks, and whitespace checks passed. Unity compilation passed. The dotnet precheck was skipped because no usable csproj/dotnet precheck was available.
- Full verification command: `powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/Agent/unity-verify.ps1 -Mode all`. EditMode: 1,228 passed, 0 failed (15.6s). PlayMode: 478 passed, 0 failed (665.93s). The wrapper's 180s PlayMode wait limit expired while tests were still running; `unity command test status --caller plugin --skill unity-cli --result-only` monitored that same execution to completion. No full-suite restart was performed. The added PlayMode round-trip was explicitly confirmed `Passed`. The Editor exited Play Mode and was not compiling afterward.
- EditMode additions in `RunSaveTests`: `CastleDamageAndGateState_SurviveDiskRestoreAndIndependentClones`, `LegacyCastleWithoutKitState_UsesRaisedGateAndEmptyDamage`, `InvalidCastleDamage_IsRejectedBeforeRestore` (two cases).
- PlayMode addition: `GameRunSavePlayTests.CastleDamageAndGateTargets_RestoreAfterTitleContinue` destroys a wall and bastion, changes gate targets, saves, reloads through Title and checks damage, gate targets and rebuilding cleanup. It uses an isolated temporary save directory and restores session/scene state in teardown.
- The user confirmed manual acceptance and authorized completion. No standalone build was run.

## Manual Verification

1. Open `Assets/_Project/Scenes/Title.unity`, Play and select an unused save slot. Start a new game. In `Assets/_Project/Scenes/Game.unity`, inspect the 7.5m north wall, gatehouse at column 19, end towers, and town-side stairs. Walk with WASD and mouse look, checking stair turns and wall connections. Existing captures are under `Docs/codemap/castle-kit-audit/`.
2. During preparation, approach the gate and press F to open it. Press Esc, choose `저장 후 타이틀로`, then select the same slot and `이어 하기`. The gate remains held open and the saved castle layout/health remain unchanged.
3. In the Editor or a development build, aim at a wall or bastion with the center of the screen and press F11 to collapse it for testing (available during preparation and battle). Save to Title during preparation and continue: the same breach levels and rubble remain. Hold B to start battle: the gate closes and the portcullis lowers. After a victory involving damage, proceed to the next preparation and repeat the save/continue check. Rebuilding a damaged cell removes its obsolete ruin state.
4. For a deterministic damage round-trip, use Window > General > Test Runner > PlayMode and run `CastleDamageAndGateTargets_RestoreAfterTitleContinue`. This does not touch real save slots. Existing `GameRunSavePlayTests` cover mid-battle quit returning to the preparation snapshot.
5. Stop Play Mode to reset scene changes. To clear a manually created run, reset only the unused test slot on Title. Do not reset an existing personal slot.
