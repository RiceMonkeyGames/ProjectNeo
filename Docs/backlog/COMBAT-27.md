---
id: COMBAT-27
title: Over-The-Shoulder Cannon View
status: In Progress
assignee: SeongminHwang
branch: feature/combat-27
area: COMBAT
depends_on: [COMBAT-26]
created: 2026-11-30
---

# COMBAT-27 — Over-The-Shoulder Cannon View

## Scope & Completion Criteria

From Q-85; rules in [Combat](../design/Combat.md), *Perspective & Squad Commanding*.

Manning a cannon in third person shows it from behind, with the current traverse limits and aim (`CannonOperator` uses `FirstPersonCamera` directly today). First person keeps the current view. Leaving the cannon returns to the view in use before. Confirm with the user: camera distance and height. The bow over-the-shoulder view belongs to COMBAT-20.
