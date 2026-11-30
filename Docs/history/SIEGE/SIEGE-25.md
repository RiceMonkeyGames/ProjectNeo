# SIEGE-25 | 2026-11-30 | SIEGE - Piece Balance Pass for the 5m North Wall Grid

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-11-30: SIEGE-25 - Piece Balance Pass for the 5m North Wall Grid

- **Assignee**: `youngho` | **Branch**: `feature/siege-25` | **Claim commit**: `dae7a51`
- **Scope change**: the task was written for 7.5m cells, but `SIEGE-38` had already moved the north wall grid to 5m cells and reset the wall to the 5m values (HP 100, 10 gold). The pass balances the 5m cells.
- **Decisions (user, 2026-11-30)**: walls sturdier at 1.5× the 5m values (HP 150, 15 gold); stairs weak and cheap so a stair blocking a breach breaks easily (HP 50, 10 gold); bastion HP 225, 40 gold; gate (300), tower (400, 60 gold per tier) and cannon (30 gold) unchanged; repair 0.05 gold per missing HP (was 0.2), so repairing a broken wall (8 gold) is cheaper than building one (15); cannon blast radius stays 3m. Recorded in [design/WallsAndSiege](../../design/WallsAndSiege.md) and [plan/Decisions-Resolved](../../plan/Decisions-Resolved.md).
- **Implementation**:
  - New editor menu `ProjectNeo/Setup/Apply Piece Balance (SIEGE-25)` (`Editor/PieceBalanceSetup`) holds the values and writes them to `Data/ConstructionPrototype/Wall`, `Stairs`, `Bastion` and `Data/GameFlow/Build/BuildCosts` (piece gold and `repairGoldPerHealth`). Applied once in the Editor.
  - `Grid5Migration.WallHealth/WallGold`, `BastionSetup.MaxHealth/Gold` and the `GameBuildEconomySetup` defaults now read these constants, so rerunning older setup menus keeps the new values.
- **Found during the task**: ground stairs can only be built on the band north of the wall (no grid behind the wall), which is already `SIEGE-44`. Registered `SIEGE-45` (empty north wall cells show a hole in the ground after dismantling).
- **Tests**: `GameConstructionWorkPlayTests` bastion test now expects 40 gold and HP 225.
- **Verification**: compile passed; asset values read back from the Editor (wall 150, stairs 50, bastion 225, costs 15/10/40, repair 0.05). Full suite: EditMode 1073/1073; PlayMode 398/399, the one failure was the old bastion cost in the test above, which was fixed and its class rerun (7/7). The PlayMode run takes about 26 minutes, mostly from loading the basin `Game` scene (about 8s per load). Manual play of a full Game run is left to the user.
