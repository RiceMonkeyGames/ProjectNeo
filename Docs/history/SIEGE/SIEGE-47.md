# SIEGE-47 | 2026-12-02 | SIEGE - Kingdom Cannon Art and Mounted Ballista

## Review State

Owner: `신용준`. Branch: `feature/siege-47`. Done. The implementation landed on develop in `f28374a`. On 2026-12-09 the user completed the manual review in a live Game preparation session with a cannon and a ballista mounted on bastions near the gate. The active backlog file was then removed. The stacked-wall `PathPartial` PlayMode failure noted below was the known stair-room ramp regression from `SIEGE-46`. It was fixed separately by [BUG-room-stair-headroom](../BUG/BUG-room-stair-headroom.md) on 2026-12-03.

## Changes

- Replaced the existing cannon's placeholder `Visual` with the FantasyKingdom cannon. Added a separately selectable fixed ballista and visible bolt from the same pack. Uniform source scale 0.65 is preserved after the data-defined mount scaling. Licensed assets and their submodule pointer stay unchanged. URP material adaptations are project-owned.
- Added `CannonSettings.DirectHitOnly` to the shared siege firing path. Ballista bolts stop at their first physical obstruction and damage only the first enemy hit, applying defense, with no splash or penetration. Allies are spared. Automatic targeting uses the nearest enemy body centre and existing velocity lead/trajectory checks. Cannon blast targeting and damage remain the default.
- Reused automatic/manual control, mount rules, battle arming, durability, repair, construction orders and run persistence. Added the ballista to Game build choices, the price table and the run catalog; prompts use the weapon's display name. The loaded bolt disappears during reload.
- Temporary ballista defaults: 30 gold, HP 150, damage 60, reload 4s, speed 28m/s, gravity 9.81m/s², range 6–60m, zero automatic scatter, automatic/manual yaw limits ±90°/±135°. Impact adds 2m knockback over 0.22s followed by 0.8s movement lock. These values are data, not final balance decisions.
- Idempotent menu: `ProjectNeo/Setup/Apply Cannon and Mounted Ballista (SIEGE-47)` (`SiegeWeaponArtSetup`). Existing balance tuning is preserved when repeated.

## Verification

### User Review Follow-up

- User requests: embed bolts, slow the visible flight and add knockback plus brief immobilization; remove edit-time HUD clutter; fix the HUD overlap specifically while manning the ballista.
- Reused `StuckArrow` for bolt retention, bone/body following, lifetime/cap and anchor removal. Existing `CannonShell.Active` cleanup clears stopped bolts at battle end. The source model stays unchanged.
- `ImpactMotion`/`ImpactMotionRules` provide obstacle/NavMesh-constrained push and timed movement lock without blocking attacks. `CharacterActor`, `UnitCombatAI`, `FlyerBrain` and ladder climbing honor this movement state. Bosses keep crowd-control immunity; climbers hold their current rung rather than leaving their traversal path.
- Reticle reload state remains below the crosshair; the separate control prompt moves lower while manned and no longer repeats the reload text. Actual manned screenshot/rectangle inspection found a 23.27-pixel gap between them. [Reloading view](../../../Screenshots/SIEGE-47/ballista-hud-reloading.png), [ready view](../../../Screenshots/SIEGE-47/ballista-hud-ready.png).
- `GameHudVisibility` hides all authored Game canvases outside Play Mode; the legacy debug panel is authored hidden, and preparation/battle explicitly hide it. Result/next-stage controls retain their phase wiring. [Clean edit view](../../../Screenshots/SIEGE-47/hud-edit-clean.png).
- Shared Unity compile and scoped PlayMode `Cannon`: 28/28 passed (19.36s), including embedded bolt lifecycle, obstacle push/release and the manned prompt overlap check. The added `BallistaImpact_LocksNavAgentDuringPush_ThenRestoresItsMovement` case also passed (1/1, 0.4s): a physical bolt hit applies damage and movement lock, pushes the NavMeshAgent 2m, holds it, then restores speed and movement toward its existing destination. These 29 scoped cases verify the follow-up; the full regression below predates it and was not rerun.
- uGUI references used: the Unity skill's `ugui-skill.md`, plus the installed package `UIBasicLayout.md` and `script-CanvasScaler.md`. No packages were added. Restore snapshot: `Temp/restore/SIEGE-47-followup/`.
- Final lifecycle review moved Canvas visibility changes out of `OnEnable`/`OnValidate` into the normal `Update`, eliminating the generated `OnCanvasHierarchyChanged` warnings. Compilation passed again; no new warnings were returned after console cursor 5290 in the final run. The unrelated Sidekick editor window still reports its old `Assets/Synty/SidekickCharacters/Database/Proto_Side_Kick_Data` SQLite path error on reload; licensed pack code was not changed.
- Final handoff is a live preparation session with both weapons built, the player behind the ballista and test gold available. Ballista settings read back as speed 28m/s, knockback 2m, immobilization 0.8s. The temporary Run In Background override was restored to off. The user can hold B for one second, then F to man the weapon; stopping Play returns to the clean HUD-free edit view.

