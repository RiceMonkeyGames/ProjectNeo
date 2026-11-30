---
id: SIEGE-45
title: Fill Empty North Wall Cells With Rubble Or A Wall Floor
status: In Progress
assignee: youngho
branch: feature/siege-45
area: SIEGE
depends_on: [SIEGE-40]
created: 2026-11-30
---

# SIEGE-45 - Fill Empty North Wall Cells With Rubble Or A Wall Floor

## Scope & Completion Criteria

Registered 2026-11-30 by the user from manual play on the basin `Game` map (construction view capture): when a wall piece on the north wall band is dismantled (or otherwise removed), the empty cell between the remaining wall pieces shows a hole in the ground. The green build cells sit over a sunken gap with exposed edges along the wall line instead of a closed ground surface.

- Replace the hole with a closed surface that matches the wall line: either a rubble/ruin asset (like the breach ruins of `SIEGE-30`) or a low wall-floor piece from the castle kit without battlements or parapet. Decide which with the user (show both looks), including whether dismantling in preparation and collapse in battle should look the same.
- The surface must stay walkable for units and the player (NavMesh), must not block placing a new piece on that cell, and must be cleared or hidden when a piece is built there again.
- Check the same gap for cells emptied by a fallen wall, bastion or tower, and for the end cells next to the round end towers.

Done when no empty north wall cell shows a hole in the construction view or in first person, the chosen look is recorded in [WallsAndSiege](../design/WallsAndSiege.md), and a Play Mode test checks that a dismantled cell gets the filler and that rebuilding removes it.
