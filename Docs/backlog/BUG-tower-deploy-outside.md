---
id: BUG-tower-deploy-outside
title: Squads Cannot Be Deployed On The Outer Half Of A Tower
status: In Progress
assignee: youngho
branch: fix/bug-tower-deploy-outside
area: BUG
depends_on: [SIEGE-24, SIEGE-28]
created: 2026-11-30
---

# BUG-tower-deploy-outside - Squads Cannot Be Deployed On The Outer Half Of A Tower

## Scope & Completion Criteria

Registered 2026-11-30 by the user from manual play: on the basin `Game` map, a 2x2 tower sits in the north wall line with two cells replacing wall cells and two cells sticking out toward the enemy (`SIEGE-24`). When the player orders a squad during preparation to a spot on the outer half of the tower (its roof or rooms north of the wall's outer face), the order is refused with `성 밖에는 부대를 배치할 수 없습니다.`

### Analysis (2026-11-30, code reading; not reproduced in Play Mode)

- The refusal comes from `GamePrepPlacement.CheckDestination` (`Assets/_Project/Scripts/Runtime/Flow/GamePrepPlacement.cs`), which accepts a preparation destination only when `IsInsideCastle(point)` is true.
- On the basin grid (`BuildGridDefinition.CastleBehindSouthEdge`), `IsInsideCastle` returns `local.z <= rect.yMax`, where `rect` comes from `TryInteriorRect`. That rect encloses the colliders of `Wall` and `Gate` pieces only. `Tower` and `Bastion` pieces are skipped.
- So `rect.yMax` is the wall's outer face. The tower's outer row lies one cell (5m) north of that face, and every point on it counts as "outside the castle", even though it is part of the castle and is reached from the walkway through the tower door.
- Design status: [WallsAndSiege](../design/WallsAndSiege.md) *Inside the castle (user, 2026-11-28)* defines inside as "everything south of the wall's outer face". The bastion section says the same limit is accepted for bastions (*Squad orders*: "a bastion top outside them is reached by the player only during preparation; squads fight there in battle normally"). Towers have no such note, and the tower roof is the place the ranged occupant buff (`TowerOccupantBuff`, +20% range and attack) is meant for. So the current behaviour blocks the tower's main use during preparation.

### Decision (user, 2026-12-01)

- Both towers and bastions count as inside: every build cell covered by a finished `Tower` or `Bastion` accepts preparation orders (roof and room floors). This revises the 2026-11-22 bastion rule.
- The whole footprint cells count; ground outside the footprint (in front of the tower or bastion and in front of wall cells) stays outside.

### Open before start (ask the user) - answered above

- Should the outer half of a tower count as inside (preparation deployment allowed on its roof and rooms)? Should bastion tops be included as well, which would revise the 2026-11-22 bastion rule?
- Should only the walkable tower area count (roof and room floors), and the ground in front of the tower stay outside?

### Likely fix (once decided)

- In `GamePrepPlacement`, treat points inside the footprint of a finished `Tower` (and `Bastion`, if decided) as inside, for example by checking the build cell under the point and its top piece, instead of only widening `rect` (widening the rect would also open the ground in front of other wall cells).
- Keep `TryGetInteriorCorners` (map marker) unchanged unless the user wants the marker to show tower cells.

Done when the decision is recorded in [WallsAndSiege](../design/WallsAndSiege.md), a squad can be ordered onto the tower roof during preparation (and bastions, if decided), the ground in front of the wall still refuses, and a PlayMode test covers it (Game scene, tier 2 tower via `CastleTierTestSupport.Raise`).
