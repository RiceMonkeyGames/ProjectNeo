# COMBAT-19 | 2026-12-01 | COMBAT - Weapon-Driven Attack Profile

> Purpose: Task record. | Parent: [history/README](../README.md) | Related: [Combat](../../design/Combat.md), [CombatAndSquads](../../codemap/CombatAndSquads.md)

- Owner: SeongminHwang. From Q-80; the team review of Q-80 (`youngho`, `신용준`) was still pending at merge.
- Implementation: new `WeaponAttackProfile` asset type, referenced by the optional `ItemDefinition.WeaponAttack`. `WeaponAttackRules.Select` picks the data of the item in the `Weapon` slot. `CharacterActor.Profile` returns a runtime copy with the body and cover values of the unit and the attack values of the weapon (`CombatProfile.CreateWithAttack`), so existing readers of `Profile` need no change. No asset, scene or save change.
- Agent choices to review: an item without attack data, or projectile data without a prefab, keeps the unit profile; a started attack keeps its weapon until impact; `AttackRange` stays a stat, so a bow gives range through its equip modifiers; `Configure` with the merged copy maps it back to the unit body profile.
- Limits: no shipped weapon has attack data yet. `CharacterModelAnimator` picks bow animation once in `Awake`, so a melee hero given a bow item shoots arrows with melee motion until COMBAT-20. `Profile` looks through the equipment on every read (heroes only).
- Verification: full suite passed (EditMode 1119, PlayMode 425). The PlayMode run outlasted the 180s wait of `unity-verify.ps1`, so its result was read from `TestResults.xml`. Afterwards only the `Configure` guard and its test were added; EditMode 1119, `WeaponAttackPlayTests` 4 and `UnitCombatPlayTests` 21 were rerun and passed. No manual play. The user asked remotely on 2026-12-01 for the merge and branch cleanup.
