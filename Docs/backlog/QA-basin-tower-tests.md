---
id: QA-basin-tower-tests
title: Tower Tests Find No Wall-Line Spot On The Basin Wall
status: In Progress
assignee: SeongminHwang
branch: fix/qa-basin-tower-tests
area: QA
depends_on: [SIEGE-40]
created: 2026-11-29
---

# QA-basin-tower-tests - Tower Tests Find No Wall-Line Spot On The Basin Wall

## Scope & Completion Criteria

Registered 2026-11-29 by the user from the full PlayMode run after [BUG-basin-rout-point](../history/BUG/BUG-basin-rout-point.md) (357/399). All 4 `GameTowerPlayTests` fail with `No wall-line spot for a tower.`: the spot finder assumes the old ring wall line.

Done when the finder picks a valid two-cell spot on the north wall and the 4 tests pass.
