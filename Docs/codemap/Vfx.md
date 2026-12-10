# Runtime Codemap: Vfx

> Purpose: Class map for the pooled, presentation-only battle VFX (ART-10): the cue data, the budget rules, the pool director, the arrow trail and the flow presenter that wires combat and siege signals to effects. | Parent: [codemap/README](README.md) | Related: [ArtAssets](ArtAssets.md) (applied Synty `PolygonParticleFX` variants), [Principles](../workflow/Principles.md), [Decisions-Resolved](../plan/Decisions-Resolved.md) (Q-84 entry), [Audio](Audio.md) (same pooling pattern)

Base path: `Assets/_Project/Scripts/Runtime/Vfx/` (plus `Runtime/Flow/BattleVfxPresenter.cs`). Assembly: `ProjectNeo.Runtime`. Namespace: `ProjectNeo.Vfx`.

Layer: 1 (with `Core`, `Stats`, `Controls`, `Audio`) in `RuntimeLayeringTests`. The module must not reference `Combat`, `Siege` or `Walls`. The signal wiring that needs those modules lives in `Flow` (layer 7), so the Vfx module itself only knows positions, rotations, cues and the camera.

Rules: effects are presentation only. Pooled effects have no colliders, no NavMesh impact and no gameplay state. Their randomness and timing never feed battle or reward results.

## Module classes

| Folder | Key Classes | Role |
|---|---|---|
| Vfx (pure rules) | `VfxSlotAllocator` | Fixed-slot policy. A per-cue cap recycles that cue's oldest active effect. The global cap (`VfxBudgetSettings.maxActiveEffects`) recycles the overall oldest effect. A new effect is never dropped. |
| Vfx (pure rules) | `VfxSourceCooldownGate` | Per (cue, source) cooldown. A cue from the same source plays only after its cooldown has passed. `Prune` drops expired entries. |
| Vfx (pure rules) | `VfxCullRule` | Camera-distance check: a cue with `cullDistance` > 0 is skipped beyond that distance from the camera. The boundary is inclusive. `cullDistance` 0 means never culled. |
| Vfx (data) | `VfxCueDefinition` | ScriptableObject for one effect cue: `prefab`, `poolCap`, `perSourceCooldownSeconds`, `cullDistance` (0 = no cull), `lifetimeSeconds` (auto-return), `allowLights`. `Create(...)` factory. Out-of-range values are clamped (covered by EditMode tests). |
| Vfx (data) | `VfxBudgetSettings` | ScriptableObject, `ResourcePath = "Vfx/VfxBudgetSettings"`. `maxActiveEffects` (default 96) across all cues. |
| Vfx (data) | `BattleVfxCueSet` | ScriptableObject, `ResourcePath = "Vfx/BattleVfxCueSet"`. Ten cue slots: `blockSpark`, `fleshHit`, `stagger`, `heal`, `cannonMuzzle`, `cannonReady`, `shellExplosion`, `wallCollapse`, `collapseDust`, `gateBreak`. Also `chestHeightFraction` 0.65, `surfaceOffset` 0.05, `overheadOffset` 0.25 (used by the presenter). |
| Vfx (data) | `VfxTrailSettings` | ScriptableObject for the arrow trail: `time` 0.18 s, `width` 0.035 → 0, `minSpeed` 6 m/s. |
| Vfx (runtime) | `VfxPoolDirector` | MonoBehaviour, `DontDestroyOnLoad` singleton. `Instance` / `HasInstance` / `Create(budget)` / `ReturnAllIfPresent()`. `Spawn(cue, pos, rot, source, follow)` runs in this order: prefab check → camera cull (`Camera.main`) → cooldown → allocate or recycle → play. Prewarms `PoolCap` instances under an inactive staging parent. Disables colliders and shadows, and disables lights unless `allowLights`. Sets playOnAwake off and stopAction None. Returns expired effects in `Update`. Calls `ReturnAll` on `activeSceneChanged`. |
| Vfx (runtime) | `VfxProjectileTrail` | `TrailRenderer` driver for the arrow. Emits only while speed is at or above `minSpeed`, so a stuck arrow stops leaving a trail. |
| Flow (runtime) | `BattleVfxPresenter` (`Runtime/Flow/`) | Created by `GameBattleController.Awake` when the cue set loads; exposed as `GameBattleController.Vfx`. Subscribes to the signals below and spawns cues. Holds no gameplay state. |
| Editor | `Editor/VfxSetup` | Menu `ProjectNeo/Setup/Battle VFX (ART-10)`. Idempotent: it fills only empty slots, so re-running does not overwrite tuned values. Builds the budget, the cue set and the cue assets, and the arrow trail through `ApplyArrowTrail()`. |
| Editor | `Editor/ArrowModelSetup` | `Apply()` also re-runs `VfxSetup.ApplyArrowTrail()`, so the arrow trail stays on the projectile prefab. |
| Tests (EditMode) | `VfxPoolRulesTests` (`Assets/Tests/EditMode/`) | Allocator per-cue and global recycling, cooldown gate, cull boundary, value clamps, budget default (96). |
| Tests (PlayMode) | `VfxPoolDirectorPlayTests` (`Assets/Tests/PlayMode/`) | Prewarm and presentation-only (no colliders, shadows or lights unless allowed), `allowLights`, cue-cap recycle without new objects, global cap, expiry, cooldown, culling at 60 m and 200 m, `ReturnAllIfPresent`, scene transitions keep one director and leak no instances. |

