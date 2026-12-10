# Code, Scene & Asset Map Index

Last Updated: 2026-11-13 13:17:37 (KST)

> Purpose: Route to module-level code, scene, and test maps. | Parent: [INDEX](../INDEX.md) | Related: [Principles](../workflow/Principles.md), [Status](../plan/Status.md)

Base runtime path: `Assets/_Project/Scripts/Runtime/`. Assembly: `ProjectNeo.Runtime`. Namespace: `ProjectNeo.<Folder>`.

**Module layers** (`TOOL-runtime-layering`, decided in `Q-79`): a module references only its own layer and lower layers; same-layer references go both ways. Low to high: 1 `Core`, `Stats`, `Controls`, `Audio`, `Vfx`; 2 `Meta`, `Morale`; 3 `Economy`, `Characters`, `Combat`, `Squads`, `Skills` (combat core); 4 `Walls`, `Stages`, `Facilities`; 5 `Siege`; 6 `Run`; 7 `Flow`, `UI`, `Town` (app top). When lower code needs a higher system, move the shared type down or add an interface/hook in the lower layer (for example `Combat/IUnitTraversal`, `IFallState`, `UnitTraversalHooks`). New modules must be added to the map in `RuntimeLayeringTests`, which reads compiled IL and fails on any upward reference.

| File | Scope Covered |
|---|---|
| [Scenes.md](Scenes.md) | Immediate playable scene list (`Title.unity`, `Game.unity`, prototypes) and game scene controls |
| [PrototypeScenes.md](PrototypeScenes.md) | Detailed controls, assets, and rules for B-2, B-3, B-4, B-5, B-5.4, and Siege prototype scenes |
| [CombatAndSquads.md](CombatAndSquads.md) | `Core`, `Stats`, `Characters`, `Combat`, `Squads`, `Morale`, `SquadCommandHud` |
| [WallsAndSiege.md](WallsAndSiege.md) | `Walls`, `Siege`, `SiegeHud`, `SiegeStatusHud` |
| [FlowRunEconomy.md](FlowRunEconomy.md) | `Economy`, `Facilities`, `Flow`, `Run`, `Meta`, `Town`, `TitleScreen`, `GameFlowHud`, `RuntimeSystemFont` |
| [EditorAndTests.md](EditorAndTests.md) | `Assets/_Project/Scripts/Editor/` setup/build scripts and `Assets/Tests/` EditMode/PlayMode suites |
| [Audio.md](Audio.md) | `Assets/_Project/Scripts/Runtime/Audio/` mixer buses, volume settings, cue rules, pooled spatial SFX director and BGM crossfade (AUDIO-01) |
| [Vfx.md](Vfx.md) | `Assets/_Project/Scripts/Runtime/Vfx/` pooled presentation-only battle VFX director, cue and budget data, arrow trail, and `Flow/BattleVfxPresenter` signal wiring (ART-10) |
| [ArtAssets.md](ArtAssets.md) | Third-party (`Assets/ThirdParty`) packs per role and every applied model, weapon, building piece, animation and UI asset |
