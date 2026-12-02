using System;
using System.Collections.Generic;
using System.Linq;
using ProjectNeo.Run;
using ProjectNeo.Combat;
using ProjectNeo.Siege;
using ProjectNeo.UI;
using ProjectNeo.Walls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectNeo.Editor
{
    /// <summary>SIEGE-47: 대포 외형과 고정식 발리스타를 연결한다. 원본 팩은 수정하지 않는다.</summary>
    public static class SiegeWeaponArtSetup
    {
        public const string SourceFolder = "Assets/ThirdParty/PolygonFantasyKingdom/Prefabs/SiegeEngines/";
        public const string BallistaPath = "Assets/_Project/Prefabs/ConstructionPrototype/Ballista.prefab";
        public const string BoltPath = "Assets/_Project/Prefabs/ConstructionPrototype/BallistaBolt.prefab";
        public const string DefinitionPath = "Assets/_Project/Data/ConstructionPrototype/Ballista.asset";
        public const string SettingsPath = "Assets/_Project/Data/ConstructionPrototype/BallistaSettings.asset";
        const string MaterialFolder = "Assets/_Project/Art/SiegeWeapons/Materials";
        const string CostsPath = "Assets/_Project/Data/GameFlow/Build/BuildCosts.asset";
        const string GamePath = "Assets/_Project/Scenes/Game.unity";
        const float ArtScale = 0.65f;

        [MenuItem("ProjectNeo/Setup/Apply Cannon and Mounted Ballista (SIEGE-47)")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            if (EditorSceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the active scene first.");
            // 기존 설정을 유지해 반복 실행으로 밸런스 조정값을 덮어쓰지 않는다.
            var cannon = Required<SiegeWeaponDefinition>(SiegeWeaponSetup.CannonAssetPath);
            ApplyModel(CannonSetup.CannonPrefabPath, "SM_Wep_Cannon_01", cannon.Size,
                new Vector3(0f, 0.98f, 1.66f) * ArtScale, false);

            var settings = AssetDatabase.LoadAssetAtPath<CannonSettings>(SettingsPath);
            if (settings == null)
                settings = CombatPrototypeSetup.Save(CannonSettings.Create(centerDamage: 60f, reloadSeconds: 4f,
                    shellSpeed: 28f, autoScatterRadius: 0f, aimHalfAngle: BastionSetup.AutoAimHalfAngle,
                    manualAimHalfAngle: BastionSetup.ManualAimHalfAngle, directHitOnly: true,
                    knockbackDistance: 2f, immobilizeSeconds: 0.8f), SettingsPath);
            CannonShell bolt = MakeBolt();
            var definition = AssetDatabase.LoadAssetAtPath<SiegeWeaponDefinition>(DefinitionPath);
            Vector3 size = definition != null ? definition.Size : new Vector3(1.8f, 1.4f, 2.8f);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(BallistaPath) == null)
            {
                var root = new GameObject("Ballista");
                try
                {
                    root.AddComponent<PlacedSiegeWeapon>();
                    root.AddComponent<CannonModule>().Configure(settings, bolt);
                    PrefabUtility.SaveAsPrefabAsset(root, BallistaPath);
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }
            ApplyModel(BallistaPath, "SM_Wep_Ballista_Mounted_01", size,
                new Vector3(0f, 1.44f, 1.28f) * ArtScale, true);
            if (definition == null)
                definition = CombatPrototypeSetup.Save(SiegeWeaponDefinition.Create("ballista", "발리스타", size,
                    Required<GameObject>(BallistaPath), 150f), DefinitionPath);

            AddCost(definition);
            // Refresh only the weapon list; preserve the catalog's other content and rename connections.
            var catalog = Required<RunContentCatalog>(RunSaveSetup.CatalogPath);
            var catalogData = new SerializedObject(catalog);
            AddReference(catalogData.FindProperty("weapons"), definition);
            catalogData.ApplyModifiedPropertiesWithoutUndo();

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != GamePath) scene = EditorSceneManager.OpenScene(GamePath);
            var hud = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ConstructionHud>(true)).Single();
            var choices = new List<SiegeWeaponDefinition>(hud.Weapons);
            if (!choices.Contains(definition)) choices.Add(definition);
            hud.ConfigureWeapons(choices.ToArray());
            EditorUtility.SetDirty(hud);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        static CannonShell MakeBolt()
        {
            var existing = AssetDatabase.LoadAssetAtPath<CannonShell>(BoltPath);
            if (existing != null)
            {
                var contents = PrefabUtility.LoadPrefabContents(BoltPath);
                try
                {
                    AddSticking(contents);
                    PrefabUtility.SaveAsPrefabAsset(contents, BoltPath);
                }
                finally { PrefabUtility.UnloadPrefabContents(contents); }
                return Required<CannonShell>(BoltPath);
            }
            var root = new GameObject("BallistaBolt");
            try
            {
                root.AddComponent<CannonShell>();
                AddSticking(root);
                var visual = CopyModel("SM_Wep_Ballista_Projectile_01");
                visual.name = "Visual";
                visual.transform.SetParent(root.transform, false);
                visual.transform.localScale = Vector3.one * ArtScale;
                // +Z tip is the collision point, rather than the middle of the visible bolt.
                visual.transform.localPosition = new Vector3(0f, 0f, -1.18f * ArtScale);
                return PrefabUtility.SaveAsPrefabAsset(root, BoltPath).GetComponent<CannonShell>();
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static void AddSticking(GameObject root)
        {
            var settings = Required<StuckArrowSettings>(ArrowModelSetup.SettingsPath);
            var bolt = root.GetComponent<StuckArrow>() ?? root.AddComponent<StuckArrow>();
            bolt.Configure(settings);
        }

        [MenuItem("ProjectNeo/Setup/Apply Ballista Impact Feel (SIEGE-47)")]
        public static void ApplyBallistaImpact()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            var data = new SerializedObject(Required<CannonSettings>(SettingsPath));
            data.FindProperty("shellSpeed").floatValue = 28f;
            data.FindProperty("knockbackDistance").floatValue = 2f;
            data.FindProperty("knockbackSeconds").floatValue = 0.22f;
            data.FindProperty("immobilizeSeconds").floatValue = 0.8f;
            data.ApplyModifiedPropertiesWithoutUndo();
            MakeBolt();
            AssetDatabase.SaveAssets();
        }

        static void ApplyModel(string path, string modelName, Vector3 size, Vector3 muzzle, bool ballista)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform old = root.transform.Find("Visual");
                if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
                var visual = CopyModel(modelName);
                visual.name = "Visual";
                visual.transform.SetParent(root.transform, false);
                // ConstructionWorld scales the logic root by Size. Cancel that scale in art so source proportions stay uniform.
                visual.transform.localScale = new Vector3(ArtScale / size.x, ArtScale / size.y, ArtScale / size.z);
                var module = root.GetComponent<CannonModule>();
                if (ballista) module.Configure(Required<CannonSettings>(SettingsPath), Required<CannonShell>(BoltPath));
                var data = new SerializedObject(module);
                data.FindProperty("muzzleLocal").vector3Value = new Vector3(muzzle.x / size.x, muzzle.y / size.y, muzzle.z / size.z);
                data.ApplyModifiedPropertiesWithoutUndo();
                if (ballista)
                {
                    Transform bolt = visual.GetComponentsInChildren<Transform>(true)
                        .First(t => t.name == "SM_Wep_Ballista_Mounted_Bolt_01");
                    visual.AddComponent<SiegeWeaponVisual>().Configure(module, bolt.gameObject);
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static GameObject CopyModel(string modelName)
        {
            GameObject visual = UnityEngine.Object.Instantiate(Required<GameObject>(SourceFolder + modelName + ".prefab"));
            foreach (Collider collider in visual.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
            var converted = new Dictionary<Material, Material>();
            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = CharacterModelSetup.ToUrp(materials[i], converted, MaterialFolder);
                renderer.sharedMaterials = materials;
            }
            return visual;
        }

        static void AddCost(SiegeWeaponDefinition definition)
        {
            var data = new SerializedObject(Required<BuildCostTable>(CostsPath));
            SerializedProperty costs = data.FindProperty("weapons");
            for (int i = 0; i < costs.arraySize; i++)
                if (costs.GetArrayElementAtIndex(i).FindPropertyRelative("weapon").objectReferenceValue == definition) return;
            int index = costs.arraySize++;
            SerializedProperty entry = costs.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("weapon").objectReferenceValue = definition;
            entry.FindPropertyRelative("gold").intValue = 30;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddReference(SerializedProperty list, UnityEngine.Object value)
        {
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == value) return;
            int index = list.arraySize++;
            list.GetArrayElementAtIndex(index).objectReferenceValue = value;
        }

        static T Required<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path)
            ?? throw new InvalidOperationException("Missing " + path);
    }
}
