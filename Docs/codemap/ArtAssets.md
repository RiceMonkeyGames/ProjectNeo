# Third-Party Art Asset Map

> Purpose: One list of which `Assets/ThirdParty` packs serve which role and which assets are already applied, so new units, buildings or props do not reuse an asset already given to another role. | Parent: [codemap/README](README.md) | Related: [Principles §2](../workflow/Principles.md), [Decisions-Resolved (Q-01)](../plan/Decisions-Resolved.md), [EditorAndTests](EditorAndTests.md)

## Rules

- **Check this file before picking an asset.** Do not give a model already listed here to a second role (unit, hero, building piece). Weapons and props may be shared only when this file says so (for example the shared arrow).
- **Always write the full pack path.** Synty packs reuse names (`SM_Chr_Soldier_Female_01` exists in five packs), so list `Pack/Prefabs/...`, not the bare name.
- **Prefer the main pack for the role** (table below). Use a supplement pack only when the main pack has no fitting asset, and say why in the task's history record.
- **Update this file in the same task** that applies, replaces or removes an asset (add the row, the setup script, the task ID and the preview link).
- Applied assets are copied or instanced from `Assets/_Project/Scripts/Editor/` setup menus with URP material copies under `Assets/_Project/Art/`; `Assets/ThirdParty` itself is never modified ([Principles §2](../workflow/Principles.md)).

## Preview images

Each third-party prefab path in this file has a preview image in [`art-assets/`](art-assets/) named `<Pack>__<AssetName>.png` (512x512, front-right view, materials shown through in-memory URP copies). Open the `view` link in a table row to see it.

To add images after adding rows: with the Editor open, run menu `ProjectNeo/Docs/Capture Art Asset Previews` (captures only paths without an image; `Recapture All Art Asset Previews` redraws every image), or from the CLI:

```powershell
unity command script eval --caller plugin --skill unity-cli --timeout 300 --result-only 'ProjectNeo.Editor.ArtAssetPreviewCapture.Capture(false)'
```

The tool (`Editor/ArtAssetPreviewCapture`) reads every backticked `Pack/Prefabs/...` path in this file, loads `Assets/ThirdParty/<path>.prefab` and reports `captured`, `skipped` and `missing` counts; a `missing` path is a typo or an asset that is not a prefab. Then add the `view` link to the new row and commit the PNG with the doc.

## Packs per role (Q-01, 2026-11-22)

All paths are under `Assets/ThirdParty/`.

