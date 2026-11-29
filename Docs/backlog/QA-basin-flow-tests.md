---
id: QA-basin-flow-tests
title: Game Flow Tests Assume The Old Map And Battle Start Flag
status: In Progress
assignee: SeongminHwang
branch: fix/qa-basin-flow-tests
area: QA
depends_on: [SIEGE-40]
created: 2026-11-29
---

# QA-basin-flow-tests - Game Flow Tests Assume The Old Map And Battle Start Flag

## Scope & Completion Criteria

Registered 2026-11-29 by the user from the full PlayMode run after [BUG-basin-rout-point](../history/BUG/BUG-basin-rout-point.md) (357/399). 4 `GameFlowPlayTests` (default castle closed by outer walls: 345 vs 210; wide-map build camera reset (135, 61) vs (135, 60); construction wheel steps 20 vs 15; construction station opens with F: null) and `GameBattlePlayTests.기존_깃발은_즉시_시작하지_않고_전투_시작_후_먼_들판의_적이_성을_향해_온다` (NRE: `SIEGE-40` removed `BattleStartStation` on basin grids).

Done when the tests follow the basin map and pass, or real flow bugs are reported.
