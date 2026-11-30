# COMBAT-26 | 2026-11-30 | COMBAT - Third-Person View & First-Person Toggle

> Purpose: Task record. | Parent: [history/README](../README.md) | Related: [Q-85](../Q/Q-85.md), [Combat](../../design/Combat.md), [CombatAndSquads](../../codemap/CombatAndSquads.md)

- Owner: SeongminHwang.
- Decisions (user, 2026-11-30, from a framing mockup and four questions): right shoulder at 4m (not chosen: 2.8m shoulder, centred 5m); `Y` toggle remembered per PC (not chosen: reset each time, mouse wheel button); the camera lowers when crouching (not chosen: fixed height); arrows stick to the player and are hidden in first person (not chosen: never stick).
- Implementation: no scene, prefab or asset change. `FirstPersonCamera` on the existing camera draws both views, so `CannonOperator`, `GamePhaseView`, `SiegeDirector` and `WallCommandSandbox` keep their references; only `GamePhaseView` turns third person on, so the prototype scenes stay first-person. New settings use code defaults in `PlayerControlSettings`.
- Agent choices to review: other units never push the camera; the head is hidden when the camera is within 0.8m; the player's floating health bar is hidden in third person (it covered the crosshair area and repeats the HUD); manning a cannon forces first person until COMBAT-27; an old key save that already uses `Y` keeps its keys and the toggle moves to a free key.
- Tests: new `ThirdPersonViewTests` (EditMode) and `GameViewPlayTests` (PlayMode). `StuckArrowPlayTests` follows the new arrow rule. The shop test in `GameFacilityPlayTests` and the construction station test in `GameFlowPlayTests` force first person because they aim by turning the camera transform.
- Checked by captures in Play Mode: courtyard and wall top, third and first person.
- Verification: full suite passed (EditMode 1099, PlayMode 419). Afterwards only test setup changed (`PlayerViewPlayModeSetUp` keeps PlayMode tests off the real view setting); 46 related PlayMode tests were rerun and passed. Ladders, death and formation drag in battle were not checked separately in third person. The user approved completion on 2026-11-30.