| Role | Main pack | Supplement packs |
|---|---|---|
| Castle walls, gate, buildings, props | `PolygonFantasyKingdom` | `PolygonKnights` |
| Allied soldiers and heroes | `PolygonFantasyKingdom`, `PolygonElvenRealm` | `PolygonKnights` |
| Enemies | `PolygonFantasyRivals` | `Synty/PolygonGoblinWarCamp`, `PolygonDarkFantasy` |
| Weapons and projectiles | Pack of the unit's model; `PolygonFantasyKingdom` for generic bows and arrows | — |
| Animation | `Synty/AnimationBaseLocomotion`, `Kevin Iglesias/Human Animations` | `ExplosiveLLC`: archer walk, Crafting pack ladder-climb clips (ART-11), artisan hammer (ART-09) |
| UI | `Synty/InterfaceFantasyWarriorHUD` | — |
| VFX (Q-84, ART-10, applied) | `PolygonParticleFX` (project variants; see the VFX section under Applied assets) | Small custom URP trail for arrows (`Vfx_ArrowTrail`); code in [Vfx](Vfx.md) |
| Audio (Q-83, not applied yet) | Free CC0/royalty-free packs added to the submodule; see [Audio](Audio.md#asset-sourcing-q-83) | Asset Store packs where free ones fall short |
| Environment (not applied yet) | — | `PolygonNature`, `PolygonNatureBiomes` |

Other packs in the submodule (modern, sci-fi, zombie, seasonal and so on) are outside the game's style and are not used without a new decision.

## Applied assets

### Unit models and weapons (`CharacterModelSetup`, menu `ProjectNeo/Setup/Apply Character Models`; ART-03, ART-04)

| Unit prefab | Model | Weapon |
|---|---|---|
| `allied_melee` | `PolygonFantasyKingdom/Prefabs/Characters/SM_Chr_Soldier_Male_01` ([view](art-assets/PolygonFantasyKingdom__SM_Chr_Soldier_Male_01.png)) | `PolygonFantasyKingdom/Prefabs/Weapons/SM_Wep_Sword_01` ([view](art-assets/PolygonFantasyKingdom__SM_Wep_Sword_01.png)) |
| `Player` (`CharacterModelSetup.ApplyPlayerModel`, SIEGE-36; 1.78m, melee controller of `allied_melee`) | `PolygonKnights/Prefabs/Characters/Character_Knight_01_Blue` ([view](art-assets/PolygonKnights__Character_Knight_01_Blue.png)) | `PolygonFantasyKingdom/Prefabs/Weapons/SM_Wep_Sword_01` ([view](art-assets/PolygonFantasyKingdom__SM_Wep_Sword_01.png)) |
| `allied_ranged` | `PolygonElvenRealm/Prefabs/Characters/SM_Chr_Soldier_Female_01` ([view](art-assets/PolygonElvenRealm__SM_Chr_Soldier_Female_01.png)) | `PolygonFantasyKingdom/Prefabs/Weapons/SM_Prop_Bow_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Bow_01.png)) |
| `hostile_melee` (+ variant `enemy_ladder`) | `PolygonFantasyRivals/Prefabs/Characters/Character_BR_Slayer_01` ([view](art-assets/PolygonFantasyRivals__Character_BR_Slayer_01.png)) | `PolygonFantasyRivals/Prefabs/Weapons/SM_Wep_Slayer_01` ([view](art-assets/PolygonFantasyRivals__SM_Wep_Slayer_01.png)) |
| `hostile_ranged` (+ variant `enemy_archer`) | `PolygonFantasyRivals/Prefabs/Characters/Character_DarkElf_01` ([view](art-assets/PolygonFantasyRivals__Character_DarkElf_01.png)) | `PolygonFantasyKingdom/Prefabs/Weapons/SM_Prop_Bow_02` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Bow_02.png)) |
| `enemy_gate_breaker` | `PolygonFantasyRivals/Prefabs/Characters/Character_BR_BigOrk_01` ([view](art-assets/PolygonFantasyRivals__Character_BR_BigOrk_01.png)) | `PolygonFantasyRivals/Prefabs/Weapons/SM_Wep_BigOrk_01` ([view](art-assets/PolygonFantasyRivals__SM_Wep_BigOrk_01.png)) |
| `enemy_wall_breaker` | `PolygonFantasyRivals/Prefabs/Characters/Character_BR_Troll_01` ([view](art-assets/PolygonFantasyRivals__Character_BR_Troll_01.png)) | `PolygonFantasyRivals/Prefabs/Weapons/SM_Wep_Troll_01` ([view](art-assets/PolygonFantasyRivals__SM_Wep_Troll_01.png)) |
| `enemy_flyer` | `PolygonFantasyRivals/Prefabs/Characters/Character_SpiritDemon_01` ([view](art-assets/PolygonFantasyRivals__Character_SpiritDemon_01.png)) | `PolygonFantasyRivals/Prefabs/Weapons/SM_Wep_SpiritDemon_01` ([view](art-assets/PolygonFantasyRivals__SM_Wep_SpiritDemon_01.png)) |
| `enemy_flyer_high_archer` | `PolygonFantasyRivals/Prefabs/Characters/Character_BR_RedDemon_01` ([view](art-assets/PolygonFantasyRivals__Character_BR_RedDemon_01.png)) | `PolygonFantasyKingdom/Prefabs/Weapons/SM_Prop_Bow_02` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Bow_02.png)) |

- Unit prefabs live in `Assets/_Project/Prefabs/UnitBattlePrototype/` and `Assets/_Project/Prefabs/SiegePrototype/`. Heroes have dedicated bodies since ART-12 (next section).
- Shared on purpose: `SM_Prop_Bow_02` (enemy archers and the high flyer); `SM_Prop_Bow_01` (`allied_ranged` and `hero_archer`, the generic Kingdom bow).
- Previews show the source prefab in its default pose (T-pose for characters), not the in-game scale or animation.

### Hero bodies and portraits (`HeroModelSetup`, menu `ProjectNeo/Setup/Apply Hero Models (ART-12)`; `HeroPortraitSetup`, menu `ProjectNeo/Setup/Capture Unit Portraits (ART-12)`; ART-12)

Each hero has its own body prefab in `Assets/_Project/Prefabs/Heroes/hero_<id>.prefab`, a variant of `allied_melee` or `allied_ranged` that keeps the combat parts and animation set and swaps only the model and weapon. `HeroDefinition.UnitPrefab` points to it. Picks are the user's (2026-12-11).

| Hero prefab | Model | Color atlas (URP Lit, `Art/Characters/Heroes/Hero_<id>.mat`) | Weapon |
|---|---|---|---|
| `hero_swordsman` (base `allied_melee`) | `PolygonFantasyHeroCharacters/Prefabs/Characters_Presets/Chr_FantasyHero_Preset_5` ([view](art-assets/PolygonFantasyHeroCharacters__Chr_FantasyHero_Preset_5.png)) | `PolygonFantasyHero_Texture_01_A` (blue) | `PolygonFantasyHeroCharacters/Prefabs/Weapons/SM_Wep_Sword_01` ([view](art-assets/PolygonFantasyHeroCharacters__SM_Wep_Sword_01.png)) |
| `hero_archer` (base `allied_ranged`) | `PolygonFantasyHeroCharacters/Prefabs/Characters_Presets/Chr_FantasyHero_Preset_12` ([view](art-assets/PolygonFantasyHeroCharacters__Chr_FantasyHero_Preset_12.png)) | `PolygonFantasyHero_Texture_04_A` (teal) | `PolygonFantasyKingdom/Prefabs/Weapons/SM_Prop_Bow_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Bow_01.png)) |
| `hero_knight` (base `allied_melee`) | `PolygonDungeon/Prefabs/Characters/Character_Hero_Knight_Male` ([view](art-assets/PolygonDungeon__Character_Hero_Knight_Male.png)) | pack material (already URP) | `PolygonDungeon/Prefabs/Weapons/SM_Wep_Ornate_Sword_01` ([view](art-assets/PolygonDungeon__SM_Wep_Ornate_Sword_01.png)) |
| `hero_paladin` (base `allied_melee`) | `PolygonFantasyHeroCharacters/Prefabs/Characters_Presets/Chr_FantasyHero_Preset_47` ([view](art-assets/PolygonFantasyHeroCharacters__Chr_FantasyHero_Preset_47.png)), helmet head swapped for `Chr_Head_Male_00`, `Chr_Eyebrow_Male_01`, `Chr_Hair_03`, `Chr_FacialHair_Male_10` | `PolygonFantasyHero_Texture_03_A` (gold and white) with hair, beard and eyebrow swatches dyed blond in `Art/Characters/Heroes/PolygonFantasyHero_Texture_03_A_Blond.png` | `PolygonFantasyHeroCharacters/Prefabs/Weapons/SM_Wep_Mace_01` ([view](art-assets/PolygonFantasyHeroCharacters__SM_Wep_Mace_01.png)) |

