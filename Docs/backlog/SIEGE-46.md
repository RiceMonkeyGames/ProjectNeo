---
id: SIEGE-46
title: Remaining Castle Kit Module Audit
status: In Progress
assignee: 신용준
branch: feature/siege-46
area: SIEGE
depends_on: [SIEGE-38, SIEGE-41]
created: 2026-12-01
---

# SIEGE-46 - Remaining Castle Kit Module Audit

## Scope & Completion Criteria

Carry forward the uncompleted module audit from [SIEGE-41](../history/SIEGE/SIEGE-41.md). That task implemented and reviewed the fixed town-to-wall access stairs; it did not verify every castle kit module.

- Audit wall panels and accents, half panels, floors, battlements/crenellations, caps and pillars, corner turrets, gate frame/portcullis, walkway and corner stairs, stair rooms, tower storeys/roofs, breach/collapse pieces, and rubble on the 5m kit/grid.
- Check source proportions and undistorted textures, pivots and seams, gaps and z-fighting, material maps (`UrpMaterialCopy`), and collision/navigation against visible surfaces.
- Identify remaining legacy stretching and `battlementHeightScale` dependencies; agree changes affecting combat cover with the user and teammate before editing those rules.
- Capture modules in `Assets/_Project/Scenes/SyntyGridSpike.unity` for user review, record findings and implement or register agreed fixes.

Done when every remaining module is reviewed with the user and all agreed fixes are implemented or tracked. The completed fixed access-stair redesign is documented in SIEGE-41; revisit it only if the audit finds an additional defect.
