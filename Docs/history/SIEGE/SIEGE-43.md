# SIEGE-43 | 2026-11-30 | SIEGE - Citizens On The Basin Town Paths

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-11-30: SIEGE-43 - Citizens On The Basin Town Paths

- **Assignee**: `SeongminHwang` | **Branch**: `feature/siege-43` | **Claim commit**: `538cd3b`
- **Background**: `SIEGE-40` removed the ring-era citizens from the basin `Game` town; `BUG-town-citizens` made the town test expect 0 until this task.
- **Implementation**:
  - `Editor/GameBasinSetup.PlaceCitizens` (also run by `Apply Basin To Game Scene (SIEGE-40)`, and alone by menu `ProjectNeo/Setup/Place Citizens On Basin Town Paths (SIEGE-43)`): groups the active demo brick path pieces (`SM_Prop_Path_Brick*` under `DemoWorld`, south of the wall minus 8m) into 10m cells; a cell with 4+ pieces gives a candidate at the top ground surface of its centre, kept only if that surface is within 1m of the pieces' mean height (drops cells under cliffs, raised paths, or roofs). Picks 14 spread-out points (farthest-point order) as `TownDirector.wanderPoints`, removes old `Citizen_*`, and adds the same eight ring-era citizens (seed 37) on distinct points. Facility NPCs and shelters (NPC door spots) stay unchanged.
  - `Editor/GameTownSetup.AddCitizens` shared by the ring setup and the basin step; `GameBasinSetup.Ground` skips `TownResident` colliders.
  - `GameTownPlayTests.Preparation_NpcsStandAtTheirDoors_AndCitizensWalkAround` expects 8 citizens again, at least as many walk points, every walk point on the NavMesh, and at least one citizen walking.
- **Verification**: compile passed; Play Mode check: all 14 walk points have a complete NavMesh path from the tavern NPC (the first version had one point under a cliff, which led to the 1m height filter); capture shows citizens walking on the cobbled town street. `GameTownPlayTests` 2/2 passed.
