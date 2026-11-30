---
id: PERF-playmode-game-scene
title: Faster PlayMode Tests on the Basin Game Scene
status: In Progress
assignee: youngho
branch: feature/perf-playmode-game-scene
area: PERF
depends_on: []
created: 2026-11-30
---

# PERF-playmode-game-scene - Faster PlayMode Tests on the Basin Game Scene

## Scope & Completion Criteria

Registered 2026-11-30 by the user after the `SIEGE-25` full test run: the PlayMode suite (399 tests) took about 26 minutes. Most of the time is spent loading `Assets/_Project/Scenes/Game.unity`: since the basin map (`SIEGE-40`) a load takes about 8 seconds (about 7.5 seconds of it in scene integration, about 88,000 loaded objects), and about 165 tests in 37 `Game*PlayTests` classes load the scene again in their own `[UnitySetUp]` (or inside the test).

- Measure first: where the load time goes (environment and decoration objects, Synty demo castle, colliders, NavMesh, lighting), and how much of the suite time is scene loading versus test waiting.
- Choose with the user how to cut the time. Options to compare: (a) make the Game scene itself lighter to load (for example combine or split the decorative environment so tests can skip it), (b) share one loaded scene between tests of a class where state can be reset safely, (c) split the suite so day-to-day checks run a fast subset and the full Game-scene set runs before commits.
- Keep test coverage and test meaning unchanged; do not weaken assertions.

Done when the chosen approach is recorded in [workflow/UnityCLI](../workflow/UnityCLI.md) (or the matching workflow leaf), the full PlayMode suite passes, and the before and after run times are recorded in the history entry.
