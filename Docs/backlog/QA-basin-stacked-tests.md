---
id: QA-basin-stacked-tests
title: Stacked Construction Tests Expect Stairs In The Default Castle
status: In Progress
assignee: SeongminHwang
branch: fix/qa-basin-stacked-tests
area: QA
depends_on: [SIEGE-40]
created: 2026-11-29
---

# QA-basin-stacked-tests - Stacked Construction Tests Expect Stairs In The Default Castle

## Scope & Completion Criteria

Registered 2026-11-29 by the user from the full PlayMode run after [BUG-basin-rout-point](../history/BUG/BUG-basin-rout-point.md) (357/399). All 9 `StackedConstructionPlayTests` fail in `SetUp` (`Sequence contains no matching element`): the setup takes the stairs definition from a placed `Stairs` piece, and the basin default castle has none.

Done when the setup gets its piece definitions without relying on the old default castle and the 9 tests pass (or any real stacking bug they expose is reported).
