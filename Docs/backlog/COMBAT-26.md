---
id: COMBAT-26
title: Third-Person View & First-Person Toggle
status: In Progress
assignee: SeongminHwang
branch: feature/combat-26
area: COMBAT
depends_on: []
created: 2026-11-30
---

# COMBAT-26 — Third-Person View & First-Person Toggle

## Scope & Completion Criteria

From Q-85; rules in [Combat](../design/Combat.md), *Perspective & Squad Commanding*.

- Third person is the default in preparation and battle; a rebindable key switches to first person (both the existing `ThirdPersonCamera` and `FirstPersonCamera` derive from `PlayerViewCamera`).
- Camera collision keeps walls, gates and ladders from hiding the player. The head and body show in third person and follow the current rules in first person.
- Melee facing, skill aim, squad move targets, formation drag and `F` interaction aim from the crosshair correctly in both views.
- Replace direct `FirstPersonCamera` references where needed (`GamePhaseView`, `SiegeDirector`, `WallCommandSandbox`). Cannon use is COMBAT-27; until it is done, manning a cannon keeps working as today.
- Update the first-person wording in `AGENTS.md`, `Docs/design/` and the affected tests when the view ships. Stuck arrows on the player ([Combat](../design/Combat.md), ART-05) need a rule for third person.
- Confirm with the user: toggle key, camera distance and shoulder side, whether the chosen view is remembered, crouch view, and stuck arrows on the player.

Done when both views are playable from preparation through battle with manual play and Play Mode tests.
