---
id: QA-basin-deploy-tests
title: Squad Deploy And Move Tests On The Basin Map
status: In Progress
assignee: SeongminHwang
branch: fix/qa-basin-deploy-tests
area: QA
depends_on: [SIEGE-40]
created: 2026-11-29
---

# QA-basin-deploy-tests - Squad Deploy And Move Tests On The Basin Map

## Scope & Completion Criteria

Registered 2026-11-29 by the user from the full PlayMode run after [BUG-basin-rout-point](../history/BUG/BUG-basin-rout-point.md) (357/399). 3 `GameBattlePlayTests` deploy/command tests fail at line 177 (courtyard destination check), plus `GameSquadMovePlayTests.SquadMove_WaitsForTheCaptainBeforeCompleting` (grunts no longer arrive before the captain) and `GameUnitSpawnPlayTests` (walk toward the squad: 78.94 not below 78.40).

Done when the tests use basin courtyard positions and pass, or real movement bugs are reported.
