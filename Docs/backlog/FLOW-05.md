---
id: FLOW-05
title: Back to the 7.5m North Wall Grid and Saved Runs
status: In Progress
assignee: youngho
branch: feature/flow-05
area: FLOW
depends_on: [SIEGE-18, SIEGE-39]
created: 2026-11-23
---

# FLOW-05 - Saved Runs on the 7.5m Castle Grid

## Scope & Completion Criteria

**Rescoped 2026-12-01 (user, team agreed): this task now moves the Game north wall grid back to 7.5m × 7.5m cells (5m storeys, kit stretched 1.5× along the face, the `SIEGE-35` look), reversing the 5m cell size of `SIEGE-38`, and then settles the run save on that grid.** Decision: [Decisions-Resolved](../plan/Decisions-Resolved.md); rules: [WallsAndSiege](../design/WallsAndSiege.md).

- Grid switch: Game north wall grid, wall/stairs/bastion/gate/tower definitions, kit dressing (stretch), gatehouse, end towers, fixed town stairs (`SIEGE-44`), ruin floors (`SIEGE-45`), band ground flattening, cameras, NavMesh. Prototype and spike scenes stay as they are unless the user asks.
- Values decided 2026-12-01 (user): band 28 × 8 cells, gate column 19, end towers 0 and 27; wall/stairs/bastion HP and cost ×1.5 per cell; town stairs about every 40m; shared definitions and prototypes to 7.5m (5m `SyntyGridSpike` stays). Tower room stair shift and similar look details are tuned by capture and checked with the user.
- Survey notes: `Editor/GameBasinSetup.cs` (`Cell`, `Width`, `Depth`, `GateX`) builds the basin Game; `Editor/Grid75Migration.cs` also calls `GameFlowSetup.ApplyDefaultCastle()` (the retired SIEGE-36 ring layout), so do not run it as is for the Game. Stair columns in `Editor/GameAccessStairSetup.cs`, balance in `Editor/PieceBalanceSetup.cs`. 5m tests: `CastleKitRulesTests`, `StairRoomRulesTests`, `TowerRulesTests`, `WallAccessStairRulesTests`, `NorthWallBasinRulesTests`, PlayMode `GameBuildBandGroundPlayTests`.
- Coordinate with `SIEGE-41` (5m kit module audit, In Progress by another assignee), which this change affects.
- Run save: bump the save version so 5m-grid saves are dropped, then the original question below.

**Note 2026-11-27 (user, basin map decision): the run save format changes again (north wall band grid in `SIEGE-40`, free-placed inner castle in `SIEGE-39`); old saves dropped. Decide the saved state on the new format.**

Registered 2026-11-23 from the team decision to move the Game to the 5m castle kit ([Decisions-Resolved](../plan/Decisions-Resolved.md)); source: [SIEGE-14](../history/SIEGE/SIEGE-14.md) breakage list item 2. Rescoped 2026-11-26 (user) to the 7.5m Game grid.

Already settled: old saves are dropped, not migrated. `SIEGE-18` (7.5m grid) made version 1 (3m cells) unreadable, and `SIEGE-36` (26-cell ring) made version 2 unreadable (user decision 2026-11-25).

- Remaining: decide with the user whether the kit-specific state that the Game keeps only in memory must survive between battles and save loads (breach and rubble cells, gate portcullis state), and save it in the run if so.
- If nothing needs saving, close this task as superseded.

Done when the Game plays on the 7.5m north wall grid (user checks the look and play), 5m-grid saves are dropped, the user's choice about kit-specific state is recorded in the design docs and, if state is saved, it reloads correctly with EditMode tests.
