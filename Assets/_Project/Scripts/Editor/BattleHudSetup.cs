using System;
using ProjectNeo.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectNeo.Editor
{
    /// <summary>UI-08 A안: 탐색·전투·대포의 조준점을 검은 테두리의 작은 원으로 통일한다.</summary>
    public static class BattleHudSetup
    {
        public const string ReticleMaterialPath = "Assets/_Project/Art/Fonts/LiberationSans SDF - Crosshair.mat";
        const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        [MenuItem("ProjectNeo/Setup/Battle HUD - Outlined Dot (UI-08)")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode first.");
            if (EditorSceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save the active scene first.");
            var scene = EditorSceneManager.OpenScene(GameFlowSetup.GamePath, OpenSceneMode.Single);
            var hud = UnityEngine.Object.FindAnyObjectByType<GameFlowHud>();
            Apply(hud);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        internal static void Apply(GameFlowHud hud)
        {
            if (hud == null) throw new InvalidOperationException("Game HUD is required.");
            var data = new SerializedObject(hud);
            var target = (GameObject)data.FindProperty("explorationReticle").objectReferenceValue;
            var reticle = target != null ? target.GetComponent<TMP_Text>() : null;
            var command = UnityEngine.Object.FindAnyObjectByType<SquadCommandHud>(FindObjectsInactive.Include);
            Transform oldDot = command != null ? command.transform.Find("Crosshair") : null;
            var style = AssetDatabase.LoadAssetAtPath<HudStyle>(PrepHudSetup.StylePath);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (reticle == null || oldDot == null || style == null || font == null || !font.HasCharacter((char)0x2022))
                throw new InvalidOperationException("Game reticles, HUD style and circle glyph are required.");

            Material material = AssetDatabase.LoadAssetAtPath<Material>(ReticleMaterialPath);
            if (material == null)
            {
                material = new Material(font.material);
                AssetDatabase.CreateAsset(material, ReticleMaterialPath);
            }
            material.CopyPropertiesFromMaterial(font.material);
            material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            material.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, style.CrosshairOutlineWidth);
            EditorUtility.SetDirty(material);

            reticle.font = font;
            reticle.fontSharedMaterial = material;
            reticle.text = "\u2022";
            reticle.fontSize = style.CrosshairFontSize;
            reticle.enableAutoSizing = false;
            reticle.fontStyle = FontStyles.Normal;
            reticle.alignment = TextAlignmentOptions.MidlineGeoAligned;
            reticle.color = Color.white;
            reticle.raycastTarget = false;
            reticle.UpdateMeshPadding();
            reticle.rectTransform.anchorMin = reticle.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            reticle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            reticle.rectTransform.anchoredPosition = Vector2.zero;
            oldDot.gameObject.SetActive(false);
            hud.ConfigureUnifiedReticle();
            EditorUtility.SetDirty(reticle);
            EditorUtility.SetDirty(hud);
            AssetDatabase.SaveAssets();
        }
    }
}