- `PolygonFantasyHeroCharacters` materials use `POLYGON_CustomCharacters.shader`, a Built-in pipeline shader that renders magenta in URP. Its color comes from mask textures, so `HeroModelSetup` gives each hero a URP Lit material with one of the pack's baked atlases (`PolygonFantasyHero_Texture_01`~`04`: blue, red, gold/white, teal) instead of a `_URP.mat` copy. The same mapping covers the pack's weapons.
- Modular presets carry all 720 parts with most disabled; the setup unpacks the model and deletes the disabled parts, so the prefab keeps only the visible pieces.
- `CharacterModelSetup.Apply` rebuilds the shared controllers and then reruns `HeroModelSetup.Apply`, so hero bodies never point at a deleted controller.
- `Synty/SidekickCharacters` was checked for a paladin and has no knight or paladin outfit parts (only Apocalypse, Goblin, Pirate, Sci-fi and Viking).
- Portraits: `Assets/_Project/Art/UI/Portraits/Portrait_<id>.png` (256x256 sprites, combat idle pose, head and shoulders from front-right on the equipment window's navy fill) for the four heroes, `allied_melee`, `allied_ranged` and `player`. They sit in `HeroDefinition.Portrait` / `SoldierDefinition.Portrait` and show in the tavern, hero hall and barracks tiles, organization (O) rows and the equipment (I) window portrait box. Rerun the portrait menu after changing a model.

### Projectiles (`ArrowModelSetup`, menu `ProjectNeo/Setup/Apply Arrow Model`; ART-05)

| Prefab | Model |
|---|---|
| `Prefabs/UnitBattlePrototype/StraightProjectile` (every ranged unit) | `PolygonFantasyKingdom/Prefabs/Weapons/SM_Prop_Arrow_01_Optimized` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Arrow_01_Optimized.png)) |

### Siege weapons (`SiegeWeaponArtSetup`, menu `ProjectNeo/Setup/Apply Cannon and Mounted Ballista (SIEGE-47)`; SIEGE-47)

