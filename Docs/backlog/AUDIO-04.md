---
id: AUDIO-04
title: Sound Asset Import & SFX Replacement
status: In Progress
assignee: youngho
branch: feature/audio-04
area: AUDIO
depends_on: [AUDIO-02]
created: 2026-12-10
---

# AUDIO-04 — Sound Asset Import & SFX Replacement

## Scope & Completion Criteria

Add the newly bought sound packs to the project and replace the free CC0 clips and placeholders wired in `AUDIO-02` ([codemap/Audio](../codemap/Audio.md)) with better-matching clips from them.

### New Sound Packs

- `Book of the Dead - URP` (Infinity PBR): `New Content/Audio/Battle Sound Library` (about 3,800 clips; combat, weapons, battle).
- `User Interface Dark Fantasy`: `AUDIO/` (about 390 clips; clicks, equip, notification, pickup/place, success/bonus/fail, swipe/whoosh).
- Moving the pack files into the `Assets/ThirdParty` submodule is done by the user, not by this task's agent work.

### Planned Scope

1. **Asset placement**: after the user moves the packs into `Assets/ThirdParty`, confirm the clips import and the submodule pointer is updated in the main repository.
2. **SFX replacement**: re-point `SfxCue` definitions in the `SfxCueSet` to the new clips, starting with the `AUDIO-02` placeholders (squad order chimes, morale bell stingers) and weak CC0 matches (melee hits, projectile, siege, UI hover/click).
3. **Gaps from AUDIO-02** (optional, only if suitable clips exist): cannon barrel swivel, smithy equipment upgrade, unlock screen, Voice bus shouts.
4. **Docs**: record the new pack sources and the cue-to-clip mapping in [codemap/Audio](../codemap/Audio.md) (Asset sourcing).

### Asset Placement (done 2026-12-10, not committed yet)

- Moved with `AssetDatabase.MoveAsset` (GUIDs kept) to `Assets/ThirdParty/Audio/Book of the Dead - URP` and `Assets/ThirdParty/Audio/User Interface Dark Fantasy`. Compile passed. Largest file is about 15 MB (under the 100 MB limit); the Book of the Dead folder is about 1.1 GB.
- Left in `Assets/` for a user decision: `Magic Pig Games (Infinity PBR)` (shared code and art installed with Book of the Dead, about 511 MB, 117 scripts, no audio) and `_TerrainAutoUpgrade` (one auto-generated terrain layer).

### Progress

- Candidates below applied (2026-12-10): `SfxSetup.Specs` now points at the new clips, and the new menu `ProjectNeo/Setup/Sound Effects - Replace All Clips (AUDIO-04)` (`SfxSetup.ApplyReplace`) overwrote the existing cue assets in place (GUIDs kept). Result: `replaced=48 missingClips=0`; 36 cue assets changed, the 12 kept cues were identical. Pitch tweaks: `UnitDeath` 0.85, `MoraleRout` 0.85, `GateBreak` 0.7; morale bell pitches and coin pitches removed.
- User listening pass (2026-12-10): all candidates kept except two changes.
  - `PopupOpen` / `PopupClose` reverted to Kenney `open_001` / `close_001` (user preferred the old sounds).
  - Skill sounds split: every skill shared the magic `SkillCast` / `SkillImpact`, so `skill_shield_bash` sounded like `skill_healing_light`. Added `SfxCue.SkillStrikeCast = 14` (`Miss_Hit`, pitch 0.85), `SkillStrikeImpact = 15` (`Comb/Sword/OnFlesh` 20-25) and `SkillBashImpact = 16` (`Comb/Shield/OnFlesh` 10-15). `BattleSfxPresenter.OnSkillCast` picks them by effect: any `Stagger` effect → strike cast + bash impact; `Damage` without stagger → strike cast + strike impact; others (heal, buff, debuff, morale) keep the magic cues.
- Second listening pass (2026-12-10): Kenney popup sounds also rejected → `PopupOpen` / `PopupClose` now Kenney RPG `bookOpen` / `bookClose`. `SkillBashImpact` was too sharp → now the raw thud layer `BotD/Battle/Shield/Impact` (`Shield_On_Flesh_Impact_1-5`), pitch 0.8. Alternatives offered to the user: popup — `UI/PICKUP_PLACE/SFXUI_Inventory_PlaceCloth`, Kenney RPG `cloth1-4` / `handleSmallLeather`, `UI/SWIPE_WHOOSH/SFXUI_Swipe`; bash — `BotD/Battle/Club/Club On Flesh/Impact`, `BotD/Battle/Fist/Fist On Flesh/Impact`.
- Third listening pass (2026-12-11): popup book sounds and the thud bash approved. `MeleeSwing` changed from `Miss_Hit` to the sword layer `BotD/Battle/Sword/Sword_On_Flesh/Sword` (`Sword_On_Flesh_Sword_1-5`, about 1.1 s) by user choice; `SkillStrikeCast` keeps `Miss_Hit`.
- Not yet: listening check of the new swing, full test suite, submodule commit, `codemap/Audio` sourcing update.

### Replacement Candidates (chosen by file name, not yet heard)

`BotD` = `Book of the Dead - URP/New Content/Audio/Battle Sound Library`, `Comb` = `BotD/_Combined Clips (Battle)`, `UI` = `User Interface Dark Fantasy/AUDIO`.

