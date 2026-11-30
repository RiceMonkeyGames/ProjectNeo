using System;
using ProjectNeo.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// UI-11: adds the `설정` link above the quit link on the Title main menu (a copy of the quit link) and gives
    /// <see cref="TitleScreen"/> the shared window style for the options window. Re-runnable.
    /// </summary>
    public static class TitleOptionsSetup
    {
        const string StylePath = "Assets/_Project/Data/UI/HudStyle.asset";

        [MenuItem("ProjectNeo/Setup/Title Options Button (UI-11)")]
        public static string Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Wait for an idle Editor before changing the Title.");
            var style = AssetDatabase.LoadAssetAtPath<HudStyle>(StylePath) ?? throw new InvalidOperationException("HudStyle is missing.");
            Scene scene = EditorSceneManager.OpenScene(GameFlowSetup.TitlePath, OpenSceneMode.Single);
            TitleScreen screen = TitleSlotWindowStyleSetup.FindScreen(scene);
            Transform panel = screen.transform.Find("Panel");
            var quit = panel != null ? (RectTransform)panel.Find("Button_Quit") : null;
            if (quit == null) throw new InvalidOperationException("Title has no Button_Quit.");
            Transform old = panel.Find("Button_Options");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            GameObject copy = UnityEngine.Object.Instantiate(quit.gameObject, panel, false);
            copy.name = "Button_Options";
            copy.transform.SetSiblingIndex(quit.GetSiblingIndex());
            ((RectTransform)copy.transform).anchoredPosition = quit.anchoredPosition + new Vector2(0f, quit.sizeDelta.y + 6f);
            copy.GetComponentInChildren<TMP_Text>().text = "설정";
            var button = copy.GetComponent<Button>();
            while (button.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(button.onClick, 0);
            UnityEventTools.AddPersistentListener(button.onClick, screen.OpenOptions);
            screen.ConfigureOptions(style);
            EditorUtility.SetDirty(screen);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "Title options button added";
        }
    }
}
