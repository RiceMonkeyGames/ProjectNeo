---
id: SIEGE-43
title: Citizens On The Basin Town Paths
status: In Progress
assignee: SeongminHwang
branch: feature/siege-43
area: SIEGE
depends_on: [SIEGE-40, SIEGE-36]
created: 2026-11-29
---

# SIEGE-43 - Citizens On The Basin Town Paths

## Scope & Completion Criteria

Registered 2026-11-29 by the user (follow-up noted in [SIEGE-40](../history/SIEGE/SIEGE-40.md), found again by `BUG-town-citizens`): `GameBasinSetup` removes the ring-era citizens, so the basin `Game` town has only the six facility NPCs. Place citizens with walk points on the demo town paths (the `TownDirector` / `TownResident` rules from `SIEGE-36` stay), so they stroll in preparation and run indoors at battle start.

Done when the basin town has walking citizens again and `GameTownPlayTests.Preparation_NpcsStandAtTheirDoors_AndCitizensWalkAround` expects them again (it currently expects 0).