| Project prefab | Source model |
|---|---|
| `Prefabs/ConstructionPrototype/Cannon` | `PolygonFantasyKingdom/Prefabs/SiegeEngines/SM_Wep_Cannon_01` ([view](art-assets/PolygonFantasyKingdom__SM_Wep_Cannon_01.png)) |
| `Prefabs/ConstructionPrototype/Ballista` | `PolygonFantasyKingdom/Prefabs/SiegeEngines/SM_Wep_Ballista_Mounted_01` ([view](art-assets/PolygonFantasyKingdom__SM_Wep_Ballista_Mounted_01.png)) |
| `Prefabs/ConstructionPrototype/BallistaBolt` | `PolygonFantasyKingdom/Prefabs/SiegeEngines/SM_Wep_Ballista_Projectile_01` ([view](art-assets/PolygonFantasyKingdom__SM_Wep_Ballista_Projectile_01.png)) |

Uniform source scale 0.65 is preserved after the mount applies its data-defined root size. Models are collider-free children of `Visual`; material copies live in `Assets/_Project/Art/SiegeWeapons/Materials`. The loaded ballista bolt is hidden during reload by `SiegeWeaponVisual`. Game construction choices, build costs and run content include the ballista. The setup preserves existing numerical tuning when repeated.

Ballista impact follow-up: the bolt prefab carries `StuckArrow` with the existing arrow retention settings (30 seconds, shared cap 100). It embeds at impact, follows a hit body/bone, and is cleared with siege projectiles when the battle ends. This changes the projectile lifecycle, not the source model.

### Castle pieces (`CastleWallArtSetup`, menu `ProjectNeo/Setup/Apply Castle Wall Art`; ART-06)

| Prefab | Model |
|---|---|
| `Prefabs/ConstructionPrototype/Wall` | `PolygonFantasyKingdom/Prefabs/Castle/SM_Bld_Castle_Wall_Block_01` ([view](art-assets/PolygonFantasyKingdom__SM_Bld_Castle_Wall_Block_01.png)) |
| `Prefabs/ConstructionPrototype/Stairs` | `PolygonFantasyKingdom/Prefabs/Castle/SM_Bld_Stairs_Straight_Wide_01` ([view](art-assets/PolygonFantasyKingdom__SM_Bld_Stairs_Straight_Wide_01.png)) |
| Battlements (`CastleBattlements`, `Battlements.asset`) | Procedural boxes textured with the Kingdom castle stone (URP copy in `Art/Castle/Materials`) |

Reserved for `SIEGE-13` (not applied yet; a Kingdom broken wall or rubble mesh for collapsed cells is chosen at task start):

| Planned use | Model |
|---|---|
| 6m main gate | `PolygonFantasyKingdom/Prefabs/Castle/SM_Bld_Castle_Wall_Gate_01` ([view](art-assets/PolygonFantasyKingdom__SM_Bld_Castle_Wall_Gate_01.png)) |
| Sliced battlement modules | `PolygonFantasyKingdom/Prefabs/Castle/SM_Bld_Castle_Battlements_01` ([view](art-assets/PolygonFantasyKingdom__SM_Bld_Castle_Battlements_01.png)) |
| Sliced battlement modules | `PolygonFantasyKingdom/Prefabs/Castle/SM_Bld_Castle_Battlements_03` ([view](art-assets/PolygonFantasyKingdom__SM_Bld_Castle_Battlements_03.png)) |

### Default castle courtyard (`GameCourtyardArtSetup`, menu `ProjectNeo/Setup/Apply Courtyard Art (SIEGE-36)`; SIEGE-36)

Facility buildings (look only; the facility root keeps its `BoxCollider`, fitted to the model footprint, and its interaction components):

| Facility | Model |
|---|---|
| `Tavern` | `PolygonFantasyKingdom/Prefabs/Buildings/Preset_Houses/SM_Bld_Preset_Tavern_01_Optimized` ([view](art-assets/PolygonFantasyKingdom__SM_Bld_Preset_Tavern_01_Optimized.png)) |
| `Shop` | `PolygonFantasyKingdom/Prefabs/Buildings/Preset_Houses/SM_Bld_Preset_House_03_Optimized` ([view](art-assets/PolygonFantasyKingdom__SM_Bld_Preset_House_03_Optimized.png)) |
| `Training` | `PolygonFantasyKingdom/Prefabs/Buildings/Preset_Houses/SM_Bld_Preset_Stables_01_Optimized` ([view](art-assets/PolygonFantasyKingdom__SM_Bld_Preset_Stables_01_Optimized.png)) |
| `Smithy` | `PolygonFantasyKingdom/Prefabs/Buildings/Preset_Houses/SM_Bld_Preset_Blacksmith_01_Optimized` ([view](art-assets/PolygonFantasyKingdom__SM_Bld_Preset_Blacksmith_01_Optimized.png)) |
| `Construction` | `PolygonFantasyKingdom/Prefabs/Buildings/Preset_Houses/SM_Bld_Preset_House_05_Optimized` ([view](art-assets/PolygonFantasyKingdom__SM_Bld_Preset_House_05_Optimized.png)) |
| `HeroHall` | `PolygonFantasyKingdom/Prefabs/Buildings/Preset_Houses/SM_Bld_Preset_Church_01_A_Optimized` ([view](art-assets/PolygonFantasyKingdom__SM_Bld_Preset_Church_01_A_Optimized.png)) |

