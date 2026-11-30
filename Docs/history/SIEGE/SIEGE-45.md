# SIEGE-45 | 2026-11-30 | SIEGE - Fill Empty North Wall Cells With Rubble Or A Wall Floor

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-11-30: SIEGE-45 - Fill Empty North Wall Cells With Rubble Or A Wall Floor

- **Assignee**: `youngho` | **Branch**: `feature/siege-45` | **Claim commit**: `5cccd5e`
- **Problem**: on the basin `Game` map a dismantled north wall cell showed a hole: the wall band floor is an invisible collision slab (`GameBasinSetup` hides the `Ground` renderer) and the town ground lies about 5m lower, so nothing visible closed the cell. Collapsed cells had the V breach ruin but the same see-through floor under it.
- **Decision (user, 2026-11-30)**: after comparing Editor renders of the current hole, a rubble look and a clean low wall floor, the user chose the rubble look for both dismantling and battle collapse, keeping the existing breach cross-section pieces. Recorded in [design/WallsAndSiege](../../design/WallsAndSiege.md).
- **Implementation**:
  - Rules: `CastleKitPiece.RuinFloor` (36), `CastleKitSettings.PieceCount` 37, `CastleKitRules.AddRuinFloor` under every ground-level breach.
  - Runtime: `CastleKitDresser` keeps the run-start wall line (`wallLine`) and `FillEmptiedWallLine` turns every empty wall-line cell into a level-0 breach on each refresh; rebuilding clears it through `ForgetRebuiltBreaches`.
  - Editor and data: `SyntyGridSpikeSetup` kit list entry and `SaveMissingKitPrefabs`; new `Prefabs/CastleKit/RuinFloor.prefab`; `RuinFloor` set in the Game, 5m spike and 7.5m spike `CastleKit.asset` files (the spike assets also got earlier missing entries filled).
- **Tests**: `GameWallGapRuinPlayTests` (PlayMode 2: dismantled cell gets floor, rubble pile and cross-sections, stays walkable, does not block rebuilding and is cleared by it; a collapsed cell gets the floor).
- **Verification**: Play Mode renders of a middle cell (column 10) and both end cells (1 and 40) next to the round end towers show no hole. Full suite 2026-11-30: EditMode 1093/1093, PlayMode 412/412 (about 10.8 minutes); code rules check 0 violations.
- **Not covered**: bastion and tower cells keep their `SIEGE-30` rubble (they stand on visible approach ground); a dismantled upper storey keeps a flat top as before.
