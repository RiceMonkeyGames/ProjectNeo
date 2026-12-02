# ART-14 | 2026-12-02 | Art - Player Directional Locomotion and Air Animation

## Scope and ownership

- Requester/assignee: `신용준`. Branch: `feature/art-14`.
- User requested movement blend spaces, running/jumping motions and bone-layer blending. This pass preserves movement rules, speed, jump height, inputs, attack impact timing and guard timing.
- Completed on user approval (2026-12-02) after reporting the implementation and verification limitations. Earlier shield attachment, weapon draw and first-person bow presentation observations are not claimed as fixed by this pass.

## Remaining presentation observations

These observations came from the earlier COMBAT-21 review and remain outside this approved movement/layer pass:

- The sheathed sword sits opposite the model's empty `Item_SwordSheath`; attack/guard can move it into the hand without a draw motion, and guard can cut attack recovery after impact.
- First-person idle weapons can be out of view; the guarding shield overlaps the bottom-center HUD with little arm visibility. Off-hand equipment shares one shield model, and death does not detach the shield.
- Bow release arm swing, first-person clipping while looking down, and missing string/nocked-arrow motion need a separate presentation pass.

## Changes

- `PlayerAnimationSetup` creates `AC_Player_Melee`, `AC_Player_Bow`, `CAP_Player_Melee`, `CAP_Player_Bow` and `AM_PlayerUpperBody` under `Assets/_Project/Art/Characters/Animation/`. Existing controller/profile GUIDs survive reruns. NPC assets and `Assets/ThirdParty` stay unchanged.
- Ground movement blends idle, eight-direction walk/run and a faster gait ring using model-local velocity and measured source root speeds. Forward fast gait uses the sprint clip; side/back fast gaits accelerate the corresponding run clips. `GaitRate` compensates above the fastest gait speed.
- `PlayerAirAnimation` selects rising jump, falling and brief landing recovery; jump starts immediately even with stale ground contact. Stair contact gaps get grace; suspension resets air history and landing never blocks a new jump.
- Jump uses idle/running/sprinting clips. Landing blends into directional movement. Player crouch now follows its input state. All animation stays below `Visual`; root motion remains disabled.
- The override action layer uses the player upper-body mask. The bow's synced lower-body layer fades away in air/crouch and while moving, preserving the base pose. Existing combat clips and contact offsets remain unchanged.
- The player prefab and bow settings reference the dedicated sets. Player-model rebuilds reapply them, and player-bow setup keeps their references.
- Some source FBXs use a subclip name different from their filename; the loader accepts an unambiguous single non-preview clip while selecting exact names in multi-clip FBXs.

## Verification

- Compile wrapper passed after synchronous Unity import. The initial dotnet check used a stale project file before the new runtime file was imported; after import the dotnet precheck passed.
- Static code-rules check: zero violations. All serialized changes were made through Editor APIs.
- Editor API inspection: dedicated player controller, upper-body mask and all air states connected; no missing MonoBehaviour scripts on the player prefab.
- Game Play Mode: frame advancement and actual jump ascent confirmed (`IsJumping=true`, positive vertical speed, Animator in `Jump`); inspected `Screenshots/ART-14-jump.png` in third person. Temporary preview view preferences use a temporary directory; background-run override restored after Play Mode.
- Full-suite run: dotnet precheck and Unity compile passed; EditMode 1,178/1,178 passed (277.97s). The wrapper reached its 180s PlayMode polling limit while Unity continued the same test run (not rerun). Final PlayMode: 452/453 passed (621.37s). Both `PlayerAnimationPlayTests` passed. The only failure was the unchanged `StackedConstructionPlayTests` automatic 3-tier stair path case (`PathPartial` instead of `PathComplete`). An isolated wrapper rerun (`-Mode play -Filter StackedConstructionPlayTests.<failing test name> -SkipDotnet`) reproduced that failure. Wall/NavMesh code was not changed in ART-14; the root cause is unconfirmed because the baseline branch was not independently tested. New pure tests: `PlayerAirAnimationTests`.
- Manual keyboard feel in both views, shield attachment aesthetics and standalone build are not verified.

## Manual review

1. Open `Assets/_Project/Scenes/Game.unity`, enter Play Mode and click the Game view to capture the cursor. If assets were rebuilt, run `ProjectNeo/Setup/Improve Player Animations (ART-14)` first while stopped.
2. In third person, use `WASD` in forward, side, back and diagonal directions, then hold `Shift`. Feet should use the matching direction and transition into faster running; releasing movement should return to idle without a pose snap.
3. Press `Space` standing, moving and sprinting. Check ascent, falling and landing; move or jump again immediately after landing. Walk down stairs and off a low ledge: brief stair contact loss should not flash a fall pose, while a real fall should.
4. Hold `Ctrl` and move; stand up and resume running. Check that crouching remains a ground pose.
5. Hold `B` to start battle. Use left click attacks and right click guard with a shield equipped while strafing. The upper body should act while the legs keep moving. Swap to the bow with `R`, draw/release, then jump: archery legs should not override the air pose.
6. Toggle first/third person with the configured view key (`Y` by default) and repeat movement, jump, attack, guard and bow checks. Review arm clipping and transitions separately from combat hit timing.
7. Stop Play Mode and reopen `Game.unity` to reset. No scene changes are needed. Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/Agent/unity-verify.ps1 -Mode all` for final regression checks before an approved commit.
