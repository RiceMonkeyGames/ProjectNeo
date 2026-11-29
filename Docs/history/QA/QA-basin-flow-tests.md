# QA-basin-flow-tests | 2026-11-30 | QA - Game Flow Tests Assume The Old Map And Battle Start Flag

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-11-30: QA-basin-flow-tests - Flow Tests Follow The Basin Map

- **Assignee**: `SeongminHwang` | **Branch**: `fix/qa-basin-flow-tests` | **Claim commit**: `36d9451`
- **Cause**: stale tests. They assumed the old ring map, its build camera numbers and the battle start flag that `SIEGE-40` removed from basin grids.
- **Fix**:
  - `ConstructionCameraController` exposes `Settings` (read-only `BuildCameraSettings`) so tests read the zoom limits instead of hard-coding them.
  - `GameFlowPlayTests`:
    - The default castle case is renamed `기본_성은_북쪽_성벽으로_닫혀_있고_성_안의_시설_NPC까지_걸어갈_수_있다`. It checks the 210 x 60 grid, `CastleBehindSouthEdge`, one wall row, no exit to the outside, a player start south of the wall, and walkable routes to the facility NPCs. The old wall-top reach check is dropped (no route exists yet, see [SIEGE-44](../../backlog/SIEGE-44.md)).
    - The wide-map camera case pans and checks zoom against `Settings.MinZoom` / `MaxZoom` and the far grid corner.
    - The wheel case uses `Settings.MinZoom` / `MaxZoom`.
    - The construction station F case stands the player at the NPC's height.
  - `GameBattlePlayTests`: the flag case is renamed `분지_맵에는_전투_시작_깃발이_없고_전투_시작_후_먼_들판의_적이_성을_향해_온다`. It checks there is no `BattleStartStation`, starts with `TryStartBattle`, rejects a second start, and checks the enemies spawn more than 70m from the wall face.
- **Verification**: `GameFlowPlayTests` 15/15 and the flag case 1/1. Combined run with the other eight basin test tasks: compile passed, EditMode 1073/1073, PlayMode 399/399.
- **Manual check**: none needed beyond the combined run (no gameplay change).
