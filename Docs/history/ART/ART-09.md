# ART-09 | 2026-12-09 | Art - Artisan Courtyard NPCs and Worksite Visuals

Owner: youngho. Branch: `feature/art-09`. Completed.

## Changes

- Added an `ArtisanDirector` to `Town` in `Assets/_Project/Scenes/Game.unity`. It observes the current run and maintains one presentation-only `TownResident` per effective artisan, including immediate hires and Continue restores.
- Added pure `ArtisanAssignmentRules` for stable mapping of the first N unfinished priority orders, releasing/reassigning slots on cancellation, completion, reorder or headcount changes. `GameConstructionWork.TargetOf` exposes only a live target reference; work progress, clock costs and save data are unchanged.
- Added `ArtisanWorksite`: samples positions beside grid-sized structure footprints at the work elevation, actual support base (subtracting placement elevation), and home ground elevation; checks complete NavMesh paths and chooses the nearest reachable position. Elevated/unreachable sites can use reachable ground near the support; no reachable candidate waits at home and retries. Navigation revisions invalidate cached routes.
- Idle artisans gather near Construction; released workers walk home. At battle start they run to the nearest Town shelter and hide on arrival or timeout. Reward/result phases keep them hidden; next preparation restores them.
- User approved the female Fantasy Kingdom blacksmith, Synty hammer and Crafting-pack work action. Selected `SM_Item_Hammer_01` and `Crafter@Item-Hammer-Wall`; live playback inspection corrected the tool attachment to identity local rotation, and stripped 3 source AnimationEvents from `HammerWall.anim` (`GameArtisanSetup`) to eliminate missing-receiver errors. Created local prefab, controller and looping clip under `Art/Town/Artisans` and visual settings at `Data/GameFlow/Artisans.asset`. Third-party files are untouched by this task.
- Prefab has no colliders or combat actor; visual objects remain below `Visual`. Runtime assembly dependencies respect the existing layer order. All serialized assets were generated/changed through Editor APIs (`GameArtisanSetup` and prefab/SerializedObject APIs).
- Fixed a visual defect reported during manual testing where queuing an unfinished wall tier atop a completed wall removed the lower tier's wooden walkway floor (`CastleKitRules.Collect` now preserves `FloorCell` on the highest completed tier while hiding battlements until the upper tier finishes).

## Verification

- Static code rules: passed, zero violations.
- Final pre-commit full regression (`unity-verify.ps1 -Mode all`): compile passed, EditMode 1234/1234 passed (12.09s), PlayMode 481/481 passed (698.87s, 0 failed/skipped/inconclusive).
- Automated coverage: `ArtisanAssignmentRulesTests` (hire, priority, completion, cancellation, restored order identities, reachable ground fallback); `GameArtisanNpcPlayTests` (hire/Continue roster, collider/actor isolation, repair worksite movement/animation, reorder/cancel/completion, battle shelter/return); `CastleKitRulesTests.UnfinishedUpperWall_KeepsLowerWalkwayFloor_WithoutBattlements`.
- User manual Play Mode verification: passed (including upper-wall construction floor fix and zero AnimationEvent console errors).
- Standalone build: not yet verified.

## Manual verification

1. Open `Assets/_Project/Scenes/Game.unity`, enter Play Mode. Near the Construction NPC, confirm two female artisan workers with goggles/aprons; the original Construction NPC and male smith are still present. Reset: exit Play Mode and reopen Game.
2. Use `F` at the Construction NPC, place three wall pieces on reachable ground, then select the work tab. Confirm two artisans walk toward the two active orders; the third waits. Move the third order to the front and confirm the worker assignments follow the active slots. Allow walking time across the courtyard; work progress still advances only through prep-clock actions.
3. Select `장인 고용` with sufficient gold and an available smithy cap. Confirm a third distinct artisan appears near Construction immediately and takes the waiting order. Cancel an order and confirm its worker releases the site and walks back or takes another active order.
4. Repair a damaged wall or mounted weapon. At arrival, confirm the artisan faces the structure and loops the hammer animation, with the tool visible only while working. Advance preparation time (`T` held for one second in first-person exploration) to finish; confirm the worker releases that site. An unreachable/high worksite must use a reachable support-side fallback or safely wait and retry.
5. Exit construction (`Esc`), hold `B` to start battle. Confirm artisans run to nearby shelter doors and disappear within 25 seconds, remain absent during rewards, and return on the next preparation. They must never appear in combat targeting or allied combat counts.
6. For Continue: start from `Assets/_Project/Scenes/Title.unity` with a test save slot, hire an artisan and leave during preparation through the normal save/quit flow. Continue that slot and confirm the exact hired headcount and pending work assignments return. Keep personal save slots separate from this manual test. Reset: discard/delete only the test slot through Title.

Automated rerun command: `powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/Agent/unity-verify.ps1 -Mode all`. For a targeted investigation use the `ArtisanAssignmentRulesTests` or `GameArtisanNpcPlayTests` filter; run Unity operations sequentially.
