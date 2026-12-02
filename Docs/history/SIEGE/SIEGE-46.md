# SIEGE-46 | 2026-12-02 | SIEGE - Castle Kit Audit and Wood Geometry Corrections

## Review State

Owner: `신용준`. Work branch: `feature/siege-46`.

The user explicitly authorized completion, develop integration and branch cleanup after being told that scoped verification passed and the full suite had not run. This is a task-specific authorization under the shared workflow. Exhaustive visual acceptance is not inferred from that instruction. The verification limits below are retained.

## Scope and Implementation

- Audited all 39 prefab-backed castle kit types and three used project URP materials. Source mesh references and checked material maps/properties agree with the licensed originals. Source prefabs/materials and `Assets/ThirdParty` remain unchanged.
- Captured the intact 5m spike, stair/tower cutaways, representative unequal-height collapse, Game comparison, and closed/held-open/breached gate states. Captures and raw diagnostic measurements are linked from the [audit report](../../codemap/CastleKitAudit.md) and [visual gallery](../../codemap/castle-kit-audit/index.html).
- Corrected the room-only continuous ramps to clear the native tread envelope. `CastleKitSettings.RoomStairTreadRise` stores the source rise in model units; the placement rule scales that rise for half-storey flights. Existing access-stair, corner-stair, breach and combat-cover rules are retained.
- Added `CastleKitTiledMesh` for clipped/repeated floor/support pieces with interpolated source UVs and end faces. Added `CastleKitStairMesh` to separate connected source parts, move side members and assemble tread boards at the original texture density. `CastleKitDresser` caches adapted visual meshes and disposes them with the dresser. Adapted instances use uniform transforms; room footprint, stair rise/run and flight width are retained. Extension posts follow the relocated source side member.
- No serialized scene/prefab/settings asset changes, third-party edits, submodule pointer change or accepted Game access-stair redesign.

## Verification

- Unity compilation and static code rules passed. No coding-rule violations, broken documentation links or unlisted runtime scripts were reported.
- EditMode `CastleKit`: 40/40 passed, including four new texture-density/geometry cases. EditMode `StairRoomRulesTests`: 20/20 passed.
- PlayMode `CastleKitRoomSurfacePlayTests`: 2/2 passed. All seeded room flights were checked against native visual tread samples; local paths through both flights and landing complete without another-room detours.
- PlayMode `GameWallAccessStairPlayTests`: 8/8 passed, covering the accepted access-stair local routes, collapse and AI descent.
- Representative room `(4,3)`: collision previously lay 0.010-0.125m below the treads. The final 20-point pass found 20 hits, with the continuous collision 0.0004-0.1147m above the discrete treads. Final cutaway inspection confirms retained floor/flight arrangement and native wood texture density.
- Full-suite attempt at finalization was blocked by the wrapper guard because a user-started `Game.unity` Play session was active. It did not start tests or change the user's session. The user then explicitly instructed integration and branch cleanup instead of continuing that verification. The full suite remains unexecuted; this is not a full-suite pass or a test failure.
- Standalone build and exhaustive physical player traversal have not been verified. Whole-kit user visual acceptance, including upgraded crenellation faces, is not inferred from captures or path samples.

## Manual Review and Reset

Open `Assets/_Project/Scenes/SyntyGridSpike.unity`, Play, focus Game view and use WASD/mouse look. Review rooms `(4,3)`, `(7,3)` and `(10,3)`, feet relative to treads, upper landing/head clearance, and wood grain. Walk both directions on corner stairs `(12,3)`/`(12,10)` and inspect tower openings. `P` operates the portcullis; `O` holds/releases the gate; `B` breaches/repairs; `K` collapses the aimed wall. Compare collapse `(11,10)` and the saved before/after gallery. Stop/restart Play to reset. Game access stairs at columns 5, 13, 21, 30, 38 follow the [SIEGE-41 walkthrough](SIEGE-41.md).

Full-suite command: `powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/Agent/unity-verify.ps1 -Mode all -SkipDotnet`. `-SkipDotnet` avoids stale generated project lists; Unity compiles the actual imported assemblies. Never run it concurrently with another Editor operation or the user's Play session.

The user explicitly delegated backlog closure, task-branch commit/push, develop integration and local/remote task-branch cleanup for this task. No general Git authorization is implied for later work.
