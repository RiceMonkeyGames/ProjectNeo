# COMBAT-24 | 2026-12-04 | COMBAT - Boss Directional Combat

> Purpose: Task record. | Parent: [history/README](../README.md) | Related: [Combat](../../design/Combat.md), [CombatAndSquads codemap](../../codemap/CombatAndSquads.md), [WallsAndSiege codemap](../../codemap/WallsAndSiege.md), [COMBAT-21](COMBAT-21.md), [COMBAT-23](COMBAT-23.md)

- Owner: SeongminHwang.
- Status: Done (pending manual play confirmation by the user).
- User decisions (2026-12-04):
  - The boss tells its direction by pose only, shown for 0.8 s before the attack.
  - The player's guard direction is set by the mouse while right click is held.
  - The boss reads a readied player swing after 0.4 s, guards with a 50% chance, and cuts the matching swing by 80%.
  - Directional combat is on for boss_duelist, boss_war_captain, boss_warlord and boss_troll_brute.
- Implementation:
  - `Combat/DirectionalCombatRules` (pure): `Mirror`, `Blocks(guardSide, attack)`, `GuardAgainst`, `GuardArcAngle`, `RandomDirection(IRandomSource)`, `RollsGuard`, `GuardedDamage`. Attack direction is from the attacker's view; guard side is from the defender's view.
  - `Combat/IAttackGate` (`Allows(CharacterActor target)`) is asked by `CharacterActor.TryAttack(target)` for targeted attacks after all other checks.
  - `CharacterActor` gains `AttackGate`, `DirectedAttack` (cleared after impact, stagger or death), `ReadiedSwing` (set by `PlayerMelee` while a readied swing is held) and `ResolvingSwing` (true while a `TrySwing` hit resolves).
  - `PlayerGuard` gains `GuardDirection` (from the mouse through `MeleeAimTracker`: committed on guard raise, changed by moves over the threshold while held), a `Tick(dt, pressed, held, look)` overload and `SetGuardDirection` for tests. `FilterDamage` requires the direction to match when `attacker.DirectedAttack` is set; a wrong side takes full damage and no parry. `PlayerGuardSettings` gains `DirectionThreshold` (6) and `MotionMemorySeconds` (0.15).
  - `UI/PlayerGuardHud` rotates the gold arc to `GuardDirection`.
  - `Siege/BossDuelStance` (`IAttackGate` + `IDamageGuard`) is added by `BossUnit.AddRoleBehavior` when `BossDefinition.DirectionalCombat` is on. `BossDefinition` gains `directionalCombat`, `duelReadySeconds` (0.8), `duelReadSeconds` (0.4), `duelGuardChance` (0.5), `duelGuardReduction` (0.8) and `WithDirectionalCombat(...)`.
  - Editor menu `ProjectNeo/Setup/Enable Boss Directional Combat (COMBAT-24)` (`Editor/DirectionalBossSetup.cs`) turns the flag on for the four bosses above.
- Behavior notes:
  - The readied pose is shown only against the player.
  - Soldiers, heroes and structures are hit at once, without the directional check.
  - The boss attacks on the player 0.8 s slower than before.
  - The boss pose uses a placeholder Visual tilt until ART-15.
  - Teammate review of the shared combat hooks (`CharacterActor.AttackGate` / `DirectedAttack`, `PlayerGuard` direction) is still open.
- Tests:
  - EditMode `DirectionalCombatRulesTests`: 8/8 passed (includes a project asset check that only the four bosses are on).
  - PlayMode `GameBossDuelPlayTests`: 3/3 passed (guard direction from mouse and HUD arc; boss readied pose then directional hit against guard side; boss reads, guards and feints).
  - Full suite: EditMode 1224/1224 and PlayMode 477/477 passed (2026-12-04).
  - Manual play: pending user confirmation.
