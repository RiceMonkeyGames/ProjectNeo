---
id: BUG-north-plain-ground
title: North Battle Plain Feels Wrong Underfoot
status: Waiting
assignee: Unassigned
branch:
area: BUG
depends_on: []
created: 2026-11-30
---

# BUG-north-plain-ground - North Battle Plain Feels Wrong Underfoot

## Scope & Completion Criteria

Registered 2026-11-30 by the user from manual play: on the basin `Game` map, the plain laid out north of the castle wall for the battle looks or behaves wrong when the player walks on it in first person. The exact symptom is not recorded yet.

Next step: when no other session is using the Unity Editor (no compile, Play Mode, or test run in progress), enter Play Mode in `Assets/_Project/Scenes/Game.unity`, walk the north plain, take screenshots, and record the observed symptom and the likely cause here (for example terrain height or seams, collider gaps or steps, grid band visuals, NavMesh coverage, or player grounding). Then decide the fix with the user.

Done when the symptom is described with screenshots, the cause is fixed, and walking the north plain feels normal in Play Mode, with a regression test where the cause is testable.
