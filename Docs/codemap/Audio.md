# Runtime Codemap: Audio

> Purpose: Class map for the audio foundation: mixer buses, volume settings, cue rules, the pooled spatial SFX player and the BGM crossfade. | Parent: [codemap/README](README.md) | Related: [Principles](../workflow/Principles.md), [Decisions-Resolved](../plan/Decisions-Resolved.md) (AUDIO-01 entry)

Base path: `Assets/_Project/Scripts/Runtime/Audio/`. Assembly: `ProjectNeo.Runtime`. Namespace: `ProjectNeo.Audio`.

Status: sound effects are wired (`AUDIO-02`, see "Sound effects" below). BGM wiring is `AUDIO-03`. The director lives across scenes (`DontDestroyOnLoad`), so `Title` <-> `Game` loads do not duplicate it or its `AudioListener`.

| Folder | Key Classes | Role |
|---|---|---|
| Audio (pure rules) | `AudioBus` | Persistent enum: `Master = 0`, `Bgm = 1`, `Sfx = 2`, `Ui = 3`, `Voice = 4` (reserved for `Q-83`). Values are saved, so do not renumber. |
| Audio (pure rules) | `AudioVolumeMath` | Linear 0-1 <-> decibel conversion. 0 maps to -80 dB (silent). |
| Audio (pure rules) | `AudioSettingsData` | Per-bus volume and mute flags (JsonUtility fields), `Decibels(bus)`, `EffectiveLinear(bus)` (master x bus, used on the no-mixer path), `Sanitize()` for out-of-range values. Ready for `UI-11` sliders. |
| Audio (pure rules) | `AudioSettingsStore` | Global `audio.json` (not per save slot, not `PlayerPrefs`). Default folder `persistentDataPath/Settings`, saved through a temp file and swap. A missing or broken file gives defaults and sets `LastError`. |
| Audio (pure rules) | `AudioCueRules` | Clip pick that never repeats the previous clip, volume and pitch jitter. Uses a presentation-only `IRandomSource`, never the gameplay random stream, so sound cannot change battle or reward results. |
| Audio (pure rules) | `CueCooldownGate` | Per-cue cooldown: a cue plays only after its cooldown seconds have passed. |
| Audio (pure rules) | `VoiceAllocator` | Fixed-slot voice policy. A per-cue cap replaces the oldest voice of that cue. A full pool steals the lowest priority, then the farthest, then the oldest voice, only when the victim is less important (or equally important and at least as far). Otherwise the new sound is dropped. |
| Audio (pure rules) | `BgmCrossfade` | Two-channel linear crossfade and fade-out. The caller ticks time; the class holds no `AudioSource`. |
| Audio (data) | `AudioCueDefinition` | ScriptableObject for one sound event: clips, bus, volume and pitch with jitter ranges, `spatialBlend` (2D UI to 3D world), min/max distance, `priority` 0-255 (higher = more important), `cooldownSeconds`, `maxVoices` (0 = unlimited). `Create(...)` factory. |
| Audio (data) | `AudioDirectorConfig` | ScriptableObject holding the mixer and the five bus groups, `spatialVoices` 32, `flatVoices` 8. `VolumeParameter(bus)` gives the exposed names `MasterVolume`, `BgmVolume`, `SfxVolume`, `UiVolume`, `VoiceVolume`. `ResourcePath = "Audio/AudioDirectorConfig"`. |
| Audio (runtime) | `AudioDirector` | MonoBehaviour, single instance created on first `Instance` access (or `Create(config, store, random)` in tests), `DontDestroyOnLoad`. Pre-warmed 3D and 2D `AudioSource` pools (no per-shot allocation). `Play` / `PlayAt` (3D sounds beyond max distance from the `AudioListener` are skipped), `PlayBgm` (crossfade; the same cue is not restarted) / `StopBgm` / `PlayStinger`, `SetVolume` / `SetMuted` / `ApplySettings` / `SaveSettings`, `TryGetMixerDecibels`. Uses unscaled time. Never adds an `AudioListener`. A null cue or clip is a silent no-op that returns `false`. |
| Audio (assets) | `ProjectNeoMixer.mixer` (`Assets/_Project/Audio/`) | `Master` with `BGM`, `SFX`, `UI`, `Voice` children and the five exposed volume parameters. |
| Audio (assets) | `AudioDirectorConfig.asset` (`Assets/_Project/Resources/Audio/`) | Config loaded by `AudioDirector` through `Resources.Load`, wired to the mixer above. |
| Editor | `Editor/AudioSetup` | Menu `ProjectNeo/Setup/Audio Foundation (AUDIO-01)`. Idempotently builds the mixer and the config asset. Uses the internal `UnityEditor.Audio.AudioMixerController` API by reflection, because Unity has no public mixer-creation API. `AddGroupToCurrentView` is not called because it throws on a new mixer with no views. |
| Tests (EditMode) | `AudioSettingsTests`, `AudioPlaybackRulesTests` (`Assets/Tests/EditMode/`) | dB math, settings sanitize and JSON round trip, store defaults and broken-file handling, cue clip pick without repeats, jitter ranges, cooldown gate, voice cap, priority and distance stealing. |
| Tests (PlayMode) | `AudioDirectorPlayTests` (`Assets/Tests/PlayMode/`) | Pool reuse and reclaim, cooldown, cap and distance skip, priority stealing, null no-ops, crossfade, mixer routing and dB, no-mixer volume, and `Title` -> `Game` -> `Title` persistence with one `AudioListener`. |

