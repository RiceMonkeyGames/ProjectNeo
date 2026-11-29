# QA-basin-battlement-tests | 2026-11-30 | QA - Battlement Tests Assume The 26-Cell Wall Ring

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-11-30: QA-basin-battlement-tests - Battlement Tests On The Single North Wall

- **Assignee**: `SeongminHwang` | **Branch**: `fix/qa-basin-battlement-tests` | **Claim commit**: `950a27b`
- **Cause**: stale tests written for the ring castle. No battlement bug was found.
- **Fix** (`GameBattlementPlayTests`, test only):
  - The parapet case counts the buildable wall-row cells (all pieces at level 0) and expects `BuiltCount` to equal the castle cell count.
  - The merlon cover case uses the widest full `Merlon` collider instead of the first one, which can be a half merlon.
  - The gapped-ring restore case is replaced by `GappedNorthWall_KeepsTheSameFaces_AfterPreparationAndRestore` (gap at x 10-11; the neighbours keep only their North face, and no South faces appear).
- **Verification**: `GameBattlementPlayTests` 7/7. Combined run with the other eight basin test tasks: compile passed, EditMode 1073/1073, PlayMode 399/399.
- **Manual check**: none needed (test-only change).
