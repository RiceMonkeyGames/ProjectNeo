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

**Decisions (user, 2026-11-30)**:
1. Fixed stairs behind the north wall instead of player-built stairs: placed automatically about every 40m (8 cells) along the wall, on the town side.
2. Each stair fits the uneven ground behind the wall: it climbs from the local ground height to the walkway of the wall cell it joins.
3. A stair collapses together with the wall cell it is connected to.
4. The stairs use the L-shaped and U-shaped wooden switchback stairs already used inside wall stair rooms and towers (`SIEGE-27`, `SIEGE-29`), not the straight player stair.
5. When no stair connected to the wall is left: AI units on the wall top first walk along the remaining walkway to a remaining stair or the gatehouse; only when no such path exists do they jump down to the town side and take the existing fall damage (none up to 1m, then 6 per metre). Allies get this in this task; giving enemies the same rule touches the enemy assault code owned by the teammate and is coordinated with them. The player keeps walking off walls with no fall damage.

Settled during implementation (2026-11-30): the stair comes back when its wall cell is rebuilt; stairs stand behind columns 5, 13, 21, 30 and 38. Details in [WallsAndSiege](../design/WallsAndSiege.md).