## Sound effects (AUDIO-02)

| Folder | Key Classes | Role |
|---|---|---|
| Audio (data) | `SfxCue` | Persistent enum of every sound effect, grouped by hundreds: combat `0~`, siege and castle `100~`, squad and morale `200~`, UI and preparation `300~`. Values are saved in the cue set, so do not renumber. AUDIO-04 added `SkillStrikeCast = 14`, `SkillStrikeImpact = 15`, `SkillBashImpact = 16`. |
| Audio (data) | `SfxCueSet` | ScriptableObject, `ResourcePath = "Audio/SfxCueSet"`. List of (`SfxCue`, `AudioCueDefinition`) entries. `Get(cue)` returns the first non-empty entry or null. |
| Audio (runtime) | `Sfx` | Static helper: `Play(cue)` (2D), `PlayAt(cue, position)` (3D, or 2D if the definition is flat), `Resolve(cue)`, `UseCueSet(set)` for tests. Loads the set from Resources once. A missing entry or a definition without clips returns `false` and does not create the `AudioDirector`. |
| Flow (runtime) | `BattleSfxPresenter` (`Runtime/Flow/`) | Added by `GameBattleController.Awake` (`GameBattleController.Sfx`). Rescans actors, skill casters, ladders, castle pieces and cannons every 0.25 s like `BattleVfxPresenter`. Listens to the signals in the table below. |
| Flow (runtime) | `PrepSfxPresenter` (`Runtime/Flow/`) | Added by `GameBattleController.Awake` (`GameBattleController.PrepSfx`). Rebinds when `RunLink.State` changes (no sound on rebind). Facility window open and close by polling `GameFacilities.IsOpen`. |
| UI (runtime) | `UiSfxListener` (`Runtime/UI/`) | Created once at game start (`RuntimeInitializeOnLoadMethod`, `DontDestroyOnLoad`). Raycasts the uGUI `EventSystem` under the mouse: a new interactable `Selectable` plays `UiHover`, a left click on it plays `UiClick`. Skipped while the cursor is locked. No per-button setup. |
| Editor | `Editor/SfxSetup` | Menu `ProjectNeo/Setup/Sound Effects (AUDIO-02)`. Creates one `AudioCueDefinition` per `SfxCue` in `Assets/_Project/Audio/Cues/Sfx_<Cue>.asset` and the set in `Assets/_Project/Resources/Audio/SfxCueSet.asset`. Idempotent: keeps tuned values, fills clips only when a definition has none, adds only missing entries. The `Specs` table holds the starting clip, bus, priority, cooldown and voice cap per cue. Menu `ProjectNeo/Setup/Sound Effects - Replace All Clips (AUDIO-04)` (`ApplyReplace`) overwrites every existing definition with its `Specs` values in place (`EditorUtility.CopySerialized`, GUID kept); a definition whose clips are not all found is left untouched. |
| Tests (EditMode) | `SfxCueSetTests` | Enum values, set lookup, no-clip definitions stay silent without creating the director, the project set covers every cue with clips (needs the submodule). |
| Tests (PlayMode) | `SfxMassBattlePlayTests` | 15 battle cues x 20 requests per frame for 30 frames stay within each cue's voice cap and the pool size; cooldown drops repeats; far world sounds are skipped. |

New presentation-only signals added for sound (no rule changes): `CombatProjectile.Launched` / `Impacted` (static), `SiegeLadderState.RaiseStarted` / `Settled`, `ConstructionWorld.GateHeldOpenChanged` / `GateRepaired` / `PieceDismantling`, `GameSquadMorale.SquadBreakingPoint` / `SquadRouted`.

