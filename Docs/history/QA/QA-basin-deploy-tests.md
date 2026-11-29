# QA-basin-deploy-tests | 2026-11-30 | QA - Squad Deploy And Move Tests On The Basin Map

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-11-30: QA-basin-deploy-tests - Recruits Appear In Front Of The Facility NPC

- **Assignee**: `SeongminHwang` | **Branch**: `fix/qa-basin-deploy-tests` | **Claim commit**: `e876186`
- **Cause**: two parts.
  - A real game bug. `GameUnitSpawner.FrontOf` placed new units in front of the `FacilityStation` root along its forward. On the basin map (`SIEGE-40`) the station roots sit at roof height and face +z, not the door. Hired heroes and recruited soldiers appeared in mid-air or at unwalkable spots, so they never reached their squad.
  - A stale test. `GameBattlePlayTests.Courtyard()` flattened the destination to y = 0, but the basin ground is about y -18.
- **Rule (user decision 2026-11-29)**: units appear in front of the facility NPC. Recorded in [PrepEconomyMeta](../../design/PrepEconomyMeta.md) *Scene spawn*.
- **Fix**: when the station has an NPC, the spawn point is `npcFrontDistance` (new field, default 3m) in front of the NPC, snapped to the NavMesh, falling back to the NPC's own spot. Without an NPC the old building-front rule stays. `Courtyard()` keeps the real height. `GameUnitSpawnPlayTests` measures the spawn spot from the barracks NPC (within 8m).
- **Verification**: the 3 deploy/command `GameBattlePlayTests` cases, `GameSquadMovePlayTests.SquadMove_WaitsForTheCaptainBeforeCompleting` 1/1, `GameUnitSpawnPlayTests` 2/2. Combined run with the other eight basin test tasks: compile passed, EditMode 1073/1073, PlayMode 399/399.
- **Manual check**: in `Assets/_Project/Scenes/Game.unity` hire a hero at the tavern and recruit a soldier at the barracks into a squad. Each should appear on the ground in front of that facility's NPC and walk to the squad.
