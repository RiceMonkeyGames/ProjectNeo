---
id: TOOL-split-flow-run-files
title: Split Large Flow & Run Files
status: In Progress
assignee: youngho
branch: feature/tool-split-flow-run-files
area: TOOL
depends_on: [TOOL-runtime-layering]
created: 2026-12-09
---

# TOOL-split-flow-run-files — Split Large Flow & Run Files

## Scope & Completion Criteria

Split from `Q-79` ([Decisions-Resolved](../plan/Decisions-Resolved.md)). Break the largest game-flow files into smaller classes by responsibility (pure rules vs scene wiring vs UI glue, per [Principles](../workflow/Principles.md)). Sizes on 2026-12-09:

- `Flow/GameFacilities.cs` (~1150 lines)
- `Run/RunState.cs` (~970 lines)
- `Flow/GameEquipment.cs` (~850 lines)
- `Flow/GameBattleController.cs` (~770 lines)
- `Flow/GamePerkWindow.cs` (~720 lines)

Rules: one class per file; prefer extracting real collaborators over `partial` classes; keep serialized field names and `[FormerlySerializedAs]` so scene/prefab data survives; keep the `TOOL-runtime-layering` order.

### Completion Criteria

- No behavior change: full suite passes; manual run `Title` -> `Game` -> prep (facilities, equipment, perks) -> battle -> result.
- [codemap](../codemap/README.md) leaves updated for moved classes.
