# SIEGE-41 | 2026-12-01 | SIEGE - Native-Proportion Wall Access Stairs

## Scope and User Decisions

Owner: `신용준`. Work branch: `feature/siege-41`.

The user prioritized the fixed town-to-wall stairs within the original castle kit audit: the wall-facing entrance was cramped, passages between flights were narrow, and stretched pieces had awkward proportions and distorted textures. The user approved a broad wall-parallel U-shaped layout even at a larger footprint. After reviewing the result, the user explicitly authorized commit, push, develop integration and branch cleanup as a one-time workflow exception.

The rest of the original module audit is preserved in [SIEGE-46](../../backlog/SIEGE-46.md); it is not claimed as completed here.

## Implementation

- `WallAccessStairLayout` calculates the town-side first flight, wall-side return flight, native 5m landing modules and 10m main structure depth. Flights use uniform scaling to meet the local rise; decking remains native size and beams repeat without stretching wood grain.
- Source variants `Stairs_Wood_Straight_02` and `Stairs_Wood_Wide_02` supplement the original straight stair. These short variants contain a flat top landing over half their run; their collision is explicitly split into that flat landing and the remaining 45-degree flight. Treating the whole model as a gentle ramp initially put navigation below the visible tread; this was corrected and covered by a surface-height regression test.
- Two native wide short stair modules extend the approach below the terrain so the raised entry platform remains accessible on slopes. Parts buried below terrain preserve source proportions instead of being stretched to match the ground.
- Ground sampling uses the actual entrance and full main support footprint, resamples when the joined wall changes height, and retains wall-cell ownership for collapse/removal/rebuilding. Source assets and their submodule pointer remain unchanged.
- Added project-owned visual prefabs and settings references through Editor APIs. Tower-room stair geometry was not changed.

## Verification

- Scoped Unity verification: 14 EditMode and 8 PlayMode tests passed, including source ratios, local routes without another-stair detours, short-source landing/collision/NavMesh height alignment, AI descent, collapse and raised-wall connections.
- Full Unity verification: EditMode 1,158/1,158 passed. PlayMode completed 441 tests: 440 passed, one `GameStageLoopPlayTests` seven-stage sequence exceeded its 180-second test timeout (no assertion failure was reported). The wrapper's own 180-second wait expired while the suite kept running; the final Unity result was collected after 1,629.23 seconds. The isolated recheck also exceeded 180 seconds (180.57 seconds total). Therefore the full suite is not entirely green, and the seven-stage sequence remains unverified by that test. This limitation was disclosed before the user-authorized commit/push; no timeout threshold or unrelated flow code was changed.
- Standalone build and exhaustive castle kit review were not performed.

## Manual Review and Reset

Open `Assets/_Project/Scenes/Game.unity`, Play, and use WASD/mouse look to climb from the town-side entrance across both flights and the broad turning landing to the north wall. Check columns 5, 13, 21, 30 and 38; column 30 is just east of the gatehouse at 29. Check the low ground west of the gate and short eastern stairs, source plank/wood-grain proportions, unobstructed turning space and feet above the visible short-stair landing. Stop Play and restart to reset. The user reviewed and accepted the final layout after reporting the initial NavMesh mismatch.

Automated command: `powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/Agent/unity-verify.ps1 -Mode all -SkipDotnet`. The dotnet precheck is skipped because generated project files initially omitted the newly imported runtime source; Unity compilation and tests verify the actual assemblies.

Timeout reproduction: `powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/Agent/unity-verify.ps1 -Mode play -Filter GameStageLoopPlayTests -SkipDotnet`.
