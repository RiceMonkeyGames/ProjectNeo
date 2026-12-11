# QA-battle-hold-test | 2026-12-11 | QA - Fix BattleHold PlayMode Test

> Purpose: Verification & completion log. | Parent: [history/README](../README.md) | Related: [PERF-playmode-test-speed](../PERF/PERF-playmode-test-speed.md), [AUDIO-04](../AUDIO/AUDIO-04.md)

### 2026-12-11: QA-battle-hold-test - Fix BattleHold PlayMode Test

- Assignee: SeongminHwang. Branch `feature/qa-battle-hold-test` from develop (claim pushed first). Follow-up recorded in AUDIO-04 and PREP-07.
- Problem: `GameFlowPlayTests.BattleHold_CancelsOnReleaseAndStartsOnceAtCurrentWallPose` failed every run (expected `Battle`, was `Preparation`; 5 of 5 runs alone on this PC).
- Cause: `fdbfdb66` (PERF-playmode-test-speed) replaced the 3-second real-time wait for the battle-start hold with a 120-frame wait, and capped `StepUnscaled` at 300 frames. `PreparationInteraction` counts the 1-second hold in real time (`Time.unscaledDeltaTime`), which `Time.captureDeltaTime` does not fix, so a fast Editor ran 120 frames in well under a second and the battle never started; the 300-frame cap could also end `StepUnscaled` before its seconds.
- Fix (test only, `Assets/Tests/PlayMode/GameFlowPlayTests.cs`): `StepUnscaled` now fills its seconds in unscaled time and stops only at a real-clock deadline (seconds + 5s) for a stalled Editor; new `WaitUnscaled(done, seconds)` replaces the 120-frame loop with a 3-second unscaled wait. The test still checks the same things (release cancels the hold, battle starts once, wall pose and camera unchanged, held B does not restart the next stage). The other `BattleHold_*` test uses the same helper.
- Automated: the fixed test passed alone 3 of 3 runs on `develop` code (before the fix: 5 of 5 failures). Full suite `unity-verify -Mode all` (Editor): compile passed, EditMode 1256/1256, PlayMode **496/496** passed.
- Not verified: headless batchmode runs (PERF-playmode-test-speed lists batchmode-only cursor-lock failures that this does not address).
