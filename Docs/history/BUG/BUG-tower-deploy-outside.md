# BUG-tower-deploy-outside | 2026-12-01 | Flow - Prep Deployment On Tower And Bastion Cells

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-12-01: BUG-tower-deploy-outside Prep Deployment On Tower And Bastion Cells

- Author: youngho, branch `fix/bug-tower-deploy-outside`.
- Problem: on the basin `Game` map, preparation squad orders onto the outer half of a 2x2 tower (the row past the wall's outer face) were refused with `GamePrepPlacement.OutsideMessage`, because the inside-castle check only used the bounds of `Wall` and `Gate` pieces. Bastion tops had the same limit by the 2026-11-22 rule.
- Decision (user, 2026-12-01): towers and bastions both count as inside; the whole ground-level footprint cells count (roof and room floors); ground outside those footprints stays outside. Recorded in [WallsAndSiege](../../design/WallsAndSiege.md) (*Inside the castle*, bastion *Squad orders*) and [Decisions-Resolved](../../plan/Decisions-Resolved.md).
- Fix: `GamePrepPlacement.IsInsideCastle` first checks `OnTowerOrBastion` (the level-0 `BuildLayout.At` piece of the grid cell under the point is a `Tower` or `Bastion`). The wall/gate rect, `TryGetInteriorCorners` (map marker) and the battle-time behaviour are unchanged. `ReturnToPlacementsNow` now keeps remembered tower/bastion spots as well.
- Test: `GameTowerPlayTests.준비_중에는_성벽_밖으로_나온_망루와_보루_칸에도_부대를_보낼_수_있다` (tier 2 via `CastleTierTestSupport.Raise`, tower outer row accepted, ground beside and in front of the tower refused, bastion cell accepted and the ground in front of it refused).
- Verified: compile passed; EditMode 1119/1119 passed; PlayMode 427/427 passed; `code-rules-check` passed. Manual play by the user pending at the time of writing.
