using System;
using System.Collections.Generic;
using ProjectNeo.Combat;
using ProjectNeo.Run;
using ProjectNeo.Stages;
using UnityEditor;
using UnityEngine;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// Player shield guard data (COMBAT-21): creates the settings and links them on RunStart. An existing asset keeps its values.
    /// Scene files are not touched.
    /// </summary>
    public static class PlayerGuardSetup
    {
        public const string SettingsPath = "Assets/_Project/Data/GameFlow/PlayerGuard.asset";
        const string RunStartPath = "Assets/_Project/Data/GameFlow/Build/RunStart.asset";

        const string ShieldPath = "Assets/_Project/Prefabs/UnitBattlePrototype/PlayerShield.prefab";
        const string ShieldModelPath = "Assets/ThirdParty/PolygonFantasyKingdom/Prefabs/Weapons/SM_Wep_Shield_06.prefab";
        const string BossFolder = "Assets/_Project/Data/GameFlow/Stages/Bosses";

        [MenuItem("ProjectNeo/Setup/Create Player Guard (COMBAT-21)")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before creating the player guard.");
            var settings = AssetDatabase.LoadAssetAtPath<PlayerGuardSettings>(SettingsPath);
            if (settings == null)
            {
                settings = PlayerGuardSettings.Create();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            var config = AssetDatabase.LoadAssetAtPath<RunConfig>(RunStartPath)
                ?? throw new InvalidOperationException("Asset missing: " + RunStartPath);
            var start = new SerializedObject(config);
            start.FindProperty("playerGuard").objectReferenceValue = settings;
            start.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            ApplyBossStagger(settings.Poise);
            CharacterModelSetup.AddPlayerBlockStates();
            var look = new SerializedObject(settings);
            look.FindProperty("shieldModel").objectReferenceValue = ShieldModel();
            look.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
            AssetDatabase.SaveAssetIfDirty(config);
        }

        // Round Kingdom shield (user pick B, 2026-12-02). The pack uses built-in materials, so keep a prefab with URP copies and no colliders.
        static GameObject ShieldModel()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(ShieldPath);
            if (existing != null) return existing;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(ShieldModelPath)
                ?? throw new InvalidOperationException("Asset missing: " + ShieldModelPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                var converted = new Dictionary<Material, Material>();
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++) materials[i] = CharacterModelSetup.ToUrp(materials[i], converted);
                    renderer.sharedMaterials = materials;
                }
                foreach (Collider body in instance.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(body);
                return PrefabUtility.SaveAsPrefabAsset(instance, ShieldPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }

        // Only bosses break the guard (user, 2026-12-01). Values already set are kept.
        static void ApplyBossStagger(float power)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:BossDefinition", new[] { BossFolder }))
            {
                var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                var data = new SerializedObject(boss);
                SerializedProperty stagger = data.FindProperty("staggerPower");
                if (stagger.floatValue > 0f) continue;
                stagger.floatValue = power;
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(boss);
                AssetDatabase.SaveAssetIfDirty(boss);
            }
        }
    }
}
