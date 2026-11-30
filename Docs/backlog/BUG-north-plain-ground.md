---
id: BUG-north-plain-ground
title: North Battle Plain Feels Wrong Underfoot
status: Pending Decision
assignee: Unassigned
branch:
area: BUG
depends_on: []
created: 2026-11-30
---

# BUG-north-plain-ground - North Battle Plain Feels Wrong Underfoot

## Scope & Completion Criteria

Registered 2026-11-30 by the user from manual play: on the basin `Game` map, the plain laid out north of the castle wall for the battle looks or behaves wrong when the player walks on it in first person.

### Analysis (2026-11-30, Play Mode on `Assets/_Project/Scenes/Game.unity`)

Method: the player was teleported onto the build band (grid-local z 5-60 m, north of wall row 0) and captured with the first-person camera and a free camera. The visible ground height was then compared with the physics hit on a 10 m x 5 m sample grid (239 samples).

- **Walk surface**: everywhere on the band the player, the squads and the NavMesh stand on the hidden flat slab `ConstructionWorld/Geometry/Ground` (box 210 x 60 m, top y = -17.73, renderer off). `GameBasinSetup.Build` sets this up, and [SIEGE-42](SIEGE-42.md) states the flat plane is intentional (collision, NavMesh and placement stay on the slab).
- **Visible surface**: the visible field is the bumpy FK `SM_Generic_Ground_01/03/05` tiles under `Geometry/ApproachGround`. Their `MeshCollider`s are disabled. Measured gap (visible top minus walk surface):
  - East of the gate road (grid-local x ~115-205 m, z >= 20 m): the grass sits +0.8 to +1.4 m above the slab. The player and units sink into the ground up to the knees or shoulders, and the first-person eye is close to the grass.
  - West part near the wall (x ~5-95 m, z 5-20 m): the grass sits 0.2 to 1.0 m below the slab. The player and units visibly float above the ground.
  - The gate road strip (x ~105-120 m) matches the slab (0.0).
  - 123 of 239 samples are more than 0.25 m above the slab and 39 are more than 0.25 m below it.
- **Leftover colliders**: a few old `Geometry/DemoWorld/Other/SM_Generic_Ground_07 (8)/(9)` meshes still have enabled colliders that poke up to ~1.2 m through the slab (around x 105 m and 180 m, z 12-22 m). They form real bumps on the flat slab that do not line up with the grass around them.
- The visible field beyond the band (z > 60 m) is followed by the hidden `ApproachBridge` collision mesh, so it is not affected.

Screenshots (from the analysis session, not committed): `east_3rd_person` (player buried to the shoulders), `west_3rd_person` (player floating with a detached shadow), `east_fp_north` (first-person eye at grass level), `overview`.

### Open Decision (ask the user)

How the visible field and the walk surface should match on the build band:

- A. Flatten the visual field over the band to the slab height (for example, flatten or replace the `ApproachGround` tiles inside the band with a gently varied surface within a few centimetres). This keeps the flat grid, placement and NavMesh, and also resolves [SIEGE-42](SIEGE-42.md).
- B. Make collision follow the visible field (a height-following hidden mesh like `ApproachBridge` over the band). The ground feels natural, but this conflicts with the flat build plane rule in SIEGE-42 (wall and stair placement, grid lines, NavMesh per cell).
- C. Hybrid: clamp the visual tiles to within about +-0.15 m of the slab and keep the slab as collision.

In every option, disable or remove the leftover `DemoWorld` ground colliders that poke through the slab.

Done when the visible ground and the walk surface agree on the whole band (sample gap within about +-0.15 m), the player and squads neither sink nor float in Play Mode, and a regression test samples the band (visible surface vs physics hit).
