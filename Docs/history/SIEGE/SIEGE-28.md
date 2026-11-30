# SIEGE-28 | 2026-11-30 | SIEGE - Castle Wall Tiers

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-11-30: SIEGE-28 - Castle Wall Tiers

- **Assignee**: `youngho` | **Branch**: `feature/siege-28` | **Claim commit**: `397e241`
- **Summary**: the Defense facility level is now the castle wall tier (6 levels). Each tier sets the wall storey cap, the tower height (0 = towers locked), whether bastions are unlocked, and the wall and bastion HP percent. Decisions are in [design/WallsAndSiege](../../design/WallsAndSiege.md) (*Castle wall tiers*) and [plan/Decisions-Resolved](../../plan/Decisions-Resolved.md) (2026-11-30 entry).
- **Data**:
  - `FacilityLevel.castleTier` (`CastleTier` struct: `wallStoreyCap`, `towerStoreys` (0 = locked), `bastionsUnlocked`, `wallHealthPercent`).
  - `Facility_Defense.asset` has 6 levels: wall cap 1/1/2/2/3/3, towers 0/2/2/3/3/4, bastions from tier 2, HP 100 to 150%, upgrade gold 60/100/150/200/260 for tiers 2-6. Parapet at tiers 1-2, Crenellated from tier 3.
  - Tower cost in `BuildCosts.asset` is 120 (one whole tower, no per-tier price).
  - Menu `ProjectNeo/Setup/Castle Wall Tiers (SIEGE-28)` (Editor `CastleTierSetup`) writes these values. In the Game scene it adds only the tooltip (`ConstructionBarLayout.AddTierTooltip`, object `BuildTierTooltip`), so the shared Game scene diff stays small. Re-running the whole construction bar layout regenerates every bar object id (about 14k lines), so it was avoided.
  - `BattlementSetup` no longer resets Defense to 2 levels when the tier table exists. `GameTowerSetup.Gold` is 120.
- **Implementation**:
  - Rules: `Facilities/CastleTierRules` (pure: `IsTiered`, `LimitsOf`, `RequiredLevel`, `Describe` (tooltip text), `Unlocks`, `SaveVersion` = 1). `Walls/CastleTierLimits` (readonly struct).
  - `ConstructionWorld.SetTierLimits` / `TierLimits` / `GrowTowers`. New `PlacementIssue.TierLocked` = 18 (tower or bastion locked) and `PlacementIssue.TierCap` = 19 (wall or bastion above the cap, or stacking on a tower). The cap check runs after the unfinished-support check.
  - `TowerRules.Tiers(..., tierStoreys)` and `TowerRules.IsBaseTier`.
  - `PlacedStructure.SetHealthScale` (walls and bastions only; the gain is added to current HP).
  - `MountLayout.TryMove` and `PlacedSiegeWeapon.MoveTo` move roof cannons to the new top tier when a tower grows (same weapon id and rotation).
  - With no tier table (other scenes, prototype data) the rule is off and the old behaviour stays.
  - Tower roof battlement collision (user report during review: falling through the roof battlements; pre-existing since `SIEGE-20`/`SIEGE-24`). Measured in Play Mode: the two inner-row cells of a tower had no rule faces at all (town side and the sides above the wall line counted as castle-inner), and the outer faces' colliders stood about 0.5-0.7m inside the visible kit stones. Fix: `BattlementRules.Faces` gives a tower top every face whose neighbour is lower (the kit `AddTowerTop` rule), and `CastleBattlements.Overhang` pushes tower roof colliders and crenel stand points out by `CastleKitSettings.TowerOverhang` (read through the new `CastleKitDresser.Settings`; 0 without kit dressing).
- **Game glue**:
  - `GameBattlements` (class name unchanged) applies the limits every frame, grows towers when the tier changes or a run is first seen (never during battle), labels the build-bar button `성벽 N등급 · X골드 · 1시간` or `성벽 6등급 (최고)`, and shows the tooltip while `UI/HoverFlag` reports hover.
  - `GameBuildEconomy`: towers pay once (base tier only), upper tiers are free, towers are always dismantled whole, and only the base tier is refunded.
  - `GameFacilities.DescribeDefense` uses the tier text.
  - `ConstructionHud` messages: TierLocked `성벽 등급을 올리면 지을 수 있습니다`; TierCap `망루 높이는 성벽 등급을 따릅니다` (tower) or `성벽 등급을 올려야 더 높이 쌓을 수 있습니다`.
- **Saves**:
  - `RunSnapshot.castleTierVersion` (1, written by `Capture`). Snapshot `value` of upper tower tiers is 0 when tiered.
  - `RunSaveMigration` CastleTiers step: pre-tier saves get the lowest tier that allows the tallest wall or bastion (gate columns excluded; the run-start gatehouse is 2 storeys), the tallest tower, any bastion, and old Defense Lv2 (Crenellated means at least tier 3). Saved wall and bastion HP is scaled by the tier percent. Nothing is removed.
  - `GameRunRestorer` sets tier limits before rebuilding the castle and computes lost HP against the scaled maximum.
- **Tests**:
  - EditMode `CastleTierRulesTests` (7).
  - PlayMode helper `Assets/Tests/PlayMode/CastleTierTestSupport.Raise(level)`. Game-scene tests now raise the tier first: `GameTowerPlayTests` (rewritten for one-price towers; TierCap stacking; free growth and roof cannon move; tooltip text), `GameBattlementPlayTests` (Defense upgrade is now 2 steps to crenellations), `GameWallAccessStairPlayTests`, `GameConstructionWorkPlayTests` (bastion HP 225 x 1.1), `GameBuildEconomyPlayTests`, `GameCannonPlayTests`, `StackedConstructionPlayTests` (tier 5 in SetUp), `GameBattlePlayTests` (3-storey ladder and gatehouse tests).
  - `GameTowerPlayTests` also checks that all 8 roof faces of a two-storey tower at tier 2 have battlement collision and the town-side collider reaches past the overhang.
  - Full suite (2026-11-30): EditMode 1111/1111 passed. PlayMode 419/421 on the full run; the 2 failures were `GameBattlePlayTests` stacking walls at tier 1, fixed by raising the tier, and that class then passed 18/18. After the tower roof battlement fix: EditMode 1111/1111 and full PlayMode 422/422 passed.
- **Verification**: Play Mode capture in the Game scene build view showed the tooltip above the right end of the build bar, with current and next tier, changed values in green, and the button label `성벽 2등급 · 60골드 · 1시간`.
- **Not covered**:
  - The tooltip shows above the status strip and overlaps it while hovered (by design of option A).
  - Towers still under construction grow by adding tiers that also join the construction work (free gold).
  - A tower that loses upper tiers in battle regrows only on the next tier change or on load.
