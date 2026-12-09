---
id: TOOL-runtime-layering
title: Runtime Module Layering, Dependency Test & Leftover Cleanup
status: In Progress
assignee: SeongminHwang
branch: feature/tool-runtime-layering
area: TOOL
depends_on: []
created: 2026-12-09
---

# TOOL-runtime-layering — Runtime Module Layering, Dependency Test & Leftover Cleanup

## Scope & Completion Criteria

Split from `Q-79` ([Decisions-Resolved](../plan/Decisions-Resolved.md)). Keep the single `ProjectNeo.Runtime` assembly; break module cycles by moving shared types down and guard the order with an EditMode test.

**Layer order** (a module may reference its own layer and lower layers only; namespaces `ProjectNeo.<Module>` under `Assets/_Project/Scripts/Runtime/`):

1. `Core`, `Stats`, `Controls`, `Audio`
2. `Economy`, `Meta`, `Characters`, skill definitions
3. `Combat`, `Squads`
4. `Walls`, `Stages`, `Facilities`, `Morale`, skill runtime (`Skills`)
5. `Siege`
6. `Run`
7. `Flow`, `UI`, `Town` (top app layer; references inside this layer are allowed both ways)

**Upward references found on 2026-12-09** (fix each by moving the shared type down, moving the file up, or an interface/event):

- `Run` -> `Flow`: `BattleResult.cs`, `RunUnitBinding.cs`, `StageReward.cs` (Flow types such as `BattleOutcome`).
- `Morale` -> `Flow`/`Run`: `GameSquadMorale.cs` (likely belongs in `Flow`).
- `Characters` -> `Combat`: `PlayerInputController.cs`; `Characters` -> `Skills`: `Character.cs`, `HeroDefinition.cs`.
- `Combat` -> `Walls`: `ImpactMotion.cs`.
- `Economy` -> `Combat`: `ItemDefinition.cs`.
- `Stages` -> `Siege`: `EncounterPlan.cs`.
- Recheck the full matrix at start; other branches may have added references.

**Cleanup**:

- Delete the empty `Runtime/Enemies/` folder (enemy code lives in `Siege`).
- Remove `Assets/_Project/Scenes/SampleScene.unity` from Build Settings, then delete it and `Assets/Settings/SampleSceneProfile.asset` (Editor APIs only; check nothing else references the profile).
- Update [codemap](../codemap/README.md) leaves to match the current folders and the layer order.

### Completion Criteria

- New EditMode test scans `Runtime` sources (or reflection over the assembly) and fails on any reference that breaks the layer order; it passes.
- No behavior change: full suite (`Tools/Agent/unity-verify.ps1 -Mode all`) passes; manual smoke run `Title` -> `Game` -> one battle -> result.
- Move/rename `.cs` files with their `.meta` via Editor APIs or `git mv` of both so GUIDs survive (no broken script references in scenes or prefabs).
- Coordinate timing with in-progress branches (`FLOW-05`, `UI-14` on 2026-12-09) before moving shared files.
