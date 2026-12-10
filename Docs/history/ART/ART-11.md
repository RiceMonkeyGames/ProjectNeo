# ART-11 | 2026-12-10 | Art - Ladder Climb Animation Integration

## Scope and decisions

- Branch: `feature/art-11`; assignee `SeongminHwang`.
- Clips: the ExplosiveLLC Crafting pack is used unchanged from `Assets/ThirdParty` (`Crafter@Climb-Up-Loop`, `Crafter@Climb-Down-Loop`, `Crafter@Climb-Idle`). Reason: the main animation packs (`Synty/AnimationBaseLocomotion`, `Kevin Iglesias/Human Animations`) have no ladder-climb clip (gap noted in ART-03 and ART-04). The Crafting pack is already used by ART-09 (artisan hammer).
- AI fall pose: the same clip the player Fall state uses (`Synty/AnimationBaseLocomotion/Animations/Polygon/Masculine/InAir/A_InAir_FallShort_Masc`). Non-player units only.
- Presentation only: climb durations, single-occupancy FIFO, topple and fall damage are unchanged. Flyer controllers are not changed.
- Climb direction and playback rate come from the measured vertical speed of the actual climb, not from input state alone. The climb pose holds still while the ladder is being pushed.
- Setup: [codemap/ArtAssets](../../codemap/ArtAssets.md) (Animation section).

## Implementation

- Editor: `Editor/LadderClimbAnimationSetup.cs`, menu `ProjectNeo/Setup/Ladder Climb Animation (ART-11)`, idempotent. Adds float parameters `ClimbDirection` (default 0) and `ClimbRate` (default 1) and a base-layer `Climb` state (Simple1D blend on `ClimbDirection`: Down-Loop -1, Climb-Idle 0, Up-Loop +1; state speed `ClimbRate`) to `AC_Unit_Ground_Masc_Melee`, `AC_Unit_Ground_Masc_Bow`, `AC_Player_Melee` and `AC_Player_Bow` in `Assets/_Project/Art/Characters/Animation`. Unit controllers also get a base-layer `Fall` state. The `CAP_*` profiles get the measured climb speeds (up 1.316 m/s, down 0.941 m/s), measured toe reach (`climbReach` 0.331, normalized by humanScale, measured on `PolygonFantasyKingdom/Prefabs/Characters/SM_Chr_Soldier_Male_01`) and `fallPose` (units only). `CharacterModelSetup.Apply` and `PlayerAnimationSetup.Apply` call it at the end.
- Pure rules: `Runtime/Combat/LadderClimbAnimationRules.cs`. `Direction(verticalSpeed, stillSpeed)` (+1/0/-1), `PlaybackRate(...)` (vertical speed / clip speed, clamped 0.5–2.5, 1 when still), `ModelSetback(reach, humanScale, modelScale, surfaceOffset)`.
- Profile: `CharacterAnimationProfile` gains the header "Ladder climb (ART-11)" with `climbUpSpeed`, `climbDownSpeed`, `climbStillSpeed` (0.05), `minimumClimbRate` (0.5), `maximumClimbRate` (2.5), `climbReach`, `climbSurfaceOffset` (0.06) and `fallPose`, plus `HasClimbMotion`, `SetClimbMotion(up, down, reach)` and `SetFallPose`.
- Signals: `CharacterActor.LadderClimbSpeed` / `LadderFacing` / `SetLadderClimb(verticalSpeed, facing)`. `SetOnLadder` resets the speed to 0.
- Reporting: `LadderTraveller.MoveOnLadder` / `Begin` (allies and player) and `SiegeLadderClimber.UpdateClimb` / `BeginClimb` (enemies) report the vertical speed measured from the climb position change, with `-ladder.OutwardWorld` as facing. They report 0 while the ladder is being pushed (`PushProgress > 0`) or the climber is movement-locked.
- View: `CharacterModelAnimator`, while `CharacterActor.IsOnLadder` and the profile has climb motion:
  - cross-fades the base layer to `Climb`, and clears the Action layer to `Empty` (cancels melee-ready, block, sheath swap and bow legs);
  - drives `ClimbDirection` and `ClimbRate` (damped 0.12 s);
  - turns the model to face the wall (`LadderFacing`) and moves only the model outward by `ModelSetback`, so the body does not pass through the ladder board;
  - hides the weapon (in hand or at the hip) and the shield until the ladder is left.
- Hit and stagger reactions are skipped while climbing. On leaving, it returns to locomotion or air states and eases the model back (1.5 m/s). Death mid-climb restores the hidden weapon and plays the death state. Weapon swap on the ladder (player bow or melee) restarts the climb pose with the new controller. Non-player units with `fallPose` show `Fall` while `IFallState.IsFalling`.
- New constants `ClimbState`, `FallState`, `ClimbDirectionParameter`, `ClimbRateParameter`; new property `Climbing`.

## Tests

- EditMode `Assets/Tests/EditMode/LadderClimbAnimationRulesTests.cs`: pure rules `Direction`, `PlaybackRate` and `ModelSetback`.
- PlayMode `Assets/Tests/PlayMode/PlayerAnimationPlayTests.cs` (Game scene player):
  - `Melee_LadderClimb_EntersClimbAndReturnsToLocomotion`
  - `Bow_LadderClimb_HidesBowAndRestoresIt`
- PlayMode `Assets/Tests/PlayMode/SiegePrototypePlayTests.cs`: `Ladder_ClimberAnimatesClimbHangAndFall` on a real ladder (climb, hang during push, Fall while falling, back to locomotion).

## Verification

- Full suite (`unity-verify-local.ps1 -Mode all`, 2026-12-10): EditMode 1252/1252 passed; PlayMode 492/493 passed (results read from `unity command test status` because the wrapper's PlayMode wait timed out). The one failure, `GameBattlePlayTests.전투_HUD의_부대_단계_상태_조작_영역은_겹치지_않고_건설_안내도_도구를_가리지_않는다` (key guide overlaps the build bar), also fails with the ART-11 changes stashed, so it predates this task (UI layout, not animation).
- Visual capture during development confirmed the enemy hangs in front of the ladder board with the sword hidden.
- Not covered: standalone build; first-person ladder view checked only manually.

## Manual verification

1. Unity menu `ProjectNeo/Setup/Ladder Climb Animation (ART-11)` only if the controllers are regenerated (already applied in this branch).
2. Open `Assets/_Project/Scenes/SiegePrototype.unity`, enter Play Mode, and click Start Battle. Watch an enemy raise and climb a ladder:
   - it shows the climbing loop, facing the wall, with the body in front of the ladder board and the sword hidden;
   - it hangs still while allies on top push the ladder (or while you hold F at the top);
   - when the ladder topples, it shows a falling pose, then returns to locomotion after landing;
   - killing a climber with arrows plays a death animation.
3. Open `Assets/_Project/Scenes/Game.unity`, enter Play Mode, and start a battle. Place a squad so allies climb down and up a ladder, or walk the player to a raised ladder:
   - tap F to board, then hold W or S: the climb up and down loops match the movement, and releasing the keys hangs still;
   - in first-person and third-person (if available) views, hands are on the ladder and the weapon is hidden;
   - at the top or bottom the weapon reappears and locomotion resumes;
   - swapping to the bow on the ladder keeps the climb pose with the bow hidden.
4. Stop Play Mode to reset.
