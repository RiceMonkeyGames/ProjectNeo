# ART-12 | 2026-12-11 | Art - Dedicated Hero Models & UI Portraits

## Scope and ownership

- Requester/assignee: `youngho`. Branch: `feature/art-12`.
- Each hero (Swordsman, Archer, Knight, Paladin) gets its own body model and weapon, and heroes, generic soldiers and the player get UI portraits in the thumbnail slots reserved by UI-07 / UI-13.
- Completed on user approval (2026-12-11) after an in-game check by the user.

## Decisions (user, 2026-12-11)

- Model picks: Swordsman `Chr_FantasyHero_Preset_5`, Archer `Chr_FantasyHero_Preset_12`, Knight `PolygonDungeon` `Character_Hero_Knight_Male`, Paladin `Chr_FantasyHero_Preset_47` body with a bare head, short hair and beard on the gold/white atlas dyed blond. Full paths, atlases and weapons: [ArtAssets](../../codemap/ArtAssets.md#hero-bodies-and-portraits-heromodelsetup-menu-projectneosetupapply-hero-models-art-12-heroportraitsetup-menu-projectneosetupcapture-unit-portraits-art-12-art-12).
- `Synty/SidekickCharacters` was checked for the paladin and has no knight or paladin outfit parts.
- Weapons were picked from the model's own pack (the archer keeps the shared Kingdom bow); the user did not ask to change them.
- The tavern re-roll keeps drawing from the tavern level that stocked the prep phase (PREP-12 rule kept). Knight and Paladin appear only after their meta unlock and from tavern level 2 / 3 in the next prep phase; this was explained, not changed.

## Changes

- `HeroModelSetup` (menu `ProjectNeo/Setup/Apply Hero Models (ART-12)`) creates `Prefabs/Heroes/hero_<id>.prefab` variants of `allied_melee` / `allied_ranged` through the new `CharacterModelSetup.ApplyHeroModel`, which reuses the base unit's controller and animation profile. `HeroDefinition.UnitPrefab` points to them. `CharacterModelSetup.Apply` reruns it after rebuilding controllers.
- `PolygonFantasyHeroCharacters` uses a Built-in pipeline shader (magenta in URP), so heroes get URP Lit materials with the pack's baked color atlases. Disabled modular parts are deleted from the prefabs. The paladin's blond atlas is a project copy (`Art/Characters/Heroes/PolygonFantasyHero_Texture_03_A_Blond.png`).
- `HeroDefinition` and `SoldierDefinition` gained an optional `Portrait` sprite. `HeroPortraitSetup` (menu `ProjectNeo/Setup/Capture Unit Portraits (ART-12)`) renders 256px portraits to `Art/UI/Portraits/` for the four heroes, `allied_melee`, `allied_ranged` and the player, and assigns them.
- Portraits show in tavern, hero hall and barracks tiles (`FacilityEntryBuilder`), organization rows (`OrganizationRowView.Show(..., portrait)`, `GameSquadOrganization.PortraitOf`) and the equipment window portrait box (`GameEquipment.ConfigurePortrait`, new `SPR_Portrait` node in `Game.unity` and `EquipmentWindowLayout`). Missing portraits keep the old empty slot.
- `GameUnitSpawner.HireAtTavern` now places each hired hero on a scattered slot in front of the tavern (same rule as recruits and restored heroes), so several hires no longer stand on one point.
- `ArtAssetPreviewCapture` reads the `_Texture` atlas when a material has no `_MainTex`, so FantasyHero previews are no longer white.

## Verification

- Compile passed with no `error CS`.
- EditMode: 1256/1256 passed. PlayMode `Fast` category: 91/91 passed. PlayMode Game-scene classes touched by this change: `GameOrganizationPlayTests` 4, `GameEquipmentPlayTests` 4, `GameFacilityPlayTests` 13, `GameBarracksPlayTests` 2, `GameCarryOverPlayTests` 1, `GameSquadMovePlayTests` 1 (25/25 passed; `GameTavernPlayTests` 2/2 passed earlier in the same session).
- Not run: the remaining Game-scene PlayMode classes (about 180 cases); the user chose a scoped run because the full suite is slow.
- Manual: the user checked hero models, portraits and the hire placement fix in play (2026-12-11).
