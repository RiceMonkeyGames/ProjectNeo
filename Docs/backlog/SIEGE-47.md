---
id: SIEGE-47
title: Kingdom Cannon Art and Mounted Ballista
status: Waiting for Verification
assignee: 신용준
branch: feature/siege-47
area: SIEGE
depends_on: []
created: 2026-12-02
---

# SIEGE-47 — Kingdom Cannon Art and Mounted Ballista

## Scope & Completion Criteria

Apply the FantasyKingdom cannon model to the existing cannon and add a separately selectable mounted ballista using the FantasyKingdom model and bolt. The user chose a fast, single-target bolt, with automatic fire and F-mounted manual fire; price, damage and reload are temporary data values. Reuse the existing mount, durability, repair, construction and persistence rules. Keep licensed sources unchanged, adapt materials under `_Project`, and isolate art under `Visual`. Verify compilation, previews, placement and firing; record manual checks and affected documentation. Task commits, archival and pushes require user confirmation.

## Review Status

User review follow-up adds embedded bolts, slower visible flight, knockback plus brief immobilization, manned reload/control prompt separation, and hiding authored Game HUD outside Play Mode. Implementation remains on this task branch; shared scene edits are sequential with the existing UI-14 work.

Implemented; model previews reviewed, compilation and all cannon/ballista checks passed. Full EditMode 1193/1193; full PlayMode 458/459, with a reproducible third-storey stacked-wall path failure outside the changed navigation code. See [verification and manual checks](../history/SIEGE/SIEGE-47.md). Awaiting user manual review and completion/commit approval.