Floor and decorations (blocking ones keep the model colliders, so the NavMesh goes around them; the others have no collider):

| Use | Model | Blocks |
|---|---|---|
| Courtyard ground (combined mesh `Art/Courtyard/CourtyardGround.asset`, with the paths and plaza) | `PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Ground_Flat_01` ([view](art-assets/PolygonFantasyKingdom__SM_Env_Ground_Flat_01.png)), `PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Ground_Flat_Dirt_01` ([view](art-assets/PolygonFantasyKingdom__SM_Env_Ground_Flat_Dirt_01.png)) | no |
| Winding paths (pieces along curves, random turn) | `PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Path_01` ([view](art-assets/PolygonFantasyKingdom__SM_Env_Path_01.png)), `PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Path_02` ([view](art-assets/PolygonFantasyKingdom__SM_Env_Path_02.png)), `PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Path_03` ([view](art-assets/PolygonFantasyKingdom__SM_Env_Path_03.png)), `PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Path_04` ([view](art-assets/PolygonFantasyKingdom__SM_Env_Path_04.png)), `PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Path_05` ([view](art-assets/PolygonFantasyKingdom__SM_Env_Path_05.png)) | no |
| Round fountain plaza | `PolygonFantasyKingdom/Prefabs/Castle/SM_Bld_Castle_Floor_Stone_Round_L_01` ([view](art-assets/PolygonFantasyKingdom__SM_Bld_Castle_Floor_Stone_Round_L_01.png)) | no |
| Grass, bushes and rocks (scattered) | `PolygonFantasyKingdom/Prefabs/Generic/SM_Generic_Grass_Patch_01` ([view](art-assets/PolygonFantasyKingdom__SM_Generic_Grass_Patch_01.png)), `PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Grass_Tuft_01` ([view](art-assets/PolygonFantasyKingdom__SM_Env_Grass_Tuft_01.png)), `PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Bush_01` ([view](art-assets/PolygonFantasyKingdom__SM_Env_Bush_01.png)), `PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Rock_Chunk_01` ([view](art-assets/PolygonFantasyKingdom__SM_Env_Rock_Chunk_01.png)) | no |
| Yard clutter beside buildings | `PolygonFantasyKingdom/Prefabs/Props/SM_Prop_Barrel_Stack_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Barrel_Stack_01.png)), `PolygonFantasyKingdom/Prefabs/Props/SM_Prop_Crate_Stack_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Crate_Stack_01.png)), `PolygonFantasyKingdom/Prefabs/Props/SM_Prop_Sack_Stack_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Sack_Stack_01.png)), `PolygonFantasyKingdom/Prefabs/Props/SM_Prop_Hay_Bale_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Hay_Bale_01.png)), `PolygonFantasyKingdom/Prefabs/Props/SM_Prop_Wood_Pile_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Wood_Pile_01.png)), `PolygonFantasyKingdom/Prefabs/Props/SM_Prop_Fence_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Fence_01.png)), `PolygonFantasyKingdom/Prefabs/Props/Furniture/SM_Prop_Table_Preset_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Table_Preset_01.png)) | stacks, hay, wood, table: yes; fences: no |
| Central fountain | `PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Fountain_01` ([view](art-assets/PolygonFantasyKingdom__SM_Env_Fountain_01.png)) | yes |
| King statue | `PolygonFantasyKingdom/Prefabs/Bonus/SM_Prop_Statue_King_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Statue_King_01.png)) | yes |
| Gate knight statues | `PolygonFantasyKingdom/Prefabs/Props/SM_Prop_Statue_Knight_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Statue_Knight_01.png)) | yes |
| Hero hall statues | `PolygonFantasyKingdom/Prefabs/Props/SM_Prop_Statue_Hero_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Statue_Hero_01.png)) | yes |
| Garden statue | `PolygonFantasyKingdom/Prefabs/Props/SM_Prop_Statue_Angel_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Statue_Angel_01.png)) | yes |
| Statue plinths | `PolygonFantasyKingdom/Prefabs/Props/SM_Prop_Statue_Plinth_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Statue_Plinth_01.png)) | yes |
| Trees | `PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Tree_Round_01` ([view](art-assets/PolygonFantasyKingdom__SM_Env_Tree_Round_01.png)), `PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Tree_Round_02` ([view](art-assets/PolygonFantasyKingdom__SM_Env_Tree_Round_02.png)), `PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Tree_Large_01` ([view](art-assets/PolygonFantasyKingdom__SM_Env_Tree_Large_01.png)) | yes |
| Well | `PolygonFantasyKingdom/Prefabs/Props/SM_Prop_Well_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Well_01.png)) | yes |
| Market stalls by the shop | `PolygonFantasyKingdom/Prefabs/Props/SM_Prop_Market_Stall_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Market_Stall_01.png)), `PolygonFantasyKingdom/Prefabs/Props/SM_Prop_Market_Stall_02` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Market_Stall_02.png)) | yes |
| Hay cart by the construction office | `PolygonFantasyKingdom/Prefabs/Props/SM_Prop_Hay_Cart_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Hay_Cart_01.png)) | yes |
| Street lamps | `PolygonFantasyKingdom/Prefabs/Props/SM_Prop_Street_Lamp_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Street_Lamp_01.png)) | no |
| Banners at the muster ground | `PolygonFantasyKingdom/Prefabs/Props/Banners/SM_Prop_Battle_Banner_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Battle_Banner_01.png)) | no |
| Braziers | `PolygonFantasyKingdom/Prefabs/Props/BattleGround/SM_Prop_Camp_Brazier_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Camp_Brazier_01.png)) | no |
| Benches | `PolygonFantasyKingdom/Prefabs/Props/Furniture/SM_Prop_Bench_Seat_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Bench_Seat_01.png)) | no |
| Planters and flowers | `PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Planter_Box_01` ([view](art-assets/PolygonFantasyKingdom__SM_Env_Planter_Box_01.png)), `PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Bush_Flowers_01` ([view](art-assets/PolygonFantasyKingdom__SM_Env_Bush_Flowers_01.png)), `PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Bush_Flowers_02` ([view](art-assets/PolygonFantasyKingdom__SM_Env_Bush_Flowers_02.png)) | no |
| Training yard | `PolygonFantasyKingdom/Prefabs/Props/BattleGround/SM_Prop_Dummy_Armour_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Dummy_Armour_01.png)), `PolygonFantasyKingdom/Prefabs/Props/BattleGround/SM_Prop_Target_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Target_01.png)), `PolygonFantasyKingdom/Prefabs/Props/BattleGround/SM_Prop_Weapon_Rack_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Weapon_Rack_01.png)) | no |
| Smithy yard | `PolygonFantasyKingdom/Prefabs/Props/SM_Prop_Anvil_01` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Anvil_01.png)), `PolygonFantasyKingdom/Prefabs/Props/SM_Prop_Workbench_Forge_01_Preset` ([view](art-assets/PolygonFantasyKingdom__SM_Prop_Workbench_Forge_01_Preset.png)) | no |

