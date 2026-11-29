# BUG-town-citizens | 2026-11-30 | PREP - No Citizens Walk The Basin Town

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-11-30: BUG-town-citizens - Town Test Matches The Basin Map Without Citizens

- **Assignee**: `SeongminHwang` | **Branch**: `fix/bug-town-citizens` | **Claim commit**: `47135f7`
- **Cause**: `SIEGE-40` rebuilt the town for the basin map without citizens on paths (noted there as not registered). The test still expected 8 walking citizens. This is a missing feature, not a code bug.
- **Decision (user 2026-11-29)**: fix the test now and register the citizens as a follow-up: [SIEGE-43](../../backlog/SIEGE-43.md).
- **Fix** (test only): `GameTownPlayTests.Preparation_NpcsStandAtTheirDoors_AndCitizensWalkAround` expects 0 citizens (comment points to SIEGE-43) and only runs the walking check when citizens exist.
- **Verification**: `GameTownPlayTests` 2/2. Combined run with the other eight basin test tasks: compile passed, EditMode 1073/1073, PlayMode 399/399.
- **Manual check**: none for this task; citizens come back in SIEGE-43.
