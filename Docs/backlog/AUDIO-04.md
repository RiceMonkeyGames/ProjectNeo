---
id: AUDIO-04
title: Sound Asset Import & SFX Replacement
status: In Progress
assignee: youngho
branch: feature/audio-04
area: AUDIO
depends_on: [AUDIO-02]
created: 2026-12-10
---

# AUDIO-04 — Sound Asset Import & SFX Replacement

## Scope & Completion Criteria

Add the newly bought sound packs to the project and replace the free CC0 clips and placeholders wired in `AUDIO-02` ([codemap/Audio](../codemap/Audio.md)) with better-matching clips from them.

### New Sound Packs

- `Book of the Dead - URP` (Infinity PBR): `New Content/Audio/Battle Sound Library` (about 3,800 clips; combat, weapons, battle).
- `User Interface Dark Fantasy`: `AUDIO/` (about 390 clips; clicks, equip, notification, pickup/place, success/bonus/fail, swipe/whoosh).
- Moving the pack files into the `Assets/ThirdParty` submodule is done by the user, not by this task's agent work.

### Planned Scope

1. **Asset placement**: after the user moves the packs into `Assets/ThirdParty`, confirm the clips import and the submodule pointer is updated in the main repository.
2. **SFX replacement**: re-point `SfxCue` definitions in the `SfxCueSet` to the new clips, starting with the `AUDIO-02` placeholders (squad order chimes, morale bell stingers) and weak CC0 matches (melee hits, projectile, siege, UI hover/click).
3. **Gaps from AUDIO-02** (optional, only if suitable clips exist): cannon barrel swivel, smithy equipment upgrade, unlock screen, Voice bus shouts.
4. **Docs**: record the new pack sources and the cue-to-clip mapping in [codemap/Audio](../codemap/Audio.md) (Asset sourcing).

### Out of Scope

- BGM playback (`AUDIO-03`).
- Non-audio content in the packs (models, materials, UI art from `Magic Pig Games (Infinity PBR)` shared files).

### Completion Criteria

- Every `SfxCue` resolves to a clip with no missing references (`ProjectNeo/Setup/Sound Effects` reports none missing).
- `SfxCueSetTests` and `SfxMassBattlePlayTests` pass; full suite run once before commit.
- Manual listening checklist provided (Title UI, Preparation, Battle combat/siege/squad cues).
