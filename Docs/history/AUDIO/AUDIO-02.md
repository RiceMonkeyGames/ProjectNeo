# AUDIO-02 | 2026-12-10 | AUDIO - Combat, Siege & UI SFX Wiring

> Purpose: Verification & completion log. | Parent: [history/README](../README.md) | Related: [codemap/Audio](../../codemap/Audio.md), [AUDIO-01](AUDIO-01.md), [Q-83](../Q/Q-83.md)

- **Assignee**: `신용준` | **Branch**: `feature/audio-02` | **Claim commit**: `88521e7`
- **Scope**: production sound effects for combat, siege and castle, squad commands and morale, preparation and UI, on top of the AUDIO-01 director. BGM is `AUDIO-03`.
- **User decisions** (2026-12-10):
  - Source free CC0 packs: Kenney RPG Audio, Impact Sounds, Interface Sounds, UI Audio, and five cannon files from OpenGameArt "Battle at sea" (Thimras). Files live in `Assets/ThirdParty/Audio`; sources are recorded in [codemap/Audio](../../codemap/Audio.md) (Asset sourcing).
  - Where no signal existed, add small presentation-only C# events in the owning class instead of polling.
  - Wire all four groups (combat, siege, squad and morale, UI) in one branch.
- **Built**:
  - `SfxCue` (48 persistent cues), `SfxCueSet` (Resources), static `Sfx` helper. No rule code references audio.
  - `BattleSfxPresenter` and `PrepSfxPresenter` (added by `GameBattleController.Awake`), `UiSfxListener` (global hover and click for every uGUI `Selectable`).
  - New signals: `CombatProjectile.Launched` / `Impacted`, `SiegeLadderState.RaiseStarted` / `Settled`, `ConstructionWorld.GateHeldOpenChanged` / `GateRepaired` / `PieceDismantling`, `GameSquadMorale.SquadBreakingPoint` / `SquadRouted`.
  - `Editor/SfxSetup` (menu `ProjectNeo/Setup/Sound Effects (AUDIO-02)`): created 48 cue definitions and the set, no missing clips.
- **Placeholders**: squad order cues use interface chimes and morale stingers use a pitched bell until CC0 horn, drum and wordless voice files are found (Q-83).
- **Not wired**: cannon barrel swivel, smithy equipment upgrade (gold spend only), unlock screen, Voice bus shouts.
- **Shared files**: `GameBattleController.cs` is also being split by `TOOL-split-flow-run-files` (`youngho`); this task only adds one block after the VFX setup. Combat, siege and wall classes got event declarations only.
- **Automated Verification**: Unity compile passed. The full suite was **not run**: the editor was closed at finish time and the user chose to merge without it. Run `Tools/Agent/unity-verify.ps1 -Mode all` on the next session. New tests: EditMode `SfxCueSetTests`, PlayMode `SfxMassBattlePlayTests` (15 battle cues x 20 requests per frame for 30 frames stay within each cue's voice cap and the 40-voice pool).
- **Not verified**: listening by ear in play (left to the user), standalone build.