### Initial Implementation Regression (Before Follow-up)

- Static code rules and Unity compilation passed.
- Source and mounted-size model previews were rendered and visually inspected: [cannon](../../codemap/art-assets/Applied_Cannon.png), [ballista](../../codemap/art-assets/Applied_Ballista.png). Shapes retain source proportions and show URP materials.
- Full EditMode: 1193/1193 passed (14.75s). Full PlayMode: 458/459 passed (644.61s); the wrapper reached its 180s polling limit while the same run continued, so its final result was collected with `unity command test status` without restarting the suite.
- All cannon and ballista tests passed, including both new direct-bolt cases and the actual Game ballista wiring/manual-control test. The full suite's only failure was `StackedConstructionPlayTests.성벽을_2층과_3층으로_올리면_1층_통로에서_자동_계단으로_맨_위까지_길이_이어진다`: the path to the third storey was `PathPartial`, expected `PathComplete` (line 287, called at line 274). The same failure reproduced when running only `StackedConstructionPlayTests` (8/9 passed). Stacked-wall/navigation code was not changed by this task, but a clean-baseline reproduction has not been performed; this is not a full-suite pass. No unrelated navigation changes were made.
- The dotnet pre-check failed on the existing generated project's missing `GuardOutcome` entry. The Unity wrapper was rerun with `-SkipDotnet` to compile the actual imported assemblies.
- Physical-input play and standalone build are not yet verified.
- Final Editor-API inspection confirmed both weapons are listed, each costs 30 gold, both resolve in the run catalog, neither has colliders, and both have effective uniform art scale `(0.65, 0.65, 0.65)`. Play Mode is stopped and `Game.unity` is open. Final console ground truth: compilation successful, 0 current errors, 2 warnings. Documentation checks passed with zero broken links, unlisted runtime scripts or whitespace errors.

## Manual Review and Reset

1. Open `Assets/_Project/Scenes/Game.unity` and enter Play. Start a fresh run through `Assets/_Project/Scenes/Title.unity` if no preparation session is present.
2. During preparation, talk with `F` to the construction NPC and open construction. The `수성 무기` tab should list `대포` and `발리스타`, each at 30 gold. Raise the castle wall to tier 2 to unlock bastions/towers if needed.
3. Build a bastion or tower and finish its work order using the preparation clock. Mount each weapon on separate finished mount points facing north. Use `R` before placement to check rotation; verify proportions, texture appearance, and that the art does not block movement.
4. Finish both weapon orders. Leave construction, move to the wall and hold `B` for one second to start battle. Both weapons auto-fire at approaching enemies; cannon shells explode, whereas ballista bolts damage one physically hit target without splash or penetration.
5. Approach an armed weapon, look at it and press `F`. Aim with the mouse, left-click to fire, inspect reload feedback, and use `F` or Esc to leave. The prompt must name the selected weapon. The loaded ballista bolt hides until reload completes.
6. In a later preparation, confirm damage is included in `Repair All`; save/continue and confirm both weapon types survive with their positions, facing and HP. A destroyed support removes its mounted weapon.
7. Stop/restart Play to clear test placements; start a new run to reset persistent castle changes. Do not save Play Mode changes into the scene.

Follow-up checks: outside Play Mode no Game HUD should render. During ballista operation, check that reload state and fire/leave instructions occupy separate rows. Fire at terrain/walls and at a living non-boss: the visible bolt should travel at the slower speed, embed, follow a moving hit body and disappear after 30 seconds or anchor removal. A surviving non-boss should be pushed back without crossing a wall/NavMesh edge, then hold movement briefly before resuming. Attacks are not disabled by this movement lock. End the battle to clear embedded bolts.

Full regression command: `powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/Agent/unity-verify.ps1 -Mode all -SkipDotnet`. Relevant tests: `CannonPlayTests.BallistaBolt_*`, `GameCannonPlayTests.RealBallista_IsSelectable_PersistsById_ArmsAndCanBeManned`.
