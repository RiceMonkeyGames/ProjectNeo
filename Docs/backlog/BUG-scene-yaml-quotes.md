---
id: BUG-scene-yaml-quotes
title: Game Scene Flips Between Quoted and Unquoted Override Paths
status: In Progress
assignee: SeongminHwang
branch: fix/bug-scene-yaml-quotes
area: TOOL
depends_on: []
created: 2026-12-03
---

# BUG-scene-yaml-quotes — Game Scene Flips Between Quoted and Unquoted Override Paths

- Symptom: saving `Game.unity` with no edits rewrites about 22,000 lines.
- Cause: the Unity editor writes about 11,300 prefab override paths such as `'m_Materials.Array.data[0]'` in quotes; UnityYAMLMerge (`.gitattributes` `merge=unityyamlmerge`) writes them unquoted. Merge commits `eeaeb44` and `69f7649` left `develop` unquoted.
- Fix: one commit that only opens and saves the scene in the editor, restoring the quoted form; document the merge rule.
