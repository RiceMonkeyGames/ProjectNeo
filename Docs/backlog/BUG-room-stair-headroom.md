---
id: BUG-room-stair-headroom
title: Stair Room Ramp Lift Cuts Headroom Under the Roof
status: In Progress
assignee: SeongminHwang
branch: fix/bug-room-stair-headroom
area: SIEGE
depends_on: []
created: 2026-12-03
---

# BUG-room-stair-headroom — Stair Room Ramp Lift Cuts Headroom Under the Roof

- Symptom: `StackedConstructionPlayTests` 3-storey wall path ends `PathPartial`; the path stops near the top of the first flight in the top stair room.
- Cause: `4f4c294` (SIEGE-46) lifts both ends of the room ramps by one tread; under the roof of the top room the headroom at the landing drops near the 2 m agent height. With the lift at 0 the whole class passes.
- Fix (user choice, option A): keep the lift at the foot of each flight and taper it to zero at the top.
