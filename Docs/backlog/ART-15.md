---
id: ART-15
title: Boss Models & Art
status: Waiting for Prerequisite
assignee: Unassigned
branch:
area: ART
depends_on: [CONTENT-02]
created: 2026-12-03
---

# ART-15 — Boss Models & Art

## Scope & Completion Criteria

Split from CONTENT-02 on 2026-12-03 (user decision): CONTENT-02 ships the ten-boss roster, behaviors and values on the current placeholder models; this task gives each boss a Synty model.

- Map each of the ten bosses in [MoraleAndWave](../design/MoraleAndWave.md) (Bosses row) to a model from the boss candidates in [AssetCatalog](../codemap/AssetCatalog.md) (FR evil god, barbarian giant, golems, medusa, troll; DF dark lord; GW kings; DG goblin war chief). Confirm the mapping with the user first.
- Apply models, materials and animator controllers under each boss prefab's `Visual` child through an Editor setup script; keep colliders, NavMesh agent size and siege approach data unchanged.
- Show the boss's new behaviors (charge, summon, area freeze from CONTENT-02) with readable animations or FX.
- Done when every boss has its own model in the Game scene, boss tests still pass, and the user confirms in manual play.
