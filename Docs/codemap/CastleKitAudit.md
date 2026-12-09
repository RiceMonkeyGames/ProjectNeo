# Castle Kit Module Audit

> Scope: SIEGE-46 investigation and visual-review evidence. Owner: `신용준`. Branch: `feature/siege-46`. Related: [task history](../history/SIEGE/SIEGE-46.md), [wall code map](WallsAndSiege.md), [accepted access stairs](../history/SIEGE/SIEGE-41.md).

## Review State

The user authorized fixing the findings, then explicitly instructed develop integration and branch cleanup with the disclosed verification limits. Room-ramp collision and distorted wood pieces have been corrected in code. This authorization does not establish exhaustive physical traversal or upgraded-face visual acceptance. Source prefabs, materials, scenes, third-party assets, submodule pointer, combat-cover rules and the accepted Game access-stair layout are unchanged. The inventory and baseline tables below record the original investigation; the following section records the subsequent fixes.

## Applied Fixes

- `CastleKitStairRules.AddRoom` offsets the two continuous ramps by the source tread rise times the flight's vertical scale. `CastleKitSettings.RoomStairTreadRise` defaults to 0.25m in native model units, giving 0.125m for a 2.5m half-storey flight. The sampled room ramp was previously 0.010-0.125m below the treads; the corrected representative 20-point pass found no missing hits and no below-tread collision. Breach ramps, side-entry corner ramps, and SIEGE-41 access-stair collision retain their separate rules.
- `CastleKitTiledMesh` clips/repeats native box-like floor/support geometry and interpolates existing UVs, normals and tangents. Cut edges retain end faces. `CastleKitStairMesh` separates connected mesh components, translates the far-side supports/stringers and clips/repeats the tread boards. Existing flight width, stair rise and run are retained. Extension posts follow the relocated side member.
- `CastleKitDresser.FitTexturedPiece` uses uniformly scaled instances with generated visual meshes rather than nonuniformly stretched wood. Meshes are cached by source/fit within the dresser and disposed on destruction. Colliders remain owned by the existing placement rules; no collision dimensions are derived from the adapted meshes. Native uniformly scaled pieces bypass adaptation.
- No new art source, enlarged room footprint, narrower passage, battlement-height change, collapse-rule change or third-party modification was introduced.

### Fix Verification

- Unity compilation and code-rules checks passed.
- EditMode filter `CastleKit`: 40/40 passed, including four new narrow/wide deck, end-cap, extended-beam and stair-width/UV-density cases.
- Existing EditMode `StairRoomRulesTests`: 20/20 passed, including room/door/collider placement and side-entry arrangements.
- PlayMode filter `CastleKitRoomSurfacePlayTests`: 2/2 passed. This checks 20 native-visual tread points for every seeded room flight and complete local NavMesh paths through both flights/landing without another-room detours.
- Existing PlayMode `GameWallAccessStairPlayTests`: 8/8 passed (town/wall paths, local flights/landings, collapse and AI descent). The accepted access-stair layout is preserved.
- Final runtime captures confirm uniform transforms for `Floor`/`FloorHalf` (1), room stairs (0.5), and extension posts (approximately 0.642). The representative final tread pass measured collision 0.0004-0.1147m above the visual treads, with 20/20 hits. The retained continuous ramp smooths between discrete steps rather than matching each step exactly.
- [Before cutaway](castle-kit-audit/spike5-stair-room-cutaway.png) and [final cutaway](castle-kit-audit/spike5-after-stair-room-cutaway.png) were visually compared. Wood pattern density is preserved on narrow floor strips, side members retain their thickness, and the flight/landing arrangement is retained. Final spike frame/time advanced from frame 1,593 to 13,404 during inspection.
- Full suite and standalone build were not executed. The full-suite attempt was blocked by a user-started Play session; the user then explicitly directed integration and cleanup with that limitation disclosed.

Open the [visual gallery](castle-kit-audit/index.html) for all 39 prefab types, scene captures, gate states and measured scales. The [contact sheet](castle-kit-audit/overview.png) shows native prefab proportions, not runtime dresser scales.

## Verified Scope

