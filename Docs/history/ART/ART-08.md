# ART-08 | 2026-11-30 | ART - Outer Decorations for Three-Storey Walls

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-11-30: ART-08 - Outer Decorations for Three-Storey Walls

- **Assignee**: `youngho` | **Branch**: `feature/art-08` | **Claim commit**: `c11185e`
- **Decisions (user, 2026-11-30)**: from Editor renders of candidate placements and Synty banner assets on a three-storey kit wall, the user chose:
  - walls: banners only on the accent panels (`PanelAccent`, every second cell) of the top storey of three-storey `Wall` cells, asset `PolygonFantasyKingdom` `SM_Prop_Flag_04`;
  - towers: every finished tower, one long `SM_Prop_Flag_08` per face, centred between the two cells so the arrow slits stay clear;
  - after a side-view review in the Game scene (banner floating about 1m off the wall), the wall banner is shrunk evenly to 0.75 and hangs flush inside the 2m recess between the accent panel's buttresses (rejected: hanging on the buttress fronts, which sank the lower edges into them, and wooden brackets).
  Recorded in [design/WallsAndSiege](../../design/WallsAndSiege.md).
- **Implementation**:
  - Rules: `CastleKitPiece.WallBanner` (37) and `TowerBanner` (38), `CastleKitSettings.PieceCount` 39 with banner values (`WallBannerMinLevel` 2, `WallBannerDrop` 0.8, `WallBannerOutset` 0.39, `WallBannerScale` 0.75, `TowerBannerDrop` 2.1, `TowerBannerOutset` 0.45, `TowerBannerLength` 6.9). `CastleKitRules.AddWallBanner` (from `AddPanels`) and `AddTowerBanner` (from `AddTowerTop`); a tower face is skipped when anything in front reaches above the banner's lower end, the face is a closed grid side, or the banner would reach below the ground.
  - Editor and data: `SyntyGridSpikeSetup.Kit` accepts full `Assets/...` model paths and lists both banners (`Body.None`, no colliders); `GameCastleKitSetup` now fills only missing kit prefabs (`SaveMissingKitPrefabs`) instead of rewriting all of them. New `Prefabs/CastleKit/WallBanner.prefab`, `TowerBanner.prefab` and the URP copy of the flag emblem material; the Game, 5m spike and 7.5m spike `CastleKit.asset` files got the new prefabs and values.
- **Tests**: EditMode `CastleKitRulesTests` (`ThreeStoreyWall_HangsOneBannerOnEachTopAccentPanel`, `TwoStoreyWall_HasNoBanner`, `Tower_HangsACentredBannerOnEachFaceClearOfItsNeighbours`, `Tower_TooShortForTheBanner_GetsNone`) and `CastleKitWideCellTests.Compose_ThreeStoreyWallBanner_CentresOnTheAccentModule`.
- **Verification**: Play Mode renders in `SyntyGrid75Spike` (three-storey south wall and towers) and in `Game` (north wall cells raised to three storeys from the console: front, along-the-wall side and angled views). Full suite 2026-11-30: EditMode 1098/1098, PlayMode 412/412; code rules check 0 violations.
- **Not covered**: the Game scene has no tower piece yet, so tower banners were checked only in the spike; no standalone build; bastions get no banners (walls only, as scoped).
