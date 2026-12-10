# AUDIO-04 | 2026-12-11 | AUDIO - Sound Asset Import & SFX Replacement

> Purpose: Verification & completion log. | Parent: [history/README](../README.md) | Related: [codemap/Audio](../../codemap/Audio.md), [AUDIO-02](AUDIO-02.md), [Q-83](../Q/Q-83.md)

- **Assignee**: `youngho` | **Branch**: `feature/audio-04` | **Claim commit**: `7ce91630`
- **Scope**: import two purchased sound packs into the `Assets/ThirdParty` submodule and replace the AUDIO-02 CC0 clips and placeholders with better matches. BGM stays in `AUDIO-03`.
- **Asset placement**:
  - Moved with `AssetDatabase.MoveAsset` (GUIDs kept) to `Assets/ThirdParty/Audio/Book of the Dead - URP` (battle sound library, 3,800 `.wav`, about 1.1 GB, largest file about 15 MB) and `Assets/ThirdParty/Audio/User Interface Dark Fantasy` (390 `.wav`). Submodule commit `c688ce17d` on `ProjectNeo-Assets` `main` (only these two folders; unrelated local Synty changes were left out).
  - Not kept: the `Magic Pig Games (Infinity PBR)` shared folder that came with Book of the Dead (code and art, no audio) was removed from `Assets/` outside this task. `Assets/_TerrainAutoUpgrade` (one auto-generated terrain layer) stays untracked for the user to decide.
- **Built**:
  - `SfxSetup.Specs` changes 36 of the 48 AUDIO-02 cues (combat hits, swing, bow, skills, potion, low health, gate hit/break, demolish, gate repair, squad orders, morale stingers, UI hover/click, popup, gold, facility upgrade, perk, prep wait). Kept 12: cannons, ladders, wall hit/collapse, gate open/close, build place, prep clock tick.
  - New menu `ProjectNeo/Setup/Sound Effects - Replace All Clips (AUDIO-04)` (`SfxSetup.ApplyReplace`) overwrites existing cue definitions in place with `EditorUtility.CopySerialized`; a definition whose clips are not all found is left alone.
  - Skill sounds split by effect: new `SfxCue.SkillStrikeCast = 14`, `SkillStrikeImpact = 15`, `SkillBashImpact = 16`. `BattleSfxPresenter.OnSkillCast` plays strike cast for skills with `Damage` or `Stagger`, bash impact when `Stagger` is present, strike impact for damage only; support skills keep the magic `SkillCast` / `SkillImpact`.
- **User listening decisions** (2026-12-10 to 2026-12-11):
  - Popup open/close: UI pack swipe/close rejected, Kenney `open_001` / `close_001` rejected; final Kenney RPG `bookOpen` / `bookClose`.
  - Shield bash sounded like healing light (all skills shared one magic cue) → split above; bash impact uses the raw thud layer `Battle/Shield/Impact` at pitch 0.8.
  - Melee swing: `Miss_Hit` replaced by the sword layer `Battle/Sword/Sword_On_Flesh/Sword` (about 1.1 s); `SkillStrikeCast` keeps `Miss_Hit` at pitch 0.85.
- **Automated Verification**: `code-rules-check.ps1` passed. `unity-verify.ps1 -Mode all`: compile passed, EditMode 1256/1256 passed, PlayMode failed 1 test, `GameFlowPlayTests.BattleHold_CancelsOnReleaseAndStartsOnceAtCurrentWallPose` (expected `Battle`, was `Preparation`; fails again when run alone). Judged unrelated: this task does not touch flow or input, and the test was rewritten in `fdbfdb66` (PERF-playmode-test-speed) to wait at most 120 frames for the battle-start hold. Not re-run on `develop`. The user chose to commit anyway. `SfxSetup.ApplyReplace`: `missingClips=0`.
- **Not verified**: full listening pass in a large battle for the longer swing clip (volume 0.6, 6 voices), standalone build.
- **Follow-ups**: fix the `BattleHold` PlayMode test; AUDIO-02 gaps still open (cannon swivel, smithy equipment upgrade, unlock screen, wordless voices); horns and drums for squad orders and morale (Q-83).
