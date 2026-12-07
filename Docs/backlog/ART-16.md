---
id: ART-16
title: Skill & Morale VFX
status: Waiting for Prerequisite
assignee: Unassigned
branch:
area: ART
depends_on: [ART-10]
created: 2026-12-07
---

# ART-16 — Skill & Morale VFX

## Scope & Completion Criteria

Second VFX step split from `ART-10` by `Q-84` ([Decisions-Resolved](../plan/Decisions-Resolved.md)). Reuse the ART-10 pool (`VfxCueDefinition` / `VfxPoolDirector`) and its source, tone and budget rules; source pack `PolygonParticleFX` ([ArtAssets](../codemap/ArtAssets.md)).

- **Active Skills (`COMBAT-06`)**: distinct cast/area/impact visuals for the 6 effect families (area damage, attack buff, enemy slow debuff, heal, morale rally, stagger strike). Candidates: `FX_MagicBlast_01`, `FX_Swirl_01`, `FX_Poison_Purple_01`, `FX_Healing_Cirle_01`, `FX_LevelUp_01`, `FX_Slash_Large_01`.
- **Morale (`COMBAT-03`)**: brief overhead burst/aura cue on squad `Awaken` and `Collapse` triggers. Candidates: `FX_Sparkles_Large_01`, `FX_Smoke_Black_Small_01`.
- Stay within the Q-84 budget; add per-cue caps for the new cues.

### Completion Criteria

- EditMode tests cover the new cue definitions (caps, cooldowns) where rules change.
- PlayMode/manual check in `Game`: each skill family and morale trigger shows its cue, nothing leaks after battle.
- [ArtAssets](../codemap/ArtAssets.md) records the chosen prefabs; manual visual verification walkthrough provided.
