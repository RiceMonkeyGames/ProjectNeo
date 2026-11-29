---
id: BUG-camera-eye-height
title: First-Person Camera Sits 0.22m Off Eye Height
status: In Progress
assignee: SeongminHwang
branch: fix/bug-camera-eye-height
area: COMBAT
depends_on: [SIEGE-40]
created: 2026-11-29
---

# BUG-camera-eye-height - First-Person Camera Sits 0.22m Off Eye Height

## Scope & Completion Criteria

Registered 2026-11-29 by the user from the full PlayMode run after [BUG-basin-rout-point](../history/BUG/BUG-basin-rout-point.md) (357/399). `CombatPrototypePlayTests.FirstPersonCamera_ClampsPitch_AndFollowsPlayerAtEyeHeight` and `WallCommandPlayTests.Views_SwitchCameraInputAndBodyVisibility_WithoutClearingOrders` find the camera 0.22m from the expected eye point.

Done when the cause is found (camera bug or stale expectation) and both tests pass.
