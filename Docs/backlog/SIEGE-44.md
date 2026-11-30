---
id: SIEGE-44
title: Courtyard Route Up Onto The North Wall
status: In Progress
assignee: youngho
branch: feature/siege-44
area: SIEGE
depends_on: [SIEGE-40]
created: 2026-11-29
---

# SIEGE-44 - Courtyard Route Up Onto The North Wall

## Scope & Completion Criteria

Registered 2026-11-29 by the user (found by `QA-basin-stacked-tests`): on the basin `Game` map no NavMesh path leads from the courtyard to the top of the north wall. The default castle has no stairs and ground stairs can only be built on the grid band north of the wall (outside). The design lets squads deploy onto the wall in preparation ([WallsAndSiege](../design/WallsAndSiege.md), *Inside the castle*), and the design also says stairs from the ground can stand behind the wall in the free-placement area. Decide with the user how allies and the player climb the wall (for example seeded stairs or stair towers behind the wall, or buildable inner stairs) and implement it.

Done when a squad ordered onto the wall walkway from the courtyard walks there, with a Play Mode path test.