### Courtyard NPCs and citizens (`GameTownSetup`, called by `ApplyDefaultCastle`; SIEGE-36)

Facility NPCs take the F interaction for their building (`StationNpc`). Citizens walk between path points. All use `AC_Town_Masc` / `AC_Town_Femn` (Synty Base Locomotion idle, walk, run). The peasant models are shared on purpose between the construction NPC and citizens.

| Role | Model |
|---|---|
| Tavern NPC (`바텐더`) | `PolygonFantasyKingdom/Prefabs/Characters/SM_Chr_Bartender_01` ([view](art-assets/PolygonFantasyKingdom__SM_Chr_Bartender_01.png)) |
| Shop NPC (`상인`) | `PolygonFantasyKingdom/Prefabs/Characters/SM_Chr_Merchant_01` ([view](art-assets/PolygonFantasyKingdom__SM_Chr_Merchant_01.png)) |
| Training NPC (`교관`) | `PolygonFantasyKingdom/Prefabs/Characters/SM_Chr_Rider_01` ([view](art-assets/PolygonFantasyKingdom__SM_Chr_Rider_01.png)) |
| Smithy NPC (`대장장이`) | `PolygonFantasyKingdom/Prefabs/Characters/SM_Chr_Blacksmith_Male_01` ([view](art-assets/PolygonFantasyKingdom__SM_Chr_Blacksmith_Male_01.png)) |
| Construction NPC (`건설 감독`) and citizens | `PolygonFantasyKingdom/Prefabs/Characters/SM_Chr_Peasant_Male_01` ([view](art-assets/PolygonFantasyKingdom__SM_Chr_Peasant_Male_01.png)) |
| Hero hall NPC (`사제`) | `PolygonFantasyKingdom/Prefabs/Characters/SM_Chr_Priest_01` ([view](art-assets/PolygonFantasyKingdom__SM_Chr_Priest_01.png)) |
| Citizens | `PolygonFantasyKingdom/Prefabs/Characters/SM_Chr_Peasant_Female_01` ([view](art-assets/PolygonFantasyKingdom__SM_Chr_Peasant_Female_01.png)), `PolygonFantasyKingdom/Prefabs/Characters/SM_Chr_Monk_01` ([view](art-assets/PolygonFantasyKingdom__SM_Chr_Monk_01.png)), `PolygonFantasyKingdom/Prefabs/Characters/SM_Chr_Nun_01` ([view](art-assets/PolygonFantasyKingdom__SM_Chr_Nun_01.png)), `PolygonFantasyKingdom/Prefabs/Characters/SM_Chr_Jester_01` ([view](art-assets/PolygonFantasyKingdom__SM_Chr_Jester_01.png)), `PolygonFantasyKingdom/Prefabs/Characters/SM_Chr_FortuneTeller_01` ([view](art-assets/PolygonFantasyKingdom__SM_Chr_FortuneTeller_01.png)) |

