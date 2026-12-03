---
id: CONTENT-02
title: Production Bosses
status: In Progress
assignee: SeongminHwang
branch: feature/content-02
area: CONTENT
depends_on: [SIEGE-09, Q-61]
created: 2026-11-19
---

# CONTENT-02 — Production Bosses

## Scope & Completion Criteria

Registered 2026-11-19 from Q-74: replace the M2 placeholder bosses (SIEGE-09) with real boss units, behaviors and art in M4. Needs SIEGE-09 and M4 content planning (Q-61).

Roster decided 2026-12-03 (user, option B; see [MoraleAndWave](../design/MoraleAndWave.md) Bosses row):

- Keep the seven SIEGE-09 bosses and retune values. Art (Synty models for all ten bosses) is split into ART-15 (user decision 2026-12-03); this task keeps the placeholder models.
- Add Troll Brute (charger, stage 2 alternate), Goblin Shaman King (summoner, stage 4 alternate) and Medusa (controller, stage 6 alternate).
- Stages 2, 4 and 6 pick one of their two candidates at run start through `IRandomSource`; the wave preview names the picked boss.
- New-behavior values approved 2026-12-03 (temporary; in the MoraleAndWave Bosses row).
- The enemy-to-ally knockback, movement lock and freeze are new and touch shared combat code: request teammate review.
