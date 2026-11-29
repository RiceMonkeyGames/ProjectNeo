---
id: QA-basin-build-cell-tests
title: Build Tests Find No Empty Cell On The Basin Grid
status: In Progress
assignee: SeongminHwang
branch: fix/qa-basin-build-cell-tests
area: QA
depends_on: [SIEGE-40]
created: 2026-11-29
---

# QA-basin-build-cell-tests - Build Tests Find No Empty Cell On The Basin Grid

## Scope & Completion Criteria

Registered 2026-11-29 by the user from the full PlayMode run after [BUG-basin-rout-point](../history/BUG/BUG-basin-rout-point.md) (357/399). `GameArtisanWorkTabPlayTests` (3), `GameBuildEconomyPlayTests` (2) and `GameConstructionWorkPlayTests` (3) fail with `빈 칸이 없다.`: their empty-cell helpers search for a free wall cell with the old ring-castle assumptions and find none on the 42 x 12 north wall band.

Done when the helpers pick a valid empty cell on the basin grid and those 8 tests pass.
