# QA-basin-tower-tests | 2026-11-30 | QA - Tower Tests Find No Wall-Line Spot On The Basin Wall

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-11-30: QA-basin-tower-tests - Towers Fit The Basin North Wall

- **Assignee**: `SeongminHwang` | **Branch**: `fix/qa-basin-tower-tests` | **Claim commit**: `0e4b22d`
- **Cause**: a real game bug. `TowerRules.CheckInLine` requires the cell behind the tower's inner row to be inside the castle. On the basin map (`SIEGE-40`) the wall is the grid's south row (z = 0) and the castle lies off-grid to the south (`CastleBehindSouthEdge`), but the check counted off-grid cells as outside. So no tower could be placed anywhere on the north wall, and all 4 `GameTowerPlayTests` failed with `No wall-line spot for a tower.`.
- **Fix**: the behind-cell check uses `BattlementRules.IsOutside(grid, outside, key - outward)`, which treats off-grid south cells as inside on `CastleBehindSouthEdge` grids. Ring-castle grids behave as before.
- **Tests**: new EditMode `NorthWallBasinRulesTests.Tower_FitsTheSingleWallRow_BecauseTheBasinBehindIsInside`.
- **Verification**: EditMode `NorthWallBasinRulesTests` 6/6, `TowerRulesTests` 14/14; PlayMode `GameTowerPlayTests` 4/4. Combined run with the other eight basin test tasks: compile passed, EditMode 1073/1073, PlayMode 399/399.
- **Manual check**: in `Assets/_Project/Scenes/Game.unity` open construction, pick the tower, and hover the north wall: the 2 x 2 preview should snap onto the wall line and be placeable (60 gold per tier).
