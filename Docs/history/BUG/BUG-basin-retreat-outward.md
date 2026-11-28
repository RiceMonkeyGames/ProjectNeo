# BUG-basin-retreat-outward | 2026-11-28 | SIEGE - Retreating Enemies Walked Back Toward the Basin Wall

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-11-28: BUG-basin-retreat-outward - Retreat Further Outward From the Current Position

- **Assignee**: `SeongminHwang` | **Branch**: `fix/bug-basin-retreat-outward` | **Claim commit**: `589c656`
- **Ownership**: enemy assault is the teammate's area; the user took this fix on 2026-11-28.
- **Cause**: since `SIEGE-40` the basin `Game` map spawns enemies about 35m beyond the build grid's outward edge (spawn cell (29, 19), world z about 213; grid edge about world z 178). Every retreat destination set the outward coordinate to the grid edge minus a margin, so an enemy already past the edge was sent back toward the wall. The Game scene path is `GameBattleController.BeginRetreat` (its own copy of the rule, then `SiegeAttacker.BeginExit`). `SiegeAttackerBrain.TryGetRetreatPoint` (prototype director retreat) and `FlyerBrain.RetreatPoint` had the same rule. Found by [BUG-approach-navmesh-gap](BUG-approach-navmesh-gap.md).
- **Rule (user decision 2026-11-28)**: along the outward axis, go to the farther of the grid edge (minus margin) and a point a fixed distance beyond the current position. Other axes keep the current coordinate. Recorded in [Combat](../../design/Combat.md).
- **Fix**:
  - New pure rule `Siege/SiegeRetreatRules.LocalPoint` (one implementation for all three callers).
  - `GameBattleSettings.RetreatOutwardDistance` (default 10m) for the Game scene. `SiegeSettings.RetreatOutwardDistance` (default 10m) for the brains. New fields use their code defaults, so no asset is edited.
  - `SiegeAttackerBrain.TryGetRetreatPoint`: if the target is off the NavMesh, it steps back toward the enemy (2m steps) until a sample hits, then flees as before if none does. `BeginExit` already falls back to the partial path's last corner.
- **Tests**: new EditMode `SiegeRetreatRulesTests` (7 cases: inside grid goes to the edge, past the edge goes further out, near the edge takes the farther point, the other three directions, negative distance).
- **Verification** (run in the main checkout's open Editor, detached at the work commit, with the user's OK):
  - `GameBattlePlayTests.공성병이_없고_진입로가_없으면_남은_궁수가_퇴각하고_승리한다` now passes (before: the archer ended at z 175.6 from a start of z 218.6). The other 5 `GameBattlePlayTests` failures are the pre-existing ones listed in [BUG-approach-navmesh-gap](BUG-approach-navmesh-gap.md) (removed battle start flag NRE, four deploy/HUD tests).
  - `GameWavePlayTests` 4/4, `GameBossPlayTests` 2/2, `GameStageLoopPlayTests` 1/1, `SiegePrototypePlayTests.ClosedWalls_BreachersGone_RemainingArchersRetreat_AndVictory`, `WallBreakerPlayTests` 8/8, `FlyerSiegePlayTests` 7/7.
  - Full suite: compile passed, EditMode 1068/1068, PlayMode 355/399. The 44 failures are pre-existing layout, HUD, camera and ally-side tests (`StackedConstructionPlayTests` 9, `GameBattlePlayTests` 5 as above, `GameFlowPlayTests` 4, `GameTowerPlayTests` 4, and others). `GameMoralePlayTests.사기_0_부대는_지시를_무시하고_퇴각_지점에서_빠지며_결과에_도망으로_남고_다음_준비에_돌아온다` (ally rout point `121.1353` not below `121.135269`, a float boundary on the basin map) also fails on `develop` at `589c656`. No per-test baseline of the whole suite was taken.
- **Known follow-ups**: the `GameMoralePlayTests` rout point check above (pre-existing, ally side). On older grid-spawn maps an enemy within 10m of the edge now aims up to 10m past it; `BeginExit` / the step-back search snap that to the nearest walkable point.
