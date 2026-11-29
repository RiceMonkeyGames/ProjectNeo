---
id: BUG-town-citizens
title: No Citizens Walk The Basin Town
status: In Progress
assignee: SeongminHwang
branch: fix/bug-town-citizens
area: PREP
depends_on: [SIEGE-40]
created: 2026-11-29
---

# BUG-town-citizens - No Citizens Walk The Basin Town

## Scope & Completion Criteria

Registered 2026-11-29 by the user from the full PlayMode run after [BUG-basin-rout-point](../history/BUG/BUG-basin-rout-point.md) (357/399). `GameTownPlayTests.Preparation_NpcsStandAtTheirDoors_AndCitizensWalkAround` expects 8 citizens and finds 0 on the basin map (`SIEGE-40` noted citizens on demo paths as not registered yet).

Done when the cause is found, the user decides the citizen rule if needed, and the test passes.