| Cue | Current (AUDIO-02) | Candidate |
|---|---|---|
| `MeleeSwing` | Kenney `knifeSlice` | `BotD/Battle/Sword/Sword_On_Flesh/Sword` (user pick; first candidate `Miss_Hit` replaced) |
| `HitFlesh` | `impactPunch_medium` | `Comb/Sword/OnFlesh` (pick 8) |
| `Block` | `impactMetal_heavy` | `Comb/Sword/OnMetal` (pick 6) |
| `SwingBounce` | `impactPlate_light` | `Comb/Shield/Impacts` |
| `UnitDeath` | `impactSoft_heavy` | `Comb/Club/OnFlesh` (pitch down) — weak match |
| `PlayerHurt` | `impactPunch_heavy` | `Comb/Axe/OnFlesh` |
| `LowHealthWarning` | `error_008` | `UI/NOTIFICATION/SFXUI_NotificationNegative` |
| `Stagger` | `impactGeneric_light` | `Comb/Shield/OnFlesh` |
| `BowDraw` | `creak1-3` | `BotD/Battle/Bow & Arrow/Arrow Pulled Back` |
| `BowRelease` | `pluck_001-002` | `BotD/Battle/Bow & Arrow/Arrow Shot` |
| `ArrowStick` | `impactWood_light` | `Comb/Arrow/OnWood` + `Comb/Arrow/OnFlesh` |
| `SkillCast` | `maximize_004/006` | `BotD/Magic (Mono)/Generic/Buff` or `Warmup Short` per element |
| `SkillImpact` | `impactGlass_heavy` | `BotD/Magic (Mono)/<Element>/Hit` (element to be decided) |
| `PotionDrink` | `glass_001-003` | `UI/EQUIP/SFXUI_Inventory_EquipPotion_Set01-02` |
| `GateHit` | `impactWood_heavy` | `Comb/Club/OnWood` |
| `BuildDemolish` | `impactPlank_medium` | `BotD/Battle/Breaks/Wood Weapon` |
| `GateBreak` | `impactWood_heavy` (pitch 0.7) | `BotD/Battle/Breaks/Shield Break` (pitch down) — weak match |
| `ClimberDislodged` | `impactSoft_heavy` | `Comb/Club/OnFlesh` |
| `GateRepair` | `chop` | `BotD/Battle/Axe/Axe On Wood/Axe` |
| `SquadSelect` | `select_002` | `UI/CLICKS/SFXUI_ClickSelect_SetXX` |
| `OrderMove` | `confirmation_001` | `UI/CLICKS/SFXUI_ClickConfirm` |
| `OrderAttack` | `confirmation_003` | `UI/PICKUP_PLACE/SFXUI_Inventory_PlaceWeaponSword` |
| `OrderHold` | `back_002` | `UI/PICKUP_PLACE/SFXUI_Inventory_PlaceArmor_Set01` |
| `FormationCycle` | `switch_002` | `UI/SWIPE_WHOOSH/SFXUI_Swipe` |
| `MoraleAwaken` | bell (pitch 1.1) | `UI/SUCCESS_BONUS_FAIL/SFXUI_BonusUnlock` |
| `MoraleCollapse` | bell (pitch 0.7) | `UI/SUCCESS_BONUS_FAIL/SFXUI_Fail` |
| `MoraleRout` | bell (pitch 0.55) | `UI/SUCCESS_BONUS_FAIL/SFXUI_Fail` (heavier set, pitch down) |
| `UiHover` | `rollover2` | `UI/CLICKS/SFXUI_ClickSelect` (softest set, low volume) |
| `UiClick` | `click1` | `UI/CLICKS/SFXUI_ClickSelect_Set01` |
| `PopupOpen` | `open_001` | kept (new candidate rejected by ear) |
| `PopupClose` | `close_001` | kept (new candidate rejected by ear) |
| `GoldEarn` | `handleCoins` | `UI/PICKUP_PLACE/SFXUI_Inventory_PickUpCoins` |
| `GoldSpend` | `handleCoins2` | `UI/CLICKS/SFXUI_ClickBuy_Set01` |
| `FacilityUpgrade` | `impactPlate_heavy` | `UI/COMBINE/SFXUI_Inventory_Combine` |
| `PerkActivate` | `maximize_001` | `UI/SUCCESS_BONUS_FAIL/SFXUI_Bonus` |
| `PrepWait` | `bong_001` | `UI/NOTIFICATION/SFXUI_Notification` |

- Keep current clips (no fitting file in the new packs): `CannonReady`, `CannonFire`, `ShellExplosion`, `LadderRaise`, `LadderSettle`, `LadderTopple`, `WallHit`, `WallCollapse`, `GateOpen`, `GateClose`, `BuildPlace`, `PrepClockTick`.
- New-pack candidates for AUDIO-02 gaps: smithy equipment upgrade → `UI/EQUIP/SFXUI_Inventory_EquipWeapon`; unlock screen → `UI/SUCCESS_BONUS_FAIL/SFXUI_BonusUnlock`. Cannon swivel and Voice bus shouts still have no source (no horns, drums or voices in either pack).

### Out of Scope

- BGM playback (`AUDIO-03`).
- Non-audio content in the packs (models, materials, UI art from `Magic Pig Games (Infinity PBR)` shared files).

### Completion Criteria

- Every `SfxCue` resolves to a clip with no missing references (`ProjectNeo/Setup/Sound Effects` reports none missing).
- `SfxCueSetTests` and `SfxMassBattlePlayTests` pass; full suite run once before commit.
- Manual listening checklist provided (Title UI, Preparation, Battle combat/siege/squad cues).