| Signal | Cue |
|---|---|
| `CharacterActor.AttackStarted` | `MeleeSwing` (melee), `BowDraw` (ranged units other than the player) |
| `PlayerBow.IsDrawing` turns on (polled) | `BowDraw` |
| `CombatProjectile.Launched` | `BowRelease` |
| `CombatProjectile.Impacted` with no unit hit | `ArrowStick` |
| `CharacterActor.HitReceivedFrom` / `Died` / `Staggered` / `SwingBounced` | `HitFlesh` / `UnitDeath` / `Stagger` / `SwingBounce` |
| `PlayerGuard.Blocked` | `Block` |
| Player `Health.Changed` (drop) / ratio at or below 0.3 (re-arms at 0.4) | `PlayerHurt` / `LowHealthWarning` |
| `SkillCaster.Cast` | At the caster: `SkillStrikeCast` for skills with a `Damage` or `Stagger` effect, else `SkillCast`. At the center when a unit was affected: `SkillBashImpact` (has `Stagger`), `SkillStrikeImpact` (`Damage` only), else `SkillImpact` (AUDIO-04) |
| `GameConsumables.Used` | `PotionDrink` |
| `CannonModule.Reload` becomes ready (polled) / `Fired` / `CannonShell.Exploded` | `CannonReady` / `CannonFire` / `ShellExplosion` |
| `SiegeLadderState.RaiseStarted` / `Settled` / `Toppled` / `ClimberDislodged` | `LadderRaise` / `LadderSettle` / `LadderTopple` / `ClimberDislodged` |
| Castle piece `Health.Changed` (drop, not dead) | `GateHit` (gate) or `WallHit` |
| `ConstructionWorld.PieceCollapsing` | `GateBreak` (gate) or `WallCollapse` |
| `GateHeldOpenChanged` / `GateRepaired` / `PieceDismantling` | `GateOpen` or `GateClose` / `GateRepair` / `BuildDemolish` |
| `PlacementController.PiecePlaced` / `WeaponMounted` | `BuildPlace` |
| `SquadCommander.SelectionChanged` / `FormationChanged` | `SquadSelect` / `FormationCycle` |
| `SquadCommander.OrderChanged` (not the Move -> Hold arrival) | `OrderMove` / `OrderAttack` / `OrderHold` |
| `GameSquadMorale.SquadBreakingPoint` (state) / `SquadRouted` | `MoraleAwaken` or `MoraleCollapse` / `MoraleRout` |
| `Wallet.Changed` (gold up / down) | `GoldEarn` / `GoldSpend` |
| `FacilityState.Upgraded` / `RunState.PerkAllocated` / `PrepClock.Stepped` / `PreparationInteraction.Waited` | `FacilityUpgrade` / `PerkActivate` / `PrepClockTick` / `PrepWait` |
| `GameFacilities.IsOpen` changes (polled) | `PopupOpen` / `PopupClose` |

Not wired yet: cannon barrel swivel, equipment upgrade in the smithy (only its gold spend plays), unlock screen, and wordless voice (war cries, screams) on the `Voice` bus.

## Asset sourcing (Q-83)

External audio files live in the `Assets/ThirdParty` submodule (`ProjectNeo-Assets`), each under 100 MB. Free CC0 or royalty-free sources come first; Asset Store packs only where free ones fall short. Voice is wordless (shouts, war cries, grunts, screams). BGM is one track per phase plus stingers, with a boss track crossfade. Rules: [Decisions-Resolved](../plan/Decisions-Resolved.md) (Q-83 row).

Applied sound effect sources (all CC0 1.0, downloaded 2026-12-10). The Kenney folders keep the pack's `License.txt`; the OpenGameArt files have no license file, so this table is their record:

| Folder under `Assets/ThirdParty/Audio/` | Pack | Author | Source |
|---|---|---|---|
| `Kenney/RpgAudio` (51 `.ogg`) | RPG Audio | Kenney Vleugels (Kenney.nl) | https://kenney.nl/assets/rpg-audio |
| `Kenney/ImpactSounds` (130 `.ogg`) | Impact Sounds | Kenney Vleugels (Kenney.nl) | https://kenney.nl/assets/impact-sounds |
| `Kenney/InterfaceSounds` (100 `.ogg`) | Interface Sounds | Kenney Vleugels (Kenney.nl) | https://kenney.nl/assets/interface-sounds |
| `Kenney/UiAudio` (51 `.ogg`) | UI Audio | Kenney Vleugels (Kenney.nl) | https://kenney.nl/assets/ui-audio |
| `OpenGameArt/BattleAtSea` (5 `.ogg`: `cannon_fire`, `cannon_hit`, `cannon_hit_wall`, `cannon_hit_wall_no_splash`, `cannon_miss`) | Battle at sea | Thimras | https://opengameart.org/content/battle-at-sea |

Purchased Asset Store packs added in AUDIO-04 (licensed; repository stays private):

| Folder under `Assets/ThirdParty/Audio/` | Pack | Used for |
|---|---|---|
| `Book of the Dead - URP/New Content/Audio/Battle Sound Library` (3,800 `.wav`, about 1.1 GB) | Book of the Dead (Infinity PBR / Magic Pig Games) battle sound library | Melee swing, hits, blocks, bow, arrow impacts, physical and magic skills, gate hit/break, demolish, gate repair |
| `User Interface Dark Fantasy/AUDIO` (390 `.wav`) | User Interface Dark Fantasy sound pack | UI hover/click, gold, facility upgrade, perk, prep wait, potion, low health, squad orders, morale stingers |

The pack's shared `Magic Pig Games (Infinity PBR)` code and art were not kept; only the audio folders were moved into the submodule. Kenney and OpenGameArt clips remain for cannons, ladders, wall hit/collapse, gate open/close, build place, the prep clock tick, and popup open/close (Kenney RPG `bookOpen` / `bookClose`). Horns, drums and wordless voices are still missing (Q-83), so squad order and morale cues use UI pack sounds. The full clip-to-cue table is `SfxSetup.Specs`.
