# SIEGE-42 | 2026-12-01 | SIEGE - Build Grid Visible Over Uneven Ground

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-12-01: SIEGE-42 - Grid Lines Readable Over the Flattened Band

- **Assignee**: `youngho` | **Branch**: `fix/bug-north-plain-ground` (fixed together with [BUG-north-plain-ground](../BUG/BUG-north-plain-ground.md)) | **Claim commit**: `24daecd`
- **Cause**: the construction-view grid lines (`ConstructionWorld/GridLines`, `BuildGridView`, 0.02m above the flat build plane) were buried where the bumpy FK grass rose above the plane over the band.
- **Fix (user decision 2026-12-01)**: no change to the grid itself. The visible grass over the band is flattened into a thin layer at or under the slab top (`Editor/GameApproachGroundFlattener`, see [BUG-north-plain-ground](../BUG/BUG-north-plain-ground.md)), so the lines, the hover cell and the placement preview, which all sit at or above the plane, are no longer covered. The gameplay plane (collision, NavMesh, placement) is unchanged.
- **Verification**:
  - `GameBuildBandGroundPlayTests.BuildBand_VisibleGroundMatchesWalkSurface` also checks that the visible ground is never above the grid line height (0.02m) at the 220 sampled cell centres.
  - Play Mode captures from the construction camera (not committed): every line of the band is visible at the default zoom (orthographic size 70) and at the closest zoom (15) over the gate, both end towers and the north edge row.
- **Manual check (user)**: open `Assets/_Project/Scenes/Game.unity`, Play, enter the construction view. At default zoom and zoomed fully in, every cell of the 42×12 band should show its lines, including near the gate tower, both end towers and the northernmost row. Hover cells and place a wall or bastion preview to confirm the highlight and preview are not covered by grass.
