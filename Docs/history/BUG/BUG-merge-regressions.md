# BUG-merge-regressions | 2026-12-03 | SIEGE - PlayMode Regressions From the FLOW-05, SIEGE-41, and Ballista Merges

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-12-03: BUG-merge-regressions - Move Two Access Stairs and Keep the Prep Bar on Top

- **Assignee**: `SeongminHwang` | **Branch**: `fix/bug-merge-regressions` | **Claim commit**: `6b22b87`
- **Symptoms**: four PlayMode failures on `develop` after the FLOW-05 and ballista merges, reported at [BUG-room-stair-headroom](BUG-room-stair-headroom.md):
  - `GamePrepTimePlayTests`: `자원 바는 시설 창보다 위에 그린다` (bar sibling 15, expected 16).
  - `GameWallAccessStairPlayTests`: column 14 town-to-wall path `PathPartial`; `EachStair_...` could not sample the column 23 entrance; the wall-top ally could not walk down the column 23 stairs.
- **Cause 1**: `f28374a` (ballista, `SIEGE-47`) `GameHudCleanupSetup.AddMountedControls` appends `MountedWeaponControls` as the last HUD child, after `PrepTopBar`.
- **Cause 2**: `FLOW-05` (`ea2f3fa`) branched before `SIEGE-41` and picked the access stair columns (3, 9, 14, 20, 23) by path tests against the old stair shape. After both merged, the native-proportion U stairs are sound at every column (all flight and landing points on the NavMesh), but the entrances at columns 14 and 23 sit about 3m and 6m above the town ground in front of them, so the path breaks at the foot.
- **Fix**:
  - Stairs (user choice: move the stairs rather than reshape terrain or extend the stairs): `WallAccessStairs.asset` columns are now 3, 9, 15, 20, 25 (only the `columns` property was changed; `GameAccessStairSetup.Columns` matches). A temporary diagnostic swapped candidate columns into the live Game scene and measured the town-to-wall path, the flight and landing samples, and the wall-top descent. Columns 12, 15, 16, 22, and 25 passed; 13, 24, and 26 failed; 14 and 23 reproduced the original failures. 15 and 25 keep the spacing even.
  - HUD: `GameHudCleanupSetup` inserts the mounted controls just before `PrepTopBar`, and `PrepTopBarHud.Awake` moves its bar to the last sibling at runtime. `Game.unity` was not resaved: an unchanged open-and-save in this editor rewrites about 22,000 lines, which would collide with teammates' scene work.
- **Verification**:
  - `GameWallAccessStairPlayTests` 8/8 and `GamePrepTimePlayTests` 1/1 passed.
  - Full suite: EditMode 1208/1208, PlayMode 470/470 (no failures; the four regressions are gone).
- **Manual check**: open `Assets/_Project/Scenes/Game.unity` and Play. Walk from the town up the stairs at wall columns 15 (east of the town centre) and 25 (far east), and confirm the entrance meets the ground. In preparation, open the facility window and confirm the top resource bar stays above it.
