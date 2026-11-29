# QA-basin-stacked-tests | 2026-11-30 | QA - Stacked Construction Tests Expect Stairs In The Default Castle

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-11-30: QA-basin-stacked-tests - Stacking Tests On The Single North Wall

- **Assignee**: `SeongminHwang` | **Branch**: `fix/qa-basin-stacked-tests` | **Claim commit**: `fd51e77`
- **Cause**: stale tests. `StackedConstructionPlayTests.SetUp` took the stairs definition from a placed `Stairs` piece of the old default castle; the basin castle (`SIEGE-40`) has none. The tests also used ring-castle cells.
- **Fix** (test only):
  - Stairs come from `GameBattleController.Settings.RunContent.Pieces` (the one-cell `Stairs` piece).
  - Cells: `NorthWallCell` (10, 0) on the wall row, `OpenFieldCell` (8, 6) for the player/unit overlap case.
  - The gate case checks the player stays below the gate top.
  - The 2/3-storey case now starts on the walkway four cells along the wall and is renamed `성벽을_2층과_3층으로_올리면_1층_통로에서_자동_계단으로_맨_위까지_길이_이어진다`.
- **Gap found**: a probe showed no NavMesh route from the courtyard up onto any wall top on the basin map. Registered as [SIEGE-44](../../backlog/SIEGE-44.md) (user decision 2026-11-29: test from the walkway, register the gap).
- **Verification**: `StackedConstructionPlayTests` 9/9. Combined run with the other eight basin test tasks: compile passed, EditMode 1073/1073, PlayMode 399/399.
- **Manual check**: none for this task; the wall access gap is tracked in SIEGE-44.
