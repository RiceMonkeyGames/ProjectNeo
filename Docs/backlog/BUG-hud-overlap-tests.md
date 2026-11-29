---
id: BUG-hud-overlap-tests
title: HUD Overlap And Key Toggle Test Failures
status: In Progress
assignee: SeongminHwang
branch: fix/bug-hud-overlap-tests
area: UI
depends_on: [SIEGE-40]
created: 2026-11-29
---

# BUG-hud-overlap-tests - HUD Overlap And Key Toggle Test Failures

## Scope & Completion Criteria

Registered 2026-11-29 by the user from the full PlayMode run after [BUG-basin-rout-point](../history/BUG/BUG-basin-rout-point.md) (357/399). `GameBattlePlayTests.전투_HUD의_부대_단계_상태_조작_영역은_겹치지_않고_건설_안내도_도구를_가리지_않는다`, `GameEnemyIntelPlayTests` (enemy list overlaps `BattleStatus`), 2 `PrepHudPlayTests` and `GameOrganizationPlayTests.편성_키를_다시_누르면_창이_닫힌다` (O key does not close the window).

Done when the cause is found (HUD layout bug or stale test) and the 5 tests pass.
