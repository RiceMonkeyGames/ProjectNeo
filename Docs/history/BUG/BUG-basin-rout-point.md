# BUG-basin-rout-point | 2026-11-29 | COMBAT - Ally Rout Point Landed On the Single North Wall

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-11-29: BUG-basin-rout-point - Rout Point Behind the Innermost Wall Row

- **Assignee**: `SeongminHwang` | **Branch**: `fix/bug-basin-rout-point` | **Claim commit**: `a723176`
- **Cause**: `GameSquadMorale.ComputeRetreatPoint` (Q-44) took the castle pieces' spread and moved from its middle to the edge farthest from the enemy, then `RetreatInset` (9m) back inward. That fit the old ring castle. On the basin `Game` map (`SIEGE-40`) there is one north wall row, so the spread has no depth along the enemy axis and the point sat on the wall line (z `121.1353`, same as the castle centre). Routing and panicking allies ran to the wall, next to the enemy. Found as a pre-existing failure during [BUG-basin-retreat-outward](BUG-basin-retreat-outward.md).
- **Rule (user decision 2026-11-29)**: a fixed distance behind the innermost wall row, away from the enemy, at the middle of the wall's width, snapped to the nearest walkable point. Still computed, no scene marker. Recorded in [MoraleAndWave](../../design/MoraleAndWave.md).
- **Fix**:
  - New pure rule `Morale/RoutPointRules.FlatPoint`.
  - `MoraleSettings.retreatInset` is replaced by `retreatBehindWall` (default 20m). The field is new, so the code default applies; `Data/GameFlow/Morale.asset` keeps a stale `retreatInset: 9` line until it is next saved in the Editor (no hand edit).
  - The NavMesh snap radius is a fixed 10m (was inset + 5m).
- **Tests**: new EditMode `RoutPointRulesTests` (4 cases: single north wall, deep wall band uses the innermost row, other outward axis, zero direction and negative distance).
- **Verification** (main checkout's open Editor, detached at the work commit):
  - `GameMoralePlayTests` 13/13, including `사기_0_부대는_지시를_무시하고_퇴각_지점에서_빠지며_결과에_도망으로_남고_다음_준비에_돌아온다` (failed on `develop` before).
  - Full suite: compile passed, EditMode 1072/1072, PlayMode 357/399. The 42 failures are a subset of the classes failing at [BUG-basin-retreat-outward](BUG-basin-retreat-outward.md) (layout, HUD, camera and deploy tests: `StackedConstructionPlayTests` 9, `GameBattlePlayTests` 5, `GameFlowPlayTests` 4, `GameTowerPlayTests` 4, and others). `GameMoralePlayTests` dropped out of the list; `SquadCommandPlayTests` also passed this run.
- **Not verified**: whether a routing squad can actually walk from the wall to the new point (the Play Mode test warps units there). Manual check: in `Assets/_Project/Scenes/Game.unity` start a battle, drop one squad's morale to 0, and watch it run south into the town and vanish on arrival (or after 20s).
