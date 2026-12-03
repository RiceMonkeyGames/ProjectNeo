# CONTENT-02 | 2026-12-04 | Content - Alternate Stage Bosses

> Purpose: Task history. | Parent: [history/README](../README.md) | Related: [MoraleAndWave](../../design/MoraleAndWave.md), [SIEGE-09](../SIEGE/SIEGE-09.md), [Q-61](../Q/Q-61.md), [WallsAndSiege codemap](../../codemap/WallsAndSiege.md), [CombatAndSquads codemap](../../codemap/CombatAndSquads.md), [FlowRunEconomy codemap](../../codemap/FlowRunEconomy.md), [EditorAndTests codemap](../../codemap/EditorAndTests.md)

Status: **Done** on user confirmation after manual play (2026-12-04).

Branch: `feature/content-02`. Owner: SeongminHwang. Claim synchronized to develop (`docs: claim CONTENT-02`, `7e2fae3`).

## Decisions (user, 2026-12-03)

The user chose option B of three options: A keeps the seven bosses and adds three alternates with existing roles; B keeps the seven and adds three alternates with new roles; C rebuilds all ten. Stages 1, 3, 5 and 7 keep their fixed boss. Stages 2, 4 and 6 pick between the regular and the alternate boss 50:50 at run start. Art is split into ART-15 (user, 2026-12-03).

| Stage | Boss | Base enemy | Role | HP / ATK / DEF | Size | Special | Reward |
|---|---|---|---|---|---|---|---|
| 2 (alt. of Duelist) | Troll Brute `boss_troll_brute` (`트롤 돌격대장`) | Ladder | Charger | 500 / 26 / 5 | x1.5 | Charge: targets a player/hero on the ground 6-12 m away with a clear NavMesh line; 1.0 s crouch tell, then 14 m/s up to 12 m for 1.5x ATK; knockback 3 m over 0.25 s plus 0.8 s movement lock; guard reduces damage but not knockback; 10 s cooldown | 40 gold, 2 bone |
| 4 (alt. of War Captain) | Goblin Shaman King `boss_goblin_shaman_king` (`고블린 주술왕`) | Ladder | Summoner | 550 / 21 / 5 | x1.5 | Every 15 s (first one 15 s after release): 1.5 s cast tell, then 3 `enemy_ladder` within 4 m; max 6 alive; summons give no gold, materials or score and die when the king dies | 60 gold, 3 hide |
| 6 (alt. of Sky Hunter) | Medusa `boss_medusa` (`메두사`) | Archer | Controller | 550 / 24 / 3 | x1.4 | Every 14 s marks a 4 m circle for 1.5 s at the largest group of wall-top soldiers/heroes within 25 m; soldiers/heroes inside are frozen 2.5 s (uses the parry stagger `BeginStagger`); the player is never frozen but moves 50% slower for 2.5 s if inside | 80 gold, 2 bone, 2 hide |

## Implementation Choices

- The alternate pick is derived from the run seed (`RunState.BossSeedFor` / `UsesAlternateBoss`), so the saved seed keeps the same boss on Continue. No new save field.
- Wall-top vs ground uses `BossFooting` (standing on a `PlacedStructure` at least 1 m above that structure's base). The Game scene's basin field sits about 1.5 m above the castle origin, so origin-height checks were wrong.
- The player is not counted when Medusa picks the circle position, but is slowed if inside.
- Tell visuals are placeholder flat discs (`BossTellMarker`), and a `Visual` squash for the troll wind-up, until ART-15.
- Shared code touched with opt-in hooks (teammate review requested):
  - `ImpactMotion` now pushes a `CharacterController` body through `Move`. Only the player has one; enemies keep the NavMesh/transform paths.
  - `PlayerInputController.Move` ignores walking input while `CharacterActor.IsMovementLocked`.
  - `BattleEnemySpawner` unit creation is extracted into `CreateUnit`, plus a new `SpawnAt`.
  - `GameBattleController.SpawnSummon` registers summons in `enemies` only, so victory and retreat see them, but `enemyIds`, kill tallies and the intel preview do not.

## Changes

- Runtime data/rules: `BossRole` adds `Charger = 4`, `Summoner = 5`, `Controller = 6`. `BossDefinition` adds charge/summon/freeze fields with `WithCharge` / `WithSummon` / `WithFreeze`. `StageWave.alternateBoss`. `BossRules.PicksAlternate`, `Choose`, `CanCharge`, `ChargeDamage`, `SummonCount`, `BestFreezeCenter`, `InCircle`, `FreezePlayerModifiers`. `EncounterPlan.FromStage(stage, cell, alternateBoss)`. `GameBattleController.DefaultEncounter(config, stage, alternateBoss)`; `BuildPlan` uses `RunState.UsesAlternateBoss`.
- Runtime battle: `Siege/BossCharger`, `Siege/BossSummoner`, `Siege/BossFreezeCaster`, `Siege/BossFooting`, `Siege/BossTellMarker`. `BossUnit.SummonHandler` and the role components are added in `Setup`.
- Run: `Run/RunStateBoss.cs`.
- Editor: `Editor/AlternateBossSetup`, menu `ProjectNeo/Setup/Create Alternate Stage Bosses (CONTENT-02)` (idempotent; runs `BossSetup.Apply` first). Creates `boss_troll_brute`, `boss_goblin_shaman_king` and `boss_medusa` assets, and fills `alternateBoss` on the last wave of Stage02, Stage04 and Stage06.
- Tests: EditMode `AlternateBossRulesTests` (7) and `StageCatalogDataTests.ProjectStages_TwoFourAndSixHaveAlternateBosses_TenInTotal`; PlayMode `GameAlternateBossPlayTests` (3: summoner, charger, controller).
- Docs: [MoraleAndWave](../../design/MoraleAndWave.md), codemaps [WallsAndSiege](../../codemap/WallsAndSiege.md), [CombatAndSquads](../../codemap/CombatAndSquads.md), [FlowRunEconomy](../../codemap/FlowRunEconomy.md), [EditorAndTests](../../codemap/EditorAndTests.md).

## Not in Scope / Follow-ups

- Boss models and art: ART-15.
- Directional attack and guard for bosses: COMBAT-24.
- Value tuning after playtests (HP, charge, summon, freeze and rewards).
- Teammate review of the shared hooks (`ImpactMotion`, `PlayerInputController`, `BattleEnemySpawner`, `GameBattleController.SpawnSummon`).
- Summoned ladder soldiers use the plain ladder soldier model until art.

## Verification

2026-12-04, `Tools/Agent/unity-verify-local.ps1 -Mode all -SkipDotnet`: `COMPILE=PASSED`; `EDITMODE=PASSED (Total=1216 Passed=1216 Failed=0)`. PlayMode outlived the script's 180 s wait (`PLAYMODE=TIMEOUT`); the same run finished in the editor with `completed` 474/474 passed, 0 failed (read through `unity command test status`). `code-rules-check.ps1`: 0 violations. Assets were created through the `ProjectNeo/Setup/Create Alternate Stage Bosses (CONTENT-02)` menu (Editor API), not hand-edited.
- Verified scope: pure rules (EditMode), real stage data (EditMode), Game scene integration for summon/charge/freeze (PlayMode, with shortened timings and test-placed wall-top soldiers). Manual play confirmed by the user on 2026-12-04. Standalone build not run.
