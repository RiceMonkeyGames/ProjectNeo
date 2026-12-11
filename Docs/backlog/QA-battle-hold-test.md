---
id: QA-battle-hold-test
title: Fix BattleHold PlayMode Test
status: In Progress
assignee: SeongminHwang
branch: feature/qa-battle-hold-test
area: QA
depends_on: []
created: 2026-12-11
---

# QA-battle-hold-test — Fix BattleHold PlayMode Test

## Scope & Completion Criteria

`GameFlowPlayTests.BattleHold_CancelsOnReleaseAndStartsOnceAtCurrentWallPose` fails every run (expected `Battle`, was `Preparation`), first recorded in AUDIO-04 and again in PREP-07. Find the cause (likely the 120-frame hold wait added in `fdbfdb66`), fix the test without weakening what it checks (hold cancels on release, battle starts once at the current wall pose), and pass it alone and in the full PlayMode suite.
