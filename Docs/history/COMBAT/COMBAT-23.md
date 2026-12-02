# COMBAT-23 | 2026-12-02 | COMBAT - Player Directional Melee

> Purpose: Task record. | Parent: [history/README](../README.md) | Related: [Combat](../../design/Combat.md), [CombatAndSquads](../../codemap/CombatAndSquads.md), [COMBAT-22](COMBAT-22.md)

- Owner: SeongminHwang. From Q-80, after COMBAT-22. Branch: `feature/combat-23`.
- Summary: Bannerlord-style directional melee for the player.
  - Direction from the mouse motion just before the press: Right, Left, Overhead or Thrust. With little or no motion the last direction repeats; the first swing of a battle is Right.
  - Hold left click to ready the attack and release to swing. A quick release deals 0.8x damage; a release after 0.3 s is full damage.
  - Per-weapon swing and thrust damage and speed. Moving toward the target adds an approach bonus of up to +30%.
  - One swing hits every enemy inside the direction's shape: side 70° wide, overhead 35°, thrust 15° with 1.3x reach.
  - A swing that meets a wall or battlement before any enemy bounces with no damage and the player recoils for 0.5 s.
  - Raising the guard or taking a hit cancels the readied attack.
  - Four chevrons around the crosshair show the directions; the one the next press uses is gold.
- Design reference: [Combat](../../design/Combat.md), *Directional melee values* (user, 2026-12-02). All numbers are placeholders.
- Implementation: see the codemap rows in [CombatAndSquads](../../codemap/CombatAndSquads.md), [FlowRunEconomy](../../codemap/FlowRunEconomy.md), [EditorAndTests](../../codemap/EditorAndTests.md) and [ArtAssets](../../codemap/ArtAssets.md).
- Verification: EditMode 1208/1208 passed; PlayMode 462/463 passed. The one failure, `StackedConstructionPlayTests` (wall tier 3 NavMesh path `PathPartial`), is wall/NavMesh-only and outside this change. Visual check: per-direction ready and swing captures from the explicit `Capture_ReadyPoseAndIndicator` test.
