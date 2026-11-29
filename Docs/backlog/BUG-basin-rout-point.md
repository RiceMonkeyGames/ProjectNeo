---
id: BUG-basin-rout-point
title: Ally Rout Point Lands On The Single North Wall
status: In Progress
assignee: SeongminHwang
branch: fix/bug-basin-rout-point
area: COMBAT
depends_on: [SIEGE-40, B-8.2, COMBAT-03]
created: 2026-11-29
---

# BUG-basin-rout-point - Ally Rout Point Lands On The Single North Wall

## Scope & Completion Criteria

Registered 2026-11-29 by the user (follow-up from [BUG-basin-retreat-outward](../history/BUG/BUG-basin-retreat-outward.md)): `GameSquadMorale.ComputeRetreatPoint` finds the castle edge farthest from the enemy from the spread of the castle pieces (Q-44, ring castle). On the basin `Game` map (`SIEGE-40`) there is only one north wall row, so the spread has no depth along the enemy axis and the rout point (also the initial `PanicRetreatPoint`) sits on the wall line. `GameMoralePlayTests.사기_0_부대는_지시를_무시하고_퇴각_지점에서_빠지며_결과에_도망으로_남고_다음_준비에_돌아온다` fails (`121.1353` not below the castle centre `121.135269`).

Rule (user decision 2026-11-29): the rout point is a fixed distance (settings asset) behind the innermost wall row, away from the enemy, snapped to the nearest walkable point. Still computed, no scene marker (Q-44).

Done when that test passes and the other `GameMoralePlayTests` still pass.
