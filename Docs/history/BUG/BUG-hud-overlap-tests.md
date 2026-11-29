# BUG-hud-overlap-tests | 2026-11-30 | UI - HUD Overlap And Key Toggle Test Failures

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-11-30: BUG-hud-overlap-tests - HUD Tests Follow The UI-13 Battle HUD

- **Assignee**: `SeongminHwang` | **Branch**: `fix/bug-hud-overlap-tests` | **Claim commit**: `a70eb75`
- **Cause**: stale tests. They still expected the pre-UI-13 battle HUD (top-right `BattleStatus` box, squad list and help text). UI-13 battle HUD option A replaced it with the battle status board (`BattleStatusHud` header and chips) and keeps the squad cards and key guide in battle. The organization O-key case lost key input when the Editor window was not focused. No HUD layout bug was found.
- **Fix** (test only):
  - `GameBattlePlayTests` battle HUD case: the board is showing, the old `BattleStatus` box is hidden, squad cards and `KeyListHud` show, and `HeaderArea`, `ChipArea`, the card area and the guide area do not overlap.
  - `GameEnemyIntelPlayTests`: the enemy list in battle must not overlap the cards, `HeaderArea` or `ChipArea` (new `AssertNoOverlapRects`).
  - `PrepHudPlayTests`: in battle the resource bar hides, the cards stay and the board shows; in construction the key guide shows.
  - `GameOrganizationPlayTests` O-key case runs inside `FocusIndependentInputScope`.
- **Verification**: all 5 listed cases pass. Combined run with the other eight basin test tasks: compile passed, EditMode 1073/1073, PlayMode 399/399.
- **Manual check**: none needed (test-only change).
