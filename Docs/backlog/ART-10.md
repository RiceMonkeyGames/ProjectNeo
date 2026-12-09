---
id: ART-10
title: Pooled VFX System & Core Combat/Siege Feedback VFX
status: In Progress
assignee: 신용준
branch: feature/art-10
area: ART
depends_on: [Q-84]
created: 2026-11-26
---

# ART-10 — Pooled VFX System & Core Combat/Siege Feedback VFX

## Scope & Completion Criteria

Build a pooled presentation-only VFX spawner and wire core combat and siege visual effects as decided in `Q-84` ([Decisions-Resolved](../plan/Decisions-Resolved.md), [Principles](../workflow/Principles.md), [ArtAssets](../codemap/ArtAssets.md)). Skill and morale VFX are split out to `ART-16`.

### Q-84 Rules

- **Source**: Synty `PolygonParticleFX` (already in `Assets/ThirdParty`). Add small custom URP particles or trails only where the pack has no fit, such as arrow trails. Licensed source prefabs stay unchanged: use copies or variants outside `Assets/ThirdParty`.
- **Hit tone**: sparks on armor and shields, small blood splats on flesh hits; no gore.
- **Starting budget** (stored in ScriptableObjects; tune by play and record final values): at most 96 active effects; per-cue pool caps hit 32, blood 24, explosion 8, dust 12; 0.15s cooldown per unit per cue; hit and blood culled beyond 60m from the camera, explosions and wall/gate collapse beyond 200m; no particle shadows or real-time lights except the cannon muzzle flash.

### Planned Design & Scope

1. **Pooled VFX Infrastructure (`VfxCueDefinition` & `VfxPoolDirector`)**:
   - Data-driven `VfxCueDefinition` ScriptableObjects (prefab, pool cap, per-unit cooldown, max cull distance, auto-return lifetime) plus a global active-effect cap.
   - Zero per-hit GameObject instantiation; all instances stay strictly in presentation layers (`Visual` / dedicated pool root) with no colliders, NavMesh impact, or gameplay-rule coupling.
   - Clean battle-end cleanup matching stuck-arrow cleanup (`ART-05`).

2. **Core Feedback VFX Wiring** (candidate pack prefabs under `PolygonParticleFX`, final picks recorded in [ArtAssets](../codemap/ArtAssets.md)):
   - **Combat**: melee impact sparks (`FX_Impact_Metal_01`, `FX_Sparks_01`) and small blood (`FX_BloodSplat_Small_01`), stagger/poise-break cue (`FX_StarStunned_01`, `COMBAT-04`), arrow trail ribbons (custom trail, `ART-05`), potion heal burst (`FX_Heal_01`, `PREP-04`).
   - **Siege & Castle**: on-cannon fire-ready glow cue (`SIEGE-07` follow-up in [OpenQuestions](../design/OpenQuestions.md)), cannon muzzle flash/smoke (`FX_CannonShot_01`), shell ground/wall explosion (`FX_Explosion_01`, `FX_Impact_Stone_01`), gate/wall hit chips and collapse dust (`FX_Impact_Wood_01`, `FX_ShardRock_Explosion_01`, `FX_Dust_Big_01`).

### Completion Criteria

- EditMode tests verify pool cap/recycling, global cap, cooldown gating, and distance culling rules.
- PlayMode verification in `Game` confirms zero leaked pooled instances across stage transitions and stable frame times during multi-wave combat.
- `Docs/codemap/ArtAssets.md` (and `Docs/codemap/` VFX map) updated; manual visual verification walkthrough provided.
