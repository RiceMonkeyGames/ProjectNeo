# ART-10 | 2026-12-10 | Art - Pooled VFX System & Core Combat/Siege Feedback VFX

## Scope and decisions

- Branch: `feature/art-10`; assignee `신용준`. Follows `Q-84` ([Decisions-Resolved](../../plan/Decisions-Resolved.md)): Synty `PolygonParticleFX` only, with a small custom URP trail for arrows. Skill and morale VFX are split out to `ART-16`.
- User decisions (2026-12-09):
  - Hit tone: a block or parry by the player shield shows sparks (`PlayerGuard.Blocked`); any hit that deals damage shows small blood (`CharacterActor.HitReceivedFrom`). Not chosen: an armored flag on unit data, or sparks and blood together.
  - Hit position: effects spawn at the victim's chest height (`Profile.Height` x fraction), pushed toward the attacker by the body radius. `CharacterActor` signatures are unchanged. Not chosen: adding a hit point to `ReceiveDamage` and the hit events.
  - Full budget: when all 96 slots are in use, the oldest active effect is recycled. New effects are never dropped.
  - Cannon fire-ready: one small spark burst at the muzzle when reloading finishes during battle (`FX_Sparks_01`), polled by the presenter without changing `CannonModule`. No spark for the loaded state at battle start. Not chosen: a persistent ready glow, or deferring it with the fire-ready audio. This resolves the SIEGE-07 VFX follow-up in [OpenQuestions](../../design/OpenQuestions.md).

## Implementation

- Pooled VFX module `Runtime/Vfx/`: `VfxSlotAllocator`, `VfxSourceCooldownGate`, `VfxCullRule` (pure rules); `VfxCueDefinition`, `VfxBudgetSettings`, `BattleVfxCueSet`, `VfxTrailSettings` (ScriptableObjects); `VfxPoolDirector` (`DontDestroyOnLoad` pool, prewarmed, no colliders, shadows or lights unless allowed); `VfxProjectileTrail`. Layer 1 in `RuntimeLayeringTests`. Details: [codemap/Vfx](../../codemap/Vfx.md).
- Flow wiring `Runtime/Flow/BattleVfxPresenter.cs`, created by `GameBattleController.Awake` when the cue set loads. It hooks the hit, block, stagger, heal, cannon, shell, wall and gate signals. `GameBattleController.FreezeBattle` returns all pooled effects.
- Runtime changes outside the VFX folders: new `PlayerGuard.Blocked` event, `GameBattleController` hooks (Awake and FreezeBattle), and the `RuntimeLayeringTests` entry for the Vfx layer.
- Editor: `Editor/VfxSetup.cs`, menu `ProjectNeo/Setup/Battle VFX (ART-10)`, idempotent (fills only empty slots). `ArrowModelSetup.Apply()` re-runs `VfxSetup.ApplyArrowTrail()`.
- Assets: Synty `PolygonParticleFX` variants in `Assets/_Project/Art/Vfx/Prefabs`, cue assets in `Assets/_Project/Art/Vfx/Cues`, budget and cue set in `Assets/_Project/Resources/Vfx`. Arrow trail: `Visual/Trail` child on `Assets/_Project/Prefabs/UnitBattlePrototype/StraightProjectile.prefab`, material `Assets/_Project/Art/Vfx/Materials/Vfx_ArrowTrail.mat`, settings `Assets/_Project/Art/Vfx/Vfx_ArrowTrail.asset`. Synty originals in `Assets/ThirdParty` are unchanged. Mapping: [codemap/ArtAssets](../../codemap/ArtAssets.md).
- Budget (starting values; tune by play and record final values in the codemap): block spark 32, blood 24, stagger 12, heal 4, cannon muzzle 8 (only cue with lights), cannon ready 8, explosion 8, wall collapse 8, collapse dust 12, gate break 8. Cooldown 0.15 s per source for block spark, flesh hit and stagger. Culled beyond 60 m for hit, blood, stagger, heal and cannon ready; beyond 200 m for muzzle, explosion, collapse and gate.
- Develop compile fix, committed separately: `05af527` (`fix: restore develop compile after combat/siege file split merge`). It adds `CastleKitGateAnimator.SnapPortcullis` and calls it from `CastleKitDresser`, because the portcullis field moved during the file split. This is not part of the ART-10 commit.

## Tests

- EditMode `Assets/Tests/EditMode/VfxPoolRulesTests.cs`: allocator per-cue and global recycling, cooldown gate, cull boundary, clamps, budget default 96.
- PlayMode `Assets/Tests/PlayMode/VfxPoolDirectorPlayTests.cs`: prewarm and presentation-only, `allowLights`, cue-cap recycle without new objects, global cap, expiry, cooldown, culling at 60 m and 200 m, `ReturnAllIfPresent`, scene transitions keep one director and leak nothing.

## Verification

- Compile: passed.
- Full suite (`unity-verify.ps1 -Mode all`, 2026-12-10): EditMode 1244/1244 passed; PlayMode 487/487 passed (results read from `unity command test status` because the wrapper's PlayMode wait timed out before the run ended).
- Not covered: standalone build; tuned final budget values; frame-time check during multi-wave combat.

## Manual verification

1. Open `Assets/_Project/Scenes/Game.unity` and enter Play Mode.
2. Raise the shield against an enemy attack: a block or parry shows sparks at the shield.
3. Take damage from an enemy: a small blood splat appears at chest height, toward the attacker. No blood on a blocked hit.
4. Get an enemy staggered: stars show above its head and follow it.
5. Use a healing potion (consumables): a heal effect shows on the player.
6. Fire the cannon: a muzzle flash shows, and a shell explosion shows where the shell lands. When the reload finishes, one small spark shows at the muzzle. No spark at battle start.
7. Let a wall or gate collapse (or break the gate): debris and dust show at the piece.
8. Shoot arrows: each arrow has a short pale trail that stops when the arrow sticks.
9. Stop Play Mode to reset. Leftover effects should be gone after the battle freezes.
