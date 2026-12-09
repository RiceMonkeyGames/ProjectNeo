---
id: TOOL-split-combat-siege-files
title: Split Large Combat, Siege & Walls Files
status: In Progress
assignee: 신용준
branch: feature/tool-split-combat-siege-files
area: TOOL
depends_on: [TOOL-runtime-layering]
created: 2026-12-09
---

# TOOL-split-combat-siege-files — Split Large Combat, Siege & Walls Files

## Scope & Completion Criteria

Split from `Q-79` ([Decisions-Resolved](../plan/Decisions-Resolved.md)). Same rules as `TOOL-split-flow-run-files`, for the combat-side files. Agree the split plan and timing with the teammate who works on enemy assault/combat before claiming (these files change often on their branches). Sizes on 2026-12-09:

- `Combat/UnitCombatAI.cs` (~1610 lines)
- `Siege/SiegeAttackerBrain.cs` (~1520 lines)
- `Walls/CastleKitRules.cs` (~1070 lines)
- `Walls/CastleKitDresser.cs` (~780 lines)
- `Walls/ConstructionWorld.cs` (~720 lines)

### Completion Criteria

- No behavior change: full suite passes; manual run `Game` battle with melee, ranged, ladder and cannon attackers, plus wall building.
- No new per-frame allocations in AI paths (see `PERF-ai-alloc-and-split` history).
- [codemap](../codemap/README.md) leaves updated for moved classes.
