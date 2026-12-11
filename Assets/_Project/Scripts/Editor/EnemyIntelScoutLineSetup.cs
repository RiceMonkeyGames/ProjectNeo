using System;
using ProjectNeo.Flow;
using ProjectNeo.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FW = ProjectNeo.Editor.FantasyHudStyle;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// PREP-07 scouting line (user pick 2026-12-11, option A): one line at the bottom of the enemy intel window,
    /// "R 길게 누르기 - 정찰 (3시간)", shown only in preparation while something is hidden. The sidebar layout (UI-12)
    /// re-applies it, so rebuilding the preparation HUD keeps the line.
    /// </summary>
    public static class EnemyIntelScoutLineSetup
    {
        internal const string LineName = "ScoutLine";
        const string InteractionPath = "Assets/_Project/Data/GameFlow/Interaction.asset";

        [MenuItem("ProjectNeo/Setup/Enemy Intel - Scout Line (PREP-07)")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode first.");
            if (EditorSceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save the active scene first.");

            var scene = EditorSceneManager.OpenScene(GameFlowSetup.GamePath, OpenSceneMode.Single);
            var hud = UnityEngine.Object.FindAnyObjectByType<GameFlowHud>();
            if (hud == null) throw new InvalidOperationException("Game HUD is required.");
            if (!Apply(hud, FW.Noto)) throw new InvalidOperationException("Enemy intel window is required (run C-5 / UI-12 setup).");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            // The interaction settings asset gets the new scout key field written out (default R).
            var interaction = AssetDatabase.LoadAssetAtPath<PreparationInteractionSettings>(InteractionPath);
            if (interaction != null)
            {
                EditorUtility.SetDirty(interaction);
                AssetDatabase.SaveAssetIfDirty(interaction);
            }
        }

        /// <summary>Adds or refreshes the scout line as the last child of the intel window and wires it. False if there is no window.</summary>
        internal static bool Apply(GameFlowHud hud, TMP_FontAsset noto)
        {
            var panel = (RectTransform)hud.transform.Find(EnemyIntelHudSetup.PanelName);
            var controller = hud.GetComponent<EnemyIntelHud>();
            if (panel == null || controller == null) return false;
            Transform old = panel.Find(LineName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            TMP_Text line = FW.NewLabel(panel, LineName, "R 길게 누르기 - 정찰 (3시간)", noto, 14f, FW.Gold, TextAlignmentOptions.MidlineLeft);
            line.textWrappingMode = TextWrappingModes.Normal;
            line.transform.SetAsLastSibling();
            line.gameObject.SetActive(false);
            controller.ConfigureScoutLine(line);
            EditorUtility.SetDirty(controller);
            return true;
        }
    }
}