## Flow wiring (`BattleVfxPresenter`)

| Signal | Cue | Position and behavior |
|---|---|---|
| `CharacterActor.HitReceivedFrom` (damage dealt) | `fleshHit` (small blood) | Victim's chest point: `Profile.Height` x `chestHeightFraction`, pushed toward the attacker by the body radius. No `CharacterActor` signature change. |
| `PlayerGuard.Blocked` (shield block or parry) | `blockSpark` | Spark at the block point. This is the only spark source for hits, because the game has no armor type. |
| `CharacterActor.Staggered` | `stagger` (stars, loop) | Overhead (`overheadOffset`), follows the actor. |
| `GameConsumables.Used` (heal) | `heal` | On the player or target. |
| `CannonModule.Fired` | `cannonMuzzle` (only cue with lights) | At the muzzle. |
| `CannonShell.Exploded` | `shellExplosion` | At the impact point. |
| Polls `CannonModule.Reload.IsReady` | `cannonReady` (one small burst) | Fires once when reloading finishes during battle, at the muzzle. No spark for the loaded state at battle start. `CannonModule` is not changed. |
| `ConstructionWorld.PieceCollapsing` | `gateBreak` for a gate, else `wallCollapse`; plus `collapseDust` | Debris and dust at the piece. |
| `GameBattleController.FreezeBattle` | — | Calls `VfxPoolDirector.ReturnAllIfPresent()`. |

Arrows: the `Visual/Trail` child of `Assets/_Project/Prefabs/UnitBattlePrototype/StraightProjectile.prefab` carries `VfxProjectileTrail` with `Vfx_ArrowTrail.asset`. The material is `Assets/_Project/Art/Vfx/Materials/Vfx_ArrowTrail.mat`.

## Budget table (Q-84 starting values, ART-10)

Cue assets: `Assets/_Project/Art/Vfx/Cues/`. Prefab variants: `Assets/_Project/Art/Vfx/Prefabs/`. Budget and cue set: `Assets/_Project/Resources/Vfx/`. Source mapping: [ArtAssets](ArtAssets.md) (Applied assets, VFX section).

| Cue | Pool cap | Cooldown per source | Cull distance | Lights |
|---|---|---|---|---|
| `blockSpark` (block / parry) | 32 | 0.15 s | 60 m | no |
| `fleshHit` (damage) | 24 | 0.15 s | 60 m | no |
| `stagger` (loop) | 12 | 0.15 s | 60 m | no |
| `heal` | 4 | — | 60 m | no |
| `cannonMuzzle` | 8 | — | 200 m | yes |
| `cannonReady` | 8 | — | 60 m | no |
| `shellExplosion` | 8 | — | 200 m | no |
| `wallCollapse` | 8 | — | 200 m | no |
| `collapseDust` | 12 | — | 200 m | no |
| `gateBreak` | 8 | — | 200 m | no |

Global cap: `maxActiveEffects` 96 (all cues). "—" means no cooldown is set in the budget. Tune by play and record final values here and in [Decisions-Resolved](../plan/Decisions-Resolved.md).
