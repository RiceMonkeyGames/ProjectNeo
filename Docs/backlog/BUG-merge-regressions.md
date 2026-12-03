---
id: BUG-merge-regressions
title: PlayMode Regressions From the FLOW-05, SIEGE-41, and Ballista Merges
status: In Progress
assignee: SeongminHwang
branch: fix/bug-merge-regressions
area: SIEGE
depends_on: []
created: 2026-12-03
---

# BUG-merge-regressions — PlayMode Regressions From the FLOW-05, SIEGE-41, and Ballista Merges

- Symptom 1: `GamePrepTimePlayTests` fails `자원 바는 시설 창보다 위에 그린다` (sibling 15, expected 16).
- Cause 1: `f28374a` (ballista, SIEGE-47) `GameHudCleanupSetup.AddMountedControls` appends `MountedWeaponControls` as the last HUD child, after the prep top bar.
- Symptom 2: three `GameWallAccessStairPlayTests` fail (column 14 path partial, column 23 entrance sample, column 23 descent).
- Cause 2: FLOW-05 picked the access stair columns (3, 9, 14, 20, 23) with the pre-SIEGE-41 stair shape; after both merged, the entrances at columns 14 and 23 sit 3-6 m above the town ground in front of them.
- Fix (user choice): insert the mounted controls before the top bar; move the stairs at columns 14 and 23 to nearby columns whose entrance meets level ground.
