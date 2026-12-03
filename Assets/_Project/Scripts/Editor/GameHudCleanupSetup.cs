using System;
using ProjectNeo.UI;
using ProjectNeo.Siege;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectNeo.Editor
{
    public static class GameHudCleanupSetup
    {
        [MenuItem("ProjectNeo/Setup/Clean Game HUD Preview (SIEGE-47)")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.isDirty) throw new InvalidOperationException("Save the active scene first.");
            if (scene.path != "Assets/_Project/Scenes/Game.unity")
                scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Game.unity");
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
                {
                    var visibility = canvas.GetComponent<GameHudVisibility>() ?? canvas.gameObject.AddComponent<GameHudVisibility>();
                    var data = new SerializedObject(visibility);
                    data.FindProperty("m_Name").stringValue = canvas.gameObject.name;
                    data.ApplyModifiedPropertiesWithoutUndo();
                    canvas.enabled = false;
                    EditorUtility.SetDirty(canvas);
                }
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (GameFlowHud hud in root.GetComponentsInChildren<GameFlowHud>(true))
                {
                    var data = new SerializedObject(hud);
                    foreach (string field in new[] { "startBattleButton", "victoryButton", "defeatButton" })
                        if (data.FindProperty(field).objectReferenceValue is GameObject button) button.SetActive(false);
                    Transform panel = hud.transform.Find("Panel");
                    if (panel != null) panel.gameObject.SetActive(false);
                    AddMountedControls(hud);
                }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void AddMountedControls(GameFlowHud hud)
        {
            Transform old = hud.transform.Find("MountedWeaponControls");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            HudStyle style = HudPlate.FindStyle(hud.gameObject.scene);
            var root = HudPlate.Node(hud.transform, "MountedWeaponControls");
            HudPlate.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0f, -128f), new Vector2(150f, 68f), new Vector2(0.5f, 0.5f));
            root.localScale = Vector3.one * 0.8f;
            // 준비 자원 바는 HUD 맨 뒤(시설 창보다 위)에 남아야 한다(UI-06). 조작 안내는 그 바로 앞에 끼운다.
            Transform bar = hud.transform.Find(PrepHudSetup.BarName);
            if (bar != null) root.SetSiblingIndex(bar.GetSiblingIndex());
            var layout = root.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 6f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            TMP_Text fire = ControlRow(root, "Fire", "발사", style);
            TMP_Text leave = ControlRow(root, "Leave", "내리기", style);
            var controls = hud.GetComponent<MountedWeaponPrompt>() ?? hud.gameObject.AddComponent<MountedWeaponPrompt>();
            var data = new SerializedObject(controls);
            data.FindProperty("m_Name").stringValue = hud.gameObject.name;
            data.ApplyModifiedPropertiesWithoutUndo();
            var controller = (CannonOperator)new SerializedObject(hud).FindProperty("cannonOperator").objectReferenceValue;
            controls.Configure(controller, root.gameObject, fire, leave);
            hud.ConfigureMountedControls(controls);
            foreach (MonoBehaviour part in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                var childData = new SerializedObject(part);
                SerializedProperty childName = childData.FindProperty("m_Name");
                if (childName == null) continue;
                childName.stringValue = part.gameObject.name;
                childData.ApplyModifiedPropertiesWithoutUndo();
            }
            root.gameObject.SetActive(false);
            EditorUtility.SetDirty(controls);
            EditorUtility.SetDirty(hud);
        }

        static TMP_Text ControlRow(Transform parent, string name, string caption, HudStyle style)
        {
            var row = HudPlate.Node(parent, name);
            var size = row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            size.minHeight = size.preferredHeight = 30f;
            var layout = row.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.spacing = 8f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            TMP_Text key = PrepHudSidebarLayout.KeyCap(row, "KeyCap", style.WindowFont, 28f, 14f);
            TMP_Text label = HudPlate.Label(row, "Label", style, 17f, Color.white, TextAlignmentOptions.MidlineLeft);
            label.text = caption;
            return key;
        }
    }
}
