# BUG-camera-eye-height | 2026-11-30 | COMBAT - First-Person Camera Sits 0.22m Off Eye Height

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-11-30: BUG-camera-eye-height - Camera Tests Include The SIEGE-36 Face Offset

- **Assignee**: `SeongminHwang` | **Branch**: `fix/bug-camera-eye-height` | **Claim commit**: `9f3beed`
- **Cause**: stale tests. `SIEGE-36` moved the first-person camera `PlayerControlSettings.CameraForwardOffset` (0.22m) forward of the eye point so the player's own head is not seen, and draws a headless `_FirstPerson` copy of the knight body. The tests still expected the camera exactly at eye height and read the first renderer under `Visual`, which is now the visible copy or a weapon. No camera bug was found.
- **Fix** (test only): `CombatPrototypePlayTests.FirstPersonCamera_ClampsPitch_AndFollowsPlayerAtEyeHeight` and `WallCommandPlayTests.Views_SwitchCameraInputAndBodyVisibility_WithoutClearingOrders` add the flat forward offset to the expected point and check the shadow-only mode on the original model's `SkinnedMeshRenderer` (not under `*_FirstPerson`).
- **Verification**: both cases pass. Combined run with the other eight basin test tasks: compile passed, EditMode 1073/1073, PlayMode 399/399.
- **Manual check**: none needed (test-only change).
