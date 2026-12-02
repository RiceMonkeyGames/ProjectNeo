---
id: ART-14
title: Player Animation Improvements
status: In Progress
assignee: 신용준
branch: feature/art-14
area: ART
depends_on: []
created: 2026-12-01
---

# ART-14 — Player Animation Improvements

## Scope & Completion Criteria

Improve the player's animation quality and transitions. Review the current movement and combat animations, identify visible issues, and agree on the specific improvements before implementation.

- Improve animation transitions and responsiveness for the agreed player actions.
- Preserve gameplay timing, movement rules, and input behavior unless a separate design change is approved.
- Verify the affected actions in third-person and first-person views, including transitions back to idle and movement.
- Coordinate with ART-11 for ladder climbing and ART-12 for dedicated hero models; keep their existing scopes separate.

## Reported Issues (user playtest after COMBAT-21, 2026-12-02)

The guard works, but the player animations look unnatural in both first and third person. The user named:

- Shield: the guard motion and how the shield is carried.
- Walking.
- Attacks.
- Wearing and holding the shield and the sword.

Found during COMBAT-21 (agent observations, not user statements):

- The sheathed sword hangs on the hip opposite the knight's empty scabbard (`Item_SwordSheath`).
- In first person the sword and the shield are out of view when idle; while guarding, the shield fills the bottom centre behind the skill slots and the arm is not visible.
- Guarding or attacking with the sword sheathed puts it in the hand at once, without a draw motion.
- Raising the guard right after an attack impact cuts the rest of the attack motion.
- The block pose covers the upper body only; the legs keep the normal locomotion.
- The melee controller has forward walk and run clips only (no strafe or backward), so side and back steps reuse the forward clip. The bow controller has eight directions.
- Every off-hand item shows the same shield model (`PlayerGuardSettings`).
- The shield stays in the hand on death; its look while running, attacking and dying was not checked.
- From COMBAT-20: the bow release swings the arms, the first-person arm covers the centre when looking down, and there is no string or nocked-arrow motion.

The melee controller and profile are shared with melee soldiers; a player-only change needs its own copies.

## Open Decisions

- User-approved initial scope: directional movement blend spaces, running and jumping motions, and bone-masked upper-body action blending. Preserve gameplay movement and combat timing. Shield attachments, draw timing, and bow presentation remain follow-up review items.