### Artisan workers (`GameArtisanSetup`; ART-09)

User-approved model: `PolygonFantasyKingdom/Prefabs/Characters/SM_Chr_Blacksmith_Female_01`, distinct from the male smith and peasant citizens. Tool: `PolygonFantasyKingdom/Prefabs/Items/SM_Item_Hammer_01`, parented to the humanoid right hand with identity local rotation after live attachment inspection; all imported colliders are removed. Both use project URP materials under `Art/Town/Materials`; originals are untouched.

Project prefab `Art/Town/Artisans/Artisan.prefab` has no collider or combat actor; the model, Animator, `ArtisanWorkVisual` and hammer remain under `Visual`. `AC_Artisan.controller` copies female Town locomotion and adds the `Working` bool state. `HammerWall.anim` is a project-owned looping copy of `ExplosiveLLC/Crafting Mecanim Animation Pack/Animations/Crafter@Item-Hammer-Wall.FBX`; root motion is off. Runtime parameters and prefab reference live in `Data/GameFlow/Artisans.asset`. Apply on an open `Game.unity` through `ProjectNeo/Setup/Apply Artisan NPCs (ART-09)`.

### Animation (`CharacterModelSetup`, `LadderClimbAnimationSetup`; ART-03, ART-04, ART-11)

No preview images (clips, not prefabs).

| Use | Source |
|---|---|
| Idle, walk, run, strafe (all ground units) | `Synty/AnimationBaseLocomotion/Animations/Polygon/` (`A_Idle_Standing_Masc`, `A_Walk_*_Masc`, `A_Run_*_Masc`) |
| Melee attacks, combat idle, bow load/hold/release, hit, death, crouch | `Kevin Iglesias/Human Animations/Animations/` (`HumanM@` clips) |
| Archer forward walk while drawing | `ExplosiveLLC/Warrior Pack Bundle 2 FREE/Archer Warrior Mecanim Animation Pack/Animations/` (`Archer@Walk`) |
| Flyer hover | `Synty/AnimationBaseLocomotion` (`A_InAir_FallShort_Masc`) |
| Ladder climb up, down and hang (ART-11) | `ExplosiveLLC/Crafting Mecanim Animation Pack/Animations/` (`Crafter@Climb-Up-Loop`, `Crafter@Climb-Down-Loop`, `Crafter@Climb-Idle`), used unchanged. Humanoid, looping, no events. The main animation packs have no ladder clip. Applied by `ProjectNeo/Setup/Ladder Climb Animation (ART-11)` (`LadderClimbAnimationSetup`) to the melee and bow controllers of units and player; measured speeds up 1.316 m/s, down 0.941 m/s. |
| AI fall pose (ART-11) | `Synty/AnimationBaseLocomotion/Animations/Polygon/Masculine/InAir/A_InAir_FallShort_Masc` (same clip as the player Fall state). Non-player units only (`fallPose` in `CAP_Unit_*`), shown while `IFallState.IsFalling`. |
| Player directional locomotion and jump (ART-14) | Player-only `AC_Player_Melee` / `AC_Player_Bow`: eight-direction Synty walks/runs, `A_Sprint_F_Masc`, idle/running/sprinting jump clips, `A_InAir_FallShort_Masc`, `A_Land_IdleSoft_Masc`. Existing combat clips remain on a copied upper-body mask. Source packs stay unchanged. |
| Player thrust (COMBAT-23) | `Synty/AnimationSwordCombat` (`A_Attack_HeavyStab01_Sword`), appended as `Attack5` on `CAP_Player_Melee` by `PlayerMeleeSetup`. The other player directions keep the Kevin `HumanM@` attack clips in the row above. |

