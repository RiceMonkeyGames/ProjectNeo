# BUG-room-stair-headroom | 2026-12-03 | SIEGE - Stair Room Ramp Lift Breaks the Path to the Top Wall Storey

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-12-03: BUG-room-stair-headroom - Ease the Lifted Room Ramp Back to the Landing

- **Assignee**: `SeongminHwang` | **Branch**: `fix/bug-room-stair-headroom` | **Claim commit**: `01a354f`
- **Symptom**: `StackedConstructionPlayTests.성벽을_2층과_3층으로_올리면_1층_통로에서_자동_계단으로_맨_위까지_길이_이어진다` returned `PathPartial` for the 3rd storey. It was first reported at [ART-14](../ART/ART-14.md) and also failed at [COMBAT-23](../COMBAT/COMBAT-23.md).
- **Cause**: `4f4c294` (`SIEGE-46`) lifted both ends of every stair-room ramp collider by one tread (`CastleKitSettings.RoomStairTreadRise` 0.25 x height / 2 / module = 0.125m). The full suite passed at `COMBAT-22` just before that commit, and setting the lift to 0 made the whole class pass again (9/9). A diagnostic run showed the path climbing the 2nd-storey room normally and stopping on the first flight of the top room, about 0.2m below its landing. That room has the roof walkway right above it. Moving only the top end back to the landing height restores the path, so the raised ramp end, not the lift along the flight, cuts the NavMesh under the roof. The exact voxel mechanism (headroom against the 2m agent height) was not measured.
- **Fix** (option A, user choice): `CastleKitRules.AddLiftedRamp` builds each flight from two ramp colliders. The first keeps the full lift up to 95% of the flight (`RampLiftEnd`); the second eases from there down to the unlifted landing or floor height. Lifting only the foot and tapering linearly to zero was tried first and rejected: `CastleKitRoomSurfacePlayTests` caught feet sinking 0.04m into the native treads near the top.
- **Verification**:
  - `StackedConstructionPlayTests` 9/9 and `CastleKitRoomSurfacePlayTests` 2/2 passed.
  - Full suite: EditMode 1208/1208, PlayMode 466/470. The 4 failures (`GameWallAccessStairPlayTests` 3: cell 14 path from the courtyard, stair-only descent, per-stair local paths; `GamePrepTimePlayTests` 1) fail the same way with this fix stashed, so they were already on `develop` at `01a354f` (after the `FLOW-05` 7.5m grid merge). They were not investigated here.
  - Not checked: walking the top stair room by hand in Play Mode; a standalone build.
