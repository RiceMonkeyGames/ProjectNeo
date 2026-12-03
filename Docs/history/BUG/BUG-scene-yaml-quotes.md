# BUG-scene-yaml-quotes | 2026-12-03 | TOOL - Game Scene Flips Between Quoted and Unquoted Override Paths

> Purpose: Verification & completion log. | Parent: [history/README](../README.md)

### 2026-12-03: BUG-scene-yaml-quotes - Restore the Editor's Quoted Override Paths

- **Assignee**: `SeongminHwang` | **Branch**: `fix/bug-scene-yaml-quotes` | **Claim commit**: `909e438`
- **Symptom**: opening and saving `Assets/_Project/Scenes/Game.unity` with no edits rewrote about 22,000 lines (found during [BUG-merge-regressions](BUG-merge-regressions.md), which avoided saving the scene for that reason).
- **Cause**:
  - Every changed line is a prefab override path containing brackets: `m_Materials.Array.data[0]` (11,111), `[1]` (164), `[2]` (42). The Unity Editor writes them quoted (`'m_Materials.Array.data[0]'`); the scene data is otherwise identical.
  - Every ordinary commit of the scene from all three teammates has the quoted form. Only the merge commits `eeaeb44` and `69f7649` have the unquoted form: `.gitattributes` routes Unity YAML through `merge=unityyamlmerge`, and UnityYAMLMerge writes the paths without quotes where that driver is configured. The next Editor save then flips them back (for example `1452171`, about 11,300 lines).
- **Fix**: one commit that only opens and saves the scene in the Editor (11,317 lines each way, identical once the quotes are removed). `Docs/workflow/Collaboration.md` now asks whoever merges with UnityYAMLMerge to open and save the merged scene or prefab before committing the merge.
- **Verification**: diff check (every changed line differs only by quotes); full suite EditMode 1208/1208, PlayMode 470/470.
- **Manual check**: open `Game.unity`, save it without edits, and confirm `git status` shows no change.
