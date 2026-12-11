# Game Design: Morale, Rout & Wave Preview

Last Updated: 2026-11-20 17:09:28 (KST)

> Purpose: Ally Breaking Point morale, enemy morale, rout/exit accounting, and wave preview rules. | Parent: [design/README](README.md) | Related: [Combat](Combat.md), [OpenQuestions](OpenQuestions.md)

## Overview

Morale applies to ally squads only (enemies have no morale since Q-44, 2026-11-13), managed per squad. Morale boosts come via perks or skills rather than standalone systems.

| Change | Cause & Effect |
|---|---|
| Decrease | Sustaining heavy casualties drops squad morale, reducing combat efficiency. |
| Routing | Drops below threshold cause units to flee battlefield. |
| Increase | Boosted by player skills, captain traits, perk effects. Slight combat buff. |
| Rally | Routed ally units return for subsequent battles. |

## Ally Morale: Breaking Point (2026-11-12)

Combines Bannerlord-style squad morale with a Darkest Dungeon-style resolve check. Starting values live in data assets and are confirmed as the baseline defaults (Q-58, 2026-11-23; further tuning deferred to M4/M6 balance passes).

- **Scale**: `0–200` per squad; new squad starts at `150`.
- **Breaking Point Check**: At `100` morale, checks **once per battle**: **Collapse** (negative) or **Awaken** (positive, `25%` base chance; modified by captain traits/perks). No repeat check in the same battle even if morale recovers above 100 and drops again.
- **Effect Duration**: Collapse and Awaken last until battle end. Awakened squads still rout at `0`, except under *Steadfast*.
- **Rout**: At `0`, whole squad routs (captain included; player character has no morale). Routing allies run to a fixed courtyard retreat point (never out the gate) and exit combat; routing units remain attackable/killable.
- **Rout Movement & Exit (Q-44 2026-11-13)**: The retreat point is computed from the castle grid at the courtyard edge farthest from the enemy approach (no scene marker); its offset is tuned in a settings asset. *Basin map (BUG-basin-rout-point, user decision 2026-11-29)*: the point is `RetreatBehindWall` (default 20m) behind the innermost wall row, away from the enemy, at the middle of the wall's width and snapped to the nearest walkable point; this also places the initial panic point. Routing allies ignore all orders. A unit counts as exited only when it reaches the retreat point; if it cannot reach it within `20s` (same as the Q-30 timeout) it exits in place. Exited units are hidden for the rest of the battle. If the battle ends while a unit is still running it is recorded as `Fled`; a unit killed on the way is `Dead`. Fled units reappear at the retreat point in the next preparation phase and walk back to their squad.
- **Defeat with Routed Allies (Q-44)**: Exited allies no longer count as alive for the defeat check. With the main gate intact and the player alive, the battle continues even if every squad has routed (player fights alone); with the gate destroyed, all allies dead or exited means defeat.
- **Starting Below 100**: Enters battle with one reduced-strength Collapse effect from start and no breaking point check that battle.
- **Stat Modifier Bands**: `>= 150`: attack `+10%`. `< 100`: attack `-10%`.
- **Morale Loss Causes (Allies)**: Squad member death (proportional to the squad's member count at the start of this battle; tuned so a squad starting at `150` reaches `0` when `90%` of its members die, i.e. full-squad loss ≈ `166.7`, Q-44), Main gate destroyed (all squads, fixed), Nearby wall collapse (fixed), Nearby squad routing (fixed), Squad captain death (fixed, largest single loss). ("Nearby" starts at `15m`). Excluded: enemy hero/boss approach, explosions, ladder climbing, being surrounded.
- **In-Battle Gain**: Perks/skills and Awaken only (no passive recovery).
- **Gain Rules (COMBAT-07, 2026-11-17, user)**: A gain never triggers the Breaking Point Check, even when it moves morale across `100`. Gains (perk, skill, Rally) do not apply to a routed squad (morale `0`); a rout is never cancelled by a gain. Gains are capped at `200`. Battle-start perk effects (`PerkTrigger.BattleStart`) fire once per battle, right after each squad's battle morale is created.
- **Awaken Effects (random 1, Q-38 2026-11-13)**:
  - *Rally*: Raises morale of self and nearby squads.
  - *Last Stand*: Attack rises with the share of starting members lost (example start: up to `+50%`).
  - *Steadfast*: The squad does not rout this battle even at `0` morale and fights to the end.
  - (War cry rallying already-routed units dropped as too strong).
- **Collapse Effects (random 1)**:
  - *Fear*: Chance (start 50%) to ignore each order.
  - *Panic* (COMBAT-03 user decision, 2026-11-14): On its first periodic trigger, the squad abandons its position for a retreat point inside the castle and waits there until battle end, ignoring new orders. This does not exit combat, hide units, or record them as Fled. Reaching 0 morale still escalates to the existing rout/exit rules. A runtime `PanicRetreatPoint` marks the destination, initially using the existing courtyard retreat location. Normal Hold self-defense applies while waiting.
  - *Contagion*: Periodically lowers nearby squads' morale slightly.
  - (*Berserk* charging out the gate dropped).
- **Persistence & Reorganization**: Morale belongs to the squad and is stored on the run-data squad between battles (Q-44); every newly created squad (made in the organization window since UI-07; recruiting no longer creates squads) starts at `150`. After each battle every squad's morale becomes `max(current + 20, 80)`, capped at `200` (Q-39 2026-11-13), so a squad that held never ends below one that routed. Routed squads (0) therefore start next battle at `80` (keeps debuff, no check, can recover). Moving soldiers between squads does not alter squad morale; new squad starts at `150`; ~~empty squad and its morale are removed (after a battle, a squad is removed at the next prep start only when it has no grunts and no living captain; a captain-only squad stays with its morale, Q-50 2026-11-13)~~ since UI-07 (2026-11-23) empty squads keep their morale and stay until the player deletes the squad in the organization window, which removes its morale. Merging under-strength squads and a minimum squad size are pending (Q-45, decide with preparation-phase work).
- **Test Display**: `SquadCommandHud` shows ally morale number, state (`Normal`, `Collapse: <type>`, `Awaken`), and one-line check notice. Enemy morale hidden. No separate prep-phase morale recovery facility will be added for now (Q-58, 2026-11-23; post-battle recovery plus perks/skills remain the recovery paths); player proximity modifiers remain later design.

## Enemy Morale (removed, Q-44 2026-11-13)

- Enemies are monsters and have **no morale** (like monsters without stress in Darkest Dungeon): no morale loss, rout, or attack modifier. The 2026-11-12 enemy morale rules are superseded.
- Enemies leave battle only through Q-30 retreat. Retreated enemies count as exited, are excluded from victory kill counts, and are recorded separately per enemy type in `BattleResult`.
- Code keeps the unused `MoraleSide.Enemy` value so morale-affected human enemies can be reintroduced later through enemy data (decide with wave data B-7.1 or later) without changing ally rules.

## Stage & Wave Structure (Q-51, user approved 2026-11-14)

Stages stay fixed per run (the same stage number always brings the same waves), so players can memorize and counter-build.

| Item | Decision |
|---|---|
| Run length | **7 stages** in a fixed order, target 40-50 minutes per run (Q-67, 2026-11-19); the count stays data-driven. Data holds 7 stages since CONTENT-01 (2026-11-19): enemy totals 12, 18, 27, 32, 38, 44, 50; wave gaps shrink from 40s to 30s; stages 4-7 each add one hidden group. Play time per run is checked by manual play. Q-61 (2026-12-03) keeps the 40-50 minute target for M4. |
| Waves per battle | Each battle has **2–3 waves**; each wave starts at a **fixed time** after the battle starts (timetable in data), not on kill count. |
| Spawn locations | **Several fixed points inside the northern field** (e.g. left / center / right); each wave entry names its point. No east/west approaches for now. |
| Bosses | **One boss per stage**, appearing in the stage's last wave (Q-68). Design (Q-74, 2026-11-19): Seven different bosses, one per stage. Roles to cover: siege (walls/gate), duelist (hunts the player and heroes), commander (buffs nearby enemies; killing it weakens the wave) and artillery (long-range fire at wall tops). Special rule: a dedicated boss health bar only (no extra stagger resistance or morale effects). Reward: extra gold and materials. M2 ships placeholder bosses built from scaled-up existing enemies; real bosses come in M4. Placeholder roster and rules (SIEGE-09, user approval 2026-11-20; values in `BossDefinition` data, open to tuning): stage 1 Gate Crusher (Gate Breaker base, siege, HP 400 / ATK 21 / DEF 4, x1.5 size, structure damage x2, reward 30 gold + 2 hide); stage 2 Duelist (Ladder base, duelist, 450 / 28 / 4, x1.4, move speed x1.3, 40 gold + 2 bone); stage 3 Marksman (Archer base, artillery, 350 / 26 / 2, x1.4, range 22, 50 gold + 2 bone + 1 hide); stage 4 War Captain (Ladder base, commander, 600 / 21 / 5, x1.6, aura 12 m: enemy ATK +20% and DEF +2, 60 gold + 3 hide); stage 5 Siege Giant (Wall Breaker base, siege, 900 / 28 / 6, x1.9, structure damage x3, move speed x0.8, 70 gold + 3 bone + 2 hide); stage 6 Sky Hunter (Flyer base, duelist, 600 / 28 / 4, x1.5, 80 gold + 4 feather); stage 7 Warlord (Gate Breaker base, commander, 1200 / 28 / 6, x1.8, aura 15 m: ATK +30% and DEF +3, 90 gold + 3 bone + 3 hide + 2 feather). Duelists prefer the player and heroes over soldiers; artillery keeps the archer behavior (shoots wall-top allies) with a longer range. A commander's death removes its aura and gives the remaining enemies of its wave ATK -20% (Warlord -30%) for the rest of the battle. Bosses never join the enemy retreat (Q-30) and fight until killed. The wave preview always lists the boss as `Boss: <name>`, even in a hidden wave. A boss kill pays only the boss reward (no regular kill gold), counts as an enemy kill for the score, and adds 1 unlock point (META-08) and 500 score points (META-04). M4 boss pool (Q-61, 2026-12-03): **10 bosses** in total; most stages keep one fixed boss, and three stages pick their boss at random from two candidates at run start (through `IRandomSource`), so every stage still has exactly one boss and the wave preview still names it. Which stages are random and the roster itself are set in CONTENT-02. CONTENT-02 roster (user decision 2026-12-03, option B of three): the seven SIEGE-09 bosses stay (roles, stats and behavior kept, art moves to Synty models in ART-15) and three new bosses add new roles as alternates. Stages 1, 3, 5 and 7 keep a fixed boss (Gate Crusher, Marksman, Siege Giant, Warlord). Stages 2, 4 and 6 pick one of two at run start: stage 2 Duelist or **Troll Brute** (charger: dashes in a straight line at the player or a hero and knocks back what it hits); stage 4 War Captain or **Goblin Shaman King** (summoner: calls goblin ladder soldiers around itself every few seconds); stage 6 Sky Hunter or **Medusa** (controller: an area skill that briefly freezes a group of wall-top allies). The art mapping is set in ART-15. New boss values (user approval 2026-12-03; temporary, in `BossDefinition` data, tune after playtests): **Troll Brute** (Ladder base, charger, HP 500 / ATK 26 / DEF 5, x1.5, 40 gold + 2 bone): when the player or a hero is on the ground 6-12 m away with a clear straight path, it crouches for 1.0 s (tell), then dashes at 14 m/s for up to 12 m, stopping at obstacles and NavMesh edges; a hit deals 1.5x ATK, knocks the target back 3 m and locks its movement for 0.8 s; a guard reduces the damage but not the knockback; cooldown 10 s. **Goblin Shaman King** (Ladder base, summoner, 550 / 21 / 5, x1.5, 60 gold + 3 hide): every 15 s (the first time 15 s after it appears) it casts for 1.5 s (tell) and calls 3 goblin ladder soldiers within 4 m, at most 6 summons alive; summons give no gold, materials or score and vanish when the king dies. **Medusa** (Archer base, controller, 550 / 24 / 3, x1.4, 80 gold + 2 bone + 2 hide): every 14 s it marks a 4 m circle on the ground for 1.5 s (tell) at the largest group of wall-top soldiers and heroes within 25 m (the player is not counted when picking the spot; "wall-top" means standing on a castle structure at least 1 m above its base); soldiers and heroes inside are frozen for 2.5 s (no movement or attacks, damage taken as usual); the player is not frozen but moves 50% slower for 2.5 s if inside the circle. The two candidates of a random stage are picked 50:50 at run start and kept in the run save, so Continue shows the same boss. Boss crowd-control immunity and Ascension A8 apply to the new bosses. |
| Victory | Victory only after **every wave has spawned** and every enemy is dead or retreated (Q-30). No survive-timer victory. |
| Difficulty | **Hand-authored composition per stage**; no automatic stage multiplier. |
| Data format | One stage data asset per stage holding a wave list; each entry gives enemy prefab, count, start time, and spawn point. Enemy types reference the **existing enemy prefabs** (no separate enemy definition asset yet). Teammate (enemy domain owner) review is pending before B-7.1 implementation. |

Tuning numbers (wave start times, counts per stage) live in the stage assets and are set during B-7.1. Hidden-enemy scouting rules remain with C-5.

### Stage Data Format & Wave Rules (Q-52, user decision 2026-11-16)

The user asked for a format that stays decoupled and easy to change, and started B-7.1 on it; teammate review of the format runs in parallel and may still adjust it.

| Item | Decision |
|---|---|
| Wave start | **Fixed timetable kept** (Q-51). An empty field does not pull the next wave forward. The start condition is a replaceable rule so this can change later without touching the spawner. |
| Retreat while waves remain | **Settings switch**, default **off**: enemies that lost their siege means (Q-30) do not retreat while a wave is still to come and fight on with the next wave. With the switch on, each wave is judged on its own as before. |
| Victory | Unchanged from Q-51: every wave released and every enemy dead or retreated. Enemies not yet released count as pending and block victory. |
| Stage beyond the catalog | No post-ending loop: Ascension levels replace it (Q-78, user decision 2026-11-20; supersedes Q-69/Q-75, teammate review pending). Clearing the last stage ends the run as a victory: the ending screen settles run-end unlock points (META-08) and the run score (META-04). A clear unlocks the next **Ascension level** (Slay the Spire style), kept in the meta save of the slot; a new run starts at any unlocked level (level 0 is the base game). Each level adds one penalty rule and keeps every lower level's rules. Max level 10 (data; more levels can be added as data). Higher levels multiply the run score and the run-end unlock points by a per-level multiplier (data). Values (user approval 2026-11-20, FLOW-03; all in data): rules per level, each kept at higher levels: A1 enemy HP +15%; A2 starting gold -25%; A3 enemy attack +15%; A4 prep time budget 12h -> 10h; A5 victory gold reward -20%; A6 enemies per wave +20% (rounded up); A7 squad starting morale 150 -> 120; A8 boss HP +30% and attack +20% (no effect until SIEGE-09); A9 wall repair time x2; A10 enemy move speed +15%. Score and unlock point multiplier x(1 + 0.1 x level) (A10 = x2.0; unlock points rounded up). Only clearing the highest unlocked level opens the next one; clearing a lower level still pays its rewards. The level is picked in a small window after `New Game` on the Title screen (`<` level `>` with the stacked rule list); it is fixed for the run and stored in the run save, so Continue keeps it. The picker window opens only when the slot has at least Ascension 1 unlocked; with only the base game, New Game starts right away (FLOW-03 implementation detail). Implemented in FLOW-03: `Victory - Reward` on the last stage shows `Finish run` instead of the next-stage button and leads to the ending screen (`Run complete`, `Return to Title`). |
| Pause / restart | Battle time advances only while the battle is running; each wave is released exactly once per battle and the timetable resets with every battle. |

Data shape (assets under `Data/GameFlow/Stages/`):

- **Stage catalog**: ordered stage list; stage number `N` uses entry `N`.
- **Stage**: wave list. Each **wave** has a start time (seconds after battle start) and one or more **groups**.
- **Group**: enemy prefab, count, and a **spawn point asset**.
- **Spawn point asset**: a named point given as a build-grid cell in the northern field (initially Left / Center / Right). Adding a point is adding an asset; no code or scene change. Formation spacing stays in the battle settings.

Layering, so each part can change alone:

1. **Timetable rule** (pure C#): decides which wave is due and how many enemies are pending. Knows nothing about prefabs, scenes, or Unity time.
2. **Stage data** (assets): who, how many, when, where. Read-only for C-5 preview, which needs no battle to be running.
3. **Encounter plan** (plain data): the battle reads one neutral plan built either from a stage asset or from the old single enemy list, so prototype scenes and existing tests keep working unchanged.
4. **Spawner + battle controller** (scene): places units for a group and releases them when the timetable says so.

The three stage compositions created with B-7.1 were accepted by the user after a balance check on 2026-11-16; they stay data in the stage assets and can be retuned without code changes.

## Wave Preview

Rules decided by the user on 2026-11-18 (Q-53). Numbers are data and open to tuning.

- **Default view** (preparation): the next battle's enemy **types and counts** for the whole stage (no per-wave split). Spawn direction and wave timing are not shown.
- **Hidden enemies**: a stage group can be marked hidden in stage data. Hidden groups appear as `? × N` (count shown, type hidden).
- **Scouting action**: the player can scout for `3` hours of preparation time ([Preparation Time](PrepEconomyMeta.md#preparation-time-q-53-user-decision-2026-11-18)). One scout reveals **every** hidden group of the coming stage, so it is offered only while something is hidden. It cannot be done if fewer than `3` hours remain.
- **Automatic reveal** (kept from the original design): a hero with a scouting trait or a scouting perk reveals hidden groups without spending time. This needs hero traits and perk injection (META-02) and follows later.
- Hidden enemies are also revealed once they appear on the battlefield.

### Display & Scouting Timing (C-5, user decision 2026-11-18)

- **Preview window**: in first-person preparation, `V` opens and closes a small enemy list window on the left, just below the squad list (moved there on 2026-11-18 after the user found it covered by the squad list at the top left). It does not block movement or other input and is hidden in construction, facility, placement and organization views. Lines are merged per enemy type for the whole stage (`Ladder × 7`); hidden groups follow as `? × N`.
- **Battle display**: the same list is always shown during battle as `Enemies left N`. Counts drop in real time: an enemy stops counting once it dies or has retreated off the field; enemies not yet released still count. A type whose count reaches `0` stays listed as `× 0`.
- **Reveal in battle**: a hidden group is revealed (its type replaces `?`) when its wave is released onto the field. Every new preparation hides the groups again.
- **Scouting action (PREP-07, user decision 2026-12-11)**: resumed ahead of the outside-walls attack/foraging concept with the 3-hour rule above. While the `V` window is open in preparation and a hidden group remains, its last line reads `R 길게 누르기 - 정찰 (3시간)` (hold progress appended as ` · N%`); holding `R` (rebindable key action `Scout`, same hold time as Wait) spends the hours and reveals every hidden group (`EnemyIntel.RevealAll`). With fewer hours left the line reads `정찰 (3시간) - 시간이 부족합니다.` and the key does nothing; with nothing hidden, or in battle, the line is hidden. The key works in first-person preparation whether or not the window is open. Scouting holds for that preparation and its battle, survives a run save/continue (the run save records that this preparation was scouted) and is cleared when the next preparation starts. How scouting ties into the outside-walls concept stays open.
- Current data: `Stage02` hides wave 2 Gate Breaker × 2; `Stage04` wave 3 Ladder × 4; `Stage05` wave 3 Gate Breaker × 3; `Stage06` wave 2 High Flyer Archer × 3; `Stage07` wave 2 Archer × 4. Stage 1 and 3 have none.
- **Enemy definitions (CONTENT-04, user decision 2026-11-27)**: each regular enemy type is an `EnemyDefinition` asset holding a stable id, the shown name, a role tag, the prefab, a morale flag (off; enemies have no morale, Q-44), the kill gold and the material drops per kill. Stage wave groups and bosses reference these definitions, and the preview shows their names (`사다리병`, `성문 파괴병`, ...).
  - Ids keep the old prefab names (`enemy_ladder`, `enemy_gate_breaker`, ...), so kill and retreat tallies use the same keys as before. Bosses keep their own `boss_*` ids.
  - Kill rewards moved from the stage reward table into the definitions with the same values (Ladder 3 gold + 1 bone, Gate Breaker 5 gold + 2 hide, Archer 3 gold + 1 feather, others none). The reward table reads them through the enemy catalog. An enemy not in the catalog pays no kill reward.
  - A boss names a base `EnemyDefinition` instead of a raw prefab. Boss stats and behavior are unchanged.
  - The role tag is content data only; enemy behavior still comes from the prefab's siege role.
  - Groups that carry only a prefab (old single enemy list, prototype scenes, tests) still work: the battle looks the prefab up in the enemy catalog, and if it is not listed the preview falls back to a name built from the prefab name (`enemy_gate_breaker` → `Gate Breaker`).
