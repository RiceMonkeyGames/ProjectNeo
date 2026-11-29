# QA-basin-build-cell-tests | 2026-11-30 | QA - Build Tests Find No Empty Cell On The Basin Grid

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-11-30: QA-basin-build-cell-tests - Shared Free-Cell Finder For Build Tests

- **Assignee**: `SeongminHwang` | **Branch**: `fix/qa-basin-build-cell-tests` | **Claim commit**: `f14fbb0`
- **Cause**: stale tests. `GameBuildEconomyPlayTests`, `GameConstructionWorkPlayTests` and `GameArtisanWorkTabPlayTests` each had a copy of an empty-cell helper that searched around the old ring castle. On the basin `Game` map (`SIEGE-40`, 42 x 12 grid, one north wall row) that area is off the grid, so they failed with `빈 칸이 없다.`.
- **Fix**: new PlayMode helper `GameBuildCellFinder.FreeWallCell(world, wall, params Vector2Int[] taken)` scans the whole `ConstructionWorld.Grid` for a cell where the wall piece can be placed, skipping the given cells. The three suites call it through a one-line `FreeCell`. No game code change.
- **Verification** (main checkout's open Editor, detached at the work commit): `GameBuildEconomyPlayTests` 5/5, `GameConstructionWorkPlayTests` 7/7, `GameArtisanWorkTabPlayTests` 3/3. Combined run with the other eight basin test tasks: compile passed, EditMode 1073/1073, PlayMode 399/399.
- **Manual check**: none needed (test-only change).
