---
id: QA-basin-battlement-tests
title: Battlement Tests Assume The 26-Cell Wall Ring
status: In Progress
assignee: SeongminHwang
branch: fix/qa-basin-battlement-tests
area: QA
depends_on: [SIEGE-40]
created: 2026-11-29
---

# QA-basin-battlement-tests - Battlement Tests Assume The 26-Cell Wall Ring

## Scope & Completion Criteria

Registered 2026-11-29 by the user from the full PlayMode run after [BUG-basin-rout-point](../history/BUG/BUG-basin-rout-point.md) (357/399). 3 `GameBattlementPlayTests` fail: parapet count expects the 104-cell ring (now 40), a merlon cover check, and a gapped-ring restore test (`KeyNotFoundException` for cell (1, -1)).

Done when the tests check the single north wall (outer faces only) and pass, or a real battlement bug is reported.