### VFX (`VfxSetup`, menu `ProjectNeo/Setup/Battle VFX (ART-10)`; ART-10)

Synty `PolygonParticleFX` sources are used unchanged in `Assets/ThirdParty`. Each applied effect is a project variant (copy) in `Assets/_Project/Art/Vfx/Prefabs`, with its cue asset in `Assets/_Project/Art/Vfx/Cues` and the budget and cue set in `Assets/_Project/Resources/Vfx` (`VfxBudgetSettings`, `BattleVfxCueSet`). Budget values and the runtime design are in [Vfx](Vfx.md).

| Cue | Synty source (`PolygonParticleFX`) | Project variant |
|---|---|---|
| Block / parry spark | `FX_Impact_Metal_01` | `Vfx_BlockSpark` |
| Damage (small blood) | `FX_BloodSplat_Small_01` | `Vfx_FleshHit` |
| Stagger (stars, loop kept) | `FX_StarStunned_01` | `Vfx_Stagger` |
| Heal | `FX_Heal_01` | `Vfx_Heal` |
| Cannon muzzle flash | `FX_CannonShot_01` | `Vfx_CannonMuzzle` |
| Cannon fire-ready spark | `FX_Sparks_01` | `Vfx_CannonReady` |
| Shell explosion | `FX_Explosion_01` | `Vfx_ShellExplosion` |
| Wall collapse | `FX_ShardRock_Explosion_01` | `Vfx_WallCollapse` |
| Collapse dust | `FX_Dust_Big_01` | `Vfx_CollapseDust` |
| Gate break | `FX_Impact_Wood_01` | `Vfx_GateBreak` |

Arrow trail (custom, no pack fit): `Visual/Trail` child (`TrailRenderer` driven by `VfxProjectileTrail`) on `Assets/_Project/Prefabs/UnitBattlePrototype/StraightProjectile.prefab`. Material `Assets/_Project/Art/Vfx/Materials/Vfx_ArrowTrail.mat` (URP Particles/Unlit, transparent). Settings `Assets/_Project/Art/Vfx/Vfx_ArrowTrail.asset` (`VfxTrailSettings`).

### UI (`FantasyHudStyle`, `HudStyleLook`; UI-05, UI-06, UI-10)

UI-14 (`MinimapHudSetup`): mask/layout from `Synty/InterfaceFantasyWarriorHUD/Prefabs/Minimap/HUD_FantasyWarrior_Minimap_Box01`; icon sprites extracted via Editor APIs from `Synty/InterfaceFantasyWarriorHUD/Prefabs/Map_Compass_Icons/` prefabs `Map_FantasyWarrior_Icon_Player01`, `Map_FantasyWarrior_Icon_Ally01`, `Map_FantasyWarrior_Icon_Enemy01`, `Map_FantasyWarrior_Icon_Flag01` (ladders), `Map_FantasyWarrior_Icon_Key01` (gate), `Map_FantasyWarrior_Icon_Tavern01`, `Map_FantasyWarrior_Icon_Treasure01` (shop), `Map_FantasyWarrior_Icon_Target01` (training), `Map_FantasyWarrior_Icon_ShopWeapons01` (smithy), `Map_FantasyWarrior_Icon_Home01` (construction) and `Map_FantasyWarrior_Icon_Star01` (hero hall). All icon names share the full directory prefix above. The border uses `Synty/InterfaceFantasyWarriorHUD/Sprites/HUD/SPR_HUD_FantasyWarrior_Frame_Box_Medium01.png`, tinted steel gray over a charcoal backing. Applied in `Game.unity`; a live camera replaces the sample map. Licensed source assets remain unchanged.

No preview images; see the pack demo scenes and [prep HUD mockups](../mockups/prep-hud-mockups.html).

| Use | Source |
|---|---|
| Frames, parchment, buttons, icons | `Synty/InterfaceFantasyWarriorHUD` sprites (layout from the pack's demo scenes) |
| Title font | `Synty/InterfaceFantasyWarriorHUD/Fonts/Grenze/Grenze-SemiBold SDF` |
| Korean text font | Project font `Assets/_Project/Art/Fonts/NotoSansKR SDF` (not third-party) |