| Check | Result | Evidence |
|---|---|---|
| Prefab inventory | All 39 prefab-backed enum values exist. `RoomCollider` and `RoomLink` are generated components. All visual mesh references match the corresponding source prefab meshes. | [Inventory](castle-kit-audit/prefab-audit.json) |
| URP materials | Three distinct project-owned URP Lit materials. Base, normal, metallic, occlusion and enabled emission maps, colors, scalar settings, keywords and base UV tiling/offset agree with `UrpMaterialCopy.CopyFrom` applied in memory to the Kingdom sources. | Inventory: `materialIssues` is empty. |
| 5m spike | Intact scene: 37 dressed cells, 512 placements, 2,083 NavMesh vertices. Frame/time advancement was checked with temporary background execution. | [Runtime data](castle-kit-audit/spike5-runtime.json), [courtyard](castle-kit-audit/spike5-courtyard.png) |
| Game | Actual grid is 5m, despite historical 7.5m comments. 40 dressed cells, 1,031 placements, 72,642 NavMesh vertices. Kit battlement colliders are disabled; `CastleBattlements` owns combat collision/cover. | [Runtime data](castle-kit-audit/game-runtime.json), [Game view](castle-kit-audit/game-courtyard.png) |
| Gate states | Closed: door collider on. Held open: collider off, leaves rotate +100/-100 degrees, portcullis rises 4.6m. Breached: collider off, both leaves and portcullis inactive. | [Closed](castle-kit-audit/gate-closed.json), [open](castle-kit-audit/gate-open.json), [breached](castle-kit-audit/gate-breached.json) |
| Floor collision samples | No missing hit or vertical mismatch exceeding 0.12m in 128 floor triangle centroids in the intact spike, or 142 in Game. | Runtime data: `surfaceChecks`. |

Broad surface sampling includes upward faces of rails/supports. Its missing-hit and nearby-NavMesh counts are investigation leads, not defect totals. Nearby NavMesh does not establish a connected path. The focused center-tread pass below excludes those decorative surfaces.

## Baseline Module Coverage and Scaling

| Module family | Observation | Disposition |
|---|---|---|
| `Panel`, `PanelAccent`, `PanelHalf`, `RoomPanelHalf` | Intact 5m wall faces retain unit scale. Half variants share the source cut-wall mesh. Source meshes/pivots are preserved. | User visual acceptance pending. |
| `Floor`, `FloorHalf`, `RuinFloor` | Inspected Game floors use unit scale. Spike room/tower openings resize wood-floor meshes into narrow strips, including x 0.142 and 0.238; half floors use x 0.876. | Remaining texture/proportion distortion candidate. Native tiling or cut pieces need agreement before implementation. |
| `Battlement`, `BattlementHalf`, `Crenellation`, `CrenellationHalf` | Spike y scale 1. Game low battlement y 1.6 with 0.992m drop; high crenellation settings approximately 1.3977. Default Game had low battlements; high variants were inspected as prefabs/settings, not as active upgraded faces. | Existing SIEGE-20 cover decision. Preserve pending user and teammate agreement on cover-impacting changes. |
| `Pillar`, `BattlementCap`, `TowerCap` | Native pillars; tower caps uniformly 1.2. Game also applies legacy battlement y 1.6 to `BattlementCap`. | Cap dependency on `BattlementHeightScale` is explicit, not incidental cleanup. |
| `CornerTurret` | Native mesh, unit scale in spike; no own collider by design. | Visual review pending; absence of a collider is intentional. |
| `GateOuter`, `GateInner` | Native 5m frame scale. Outer includes door leaves/portcullis; inner omits them. Structure owns passage/door collision. | Three state checks passed; visual acceptance pending. |
| `WallStairs` | Source visual and simplified source collision, unit scale in spike. | Center-tread collision minus visual height ranges from -0.020 to +0.209m in the sampled instance. Review foot placement before a collision change. |
| `CornerStairs`, `CornerStairsOpen` | Runtime x/z 1.12, including mirrored use. Documented slope accommodation. Open variant delegates collision. | Preserve accommodation. Sampled tread/collision difference -0.078 to +0.173m; no missing hits in focused grid samples. |
| `RoomStairs`, `RoomPost` | Spike room stairs `(0.5, 0.5, 0.676)`, posts `(0.475, 1, 0.642)`. Game access stairs/supports inspected here use uniform scales. | Room-specific proportion cleanup remains. Do not redesign accepted SIEGE-41 access stairs. |
| `AccessStairsShallow`, `AccessStairsShallowWide` | Both prefabs and Game references exist. Older spike settings omit both; neither spike has fixed access stairs configured. | Unused configuration debt, not a reproduced missing-visual bug. Fill if access-stair cases are added. |
| `TowerPanel`, `TowerArrowslit`, `TowerDoor`, `TowerCorbel`, `TowerCorbelCorner`, `TowerCap` | Native panels/corbels in spike. Door collision uses three boxes with a 2m by 2.6m opening; setup documents deliberate widening for navigation. Roof openings reuse resized floor pieces. | Interior traversal/clearance review remains. Deliberately widened doorway collision is not an accidental omission. |
| `BrokenTop/Middle/Bottom`, `RubbleTop/Middle/Bottom`, `RubblePile` | Collapse at `(11,10)` generates top variants with x 0.7 and y 2 or 3 beside unequal-height neighbours; pile y 0.5. Middle/bottom prefabs exist but this layout uses stretched top variants. | Existing SIEGE-30 choice of a stretched ruin rather than stacked storeys. Preserve pending review. |
| `InnerRelief`, `WallBanner`, `TowerBanner` | Native relief, uniform 0.75 wall banner, native tower banner in spike. | No additional distortion found in these sampled transforms. |

`CastleKitDresser.Build` applies `BattlementHeightScale` through `IsBattlement`, including low full/half battlements and their corner cap. `GameCastleKitSetup.CreateOrUpdateSettings` sets it to 1.6. High variants use `CrenellationHeightScale`; placement-specific scale multiplies these settings. Removing the field or normalizing only the prefab does not preserve final appearance/cover alignment.

## Focused Tread Finding

The initial center-tread check raycast the native visual at the actual instance transform separately from scene collision. At spike room `(4,3)`, all 20 samples found collision, with the continuous `RoomCollider` slope 0.010-0.125m below the visible treads. This was a measured visual/physics offset, not proof of a complete player-capsule or AI-path failure. It is corrected by the room-only tread-envelope offset described above.

Evidence: [baseline measurements](castle-kit-audit/spike5-treads.json), [corrected measurements](castle-kit-audit/spike5-treads-after.json), [before cutaway](castle-kit-audit/spike5-stair-room-cutaway.png), [after cutaway](castle-kit-audit/spike5-after-stair-room-cutaway.png). The correction retains continuous collision and the existing room layout. Manual player foot-placement/head-clearance acceptance remains separate from the automated geometric/path checks.

## Limits and Editor State

- Runtime geometry/collision code and focused tests changed after the baseline audit. Source assets and serialized scene/prefab/settings files were not modified. Scoped regression checks above passed; full tests and standalone builds have not been run. This is not release sign-off.
- Images/samples cannot establish absence of every seam, angle-dependent z-fighting, or blocked route across all tower tiers, mirrored stairs and upgrades. All 39 source prefabs have previews; in-scene evidence covers existing seeds and representative collapse.
- One startup error came from the Sidekick editor window trying to open `Assets/Synty/SidekickCharacters/Database/Proto_Side_Kick_Data` after assets moved under `Assets/ThirdParty`. It did not prevent the audit; third-party code/settings were not altered.
- Temporary cameras/probe colliders and renderer changes were removed/restored. Play Mode is stopped, background execution restored to off, and original `Game.unity` is open without unsaved changes. Editor remains open.

## Manual Review and Reset

1. Open `Assets/_Project/Scenes/SyntyGridSpike.unity`, Play, focus Game view and use WASD/mouse look. Inspect wall seams, accents, corner turrets and gate, then climb the courtyard stair.
2. Inspect stair rooms `(4,3)`, `(7,3)`, `(10,3)`: upper landing, support wood grain, feet versus treads and head clearance. Compare the saved cutaway while moving.
3. Walk both ways on corner stairs `(12,3)`/`(12,10)`, walkway stairs and tower interior/roof openings. Nearby NavMesh samples alone do not verify connected routes.
4. `P`: portcullis; `O`: hold/release gate; `B`: breach/repair. Expect blocked closed door, open passage when held, hidden door leaves/portcullis after breach. Aim at wall `(11,10)` and press `K` to inspect unequal-height V ruins and ground passage.
5. In `Assets/_Project/Scenes/Game.unity`, inspect accepted access stairs at columns 5, 13, 21, 30, 38 using the [SIEGE-41 walkthrough](../history/SIEGE/SIEGE-41.md). Inspect low battlement caps separately; Game scales differ from the native spike.
6. Stop Play and restart to reset gate/collapse/movement. Reopen `Game.unity` when finished; do not save transient diagnostic objects or cutaways.

The user authorized closure/integration with the stated verification limits. Any later combat-cover change still requires user and teammate agreement; it is outside these corrections.
