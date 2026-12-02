using System;
using System.Collections.Generic;
using ProjectNeo.Combat;
using ProjectNeo.Economy;
using ProjectNeo.Facilities;
using ProjectNeo.Run;
using ProjectNeo.Stats;
using UnityEditor;
using UnityEngine;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// COMBAT-20 player bow (user decisions 2026-12-01): a basic bow given at run start, a better bow in the shop, the bow
    /// settings on RunStart and the courtyard arrow supply look. Existing entries stay, so running it again changes nothing.
    /// Scene files are not touched. All values are temporary.
    /// </summary>
    public static class PlayerBowSetup
    {
        public const string BasicBow = "item_hunting_bow";
        public const string BetterBow = "item_war_bow";
        public const string SettingsPath = "Assets/_Project/Data/GameFlow/PlayerBow.asset";
        const string AttackPath = "Assets/_Project/Data/GameFlow/PlayerBowAttack.asset";
        const string SupplyPath = "Assets/_Project/Prefabs/UnitBattlePrototype/ArrowSupply.prefab";
        const string BowPath = "Assets/_Project/Prefabs/UnitBattlePrototype/PlayerBow.prefab";
        const string RunStartPath = "Assets/_Project/Data/GameFlow/Build/RunStart.asset";
        const string ShopPath = "Assets/_Project/Data/GameFlow/Facilities/Facility_Shop.asset";
        const string Animation = "Assets/_Project/Art/Characters/Animation/";
        const string BowModelPath = "Assets/ThirdParty/PolygonFantasyKingdom/Prefabs/Weapons/SM_Prop_Bow_01.prefab";
        // Inside the gate, beside the player's start, on open courtyard ground.
        static readonly Vector2 SupplySpot = new Vector2(24.5f, 96f);

        [MenuItem("ProjectNeo/Setup/Create Player Bow (COMBAT-20)")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before creating the player bow.");
            ItemDefinition basic = Bow(BasicBow, "사냥활", 0);
            ItemDefinition better = Bow(BetterBow, "전투활", 70, StatModifier.Flat(StatType.Attack, 5f));
            AddToShop(better);
            CreateSettings(basic);
            AssetDatabase.SaveAssets();
            RunSaveSetup.Apply();
        }

        static ItemDefinition Bow(string id, string name, int gold, params StatModifier[] modifiers)
        {
            ItemDefinition item = GameRewardSetup.Item(id, name, ItemKind.Equipment, gold);
            var data = new SerializedObject(item);
            data.FindProperty("slot").intValue = (int)EquipmentSlot.Bow;
            data.FindProperty("weaponAttack").objectReferenceValue = Attack();
            SerializedProperty icon = data.FindProperty("icon");
            if (icon.objectReferenceValue == null)
                icon.objectReferenceValue = FantasyHudStyle.Sprite("ICON_FantasyWarrior_Inventory_Arrows01_Clean");
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(item);
            if (modifiers.Length > 0) GameFacilitySetup.SetModifiers(item, modifiers);
            return item;
        }

        static WeaponAttackProfile Attack()
        {
            var existing = AssetDatabase.LoadAssetAtPath<WeaponAttackProfile>(AttackPath);
            if (existing != null) return existing;
            var arrow = AssetDatabase.LoadAssetAtPath<GameObject>(ArrowModelSetup.ProjectilePath)
                ?? throw new InvalidOperationException("Projectile prefab missing: " + ArrowModelSetup.ProjectilePath);
            WeaponAttackProfile attack = WeaponAttackProfile.Create(AttackKind.Projectile, 0f, 180f, projectilePrefab: arrow,
                projectileSpeed: 30f, projectileLifetime: 8f);
            AssetDatabase.CreateAsset(attack, AttackPath);
            return attack;
        }

        // The better bow joins the shop from Lv2, like the other tier 2 gear.
        static void AddToShop(ItemDefinition bow)
        {
            var shop = AssetDatabase.LoadAssetAtPath<FacilityDefinition>(ShopPath);
            if (shop == null) return;
            var data = new SerializedObject(shop);
            SerializedProperty levels = data.FindProperty("levels");
            for (int i = 1; i < levels.arraySize; i++)
            {
                SerializedProperty pool = levels.GetArrayElementAtIndex(i).FindPropertyRelative("itemPool");
                bool known = false;
                for (int k = 0; k < pool.arraySize; k++)
                    known |= pool.GetArrayElementAtIndex(k).FindPropertyRelative("item").objectReferenceValue == bow;
                if (known) continue;
                pool.InsertArrayElementAtIndex(pool.arraySize);
                SerializedProperty entry = pool.GetArrayElementAtIndex(pool.arraySize - 1);
                entry.FindPropertyRelative("item").objectReferenceValue = bow;
                entry.FindPropertyRelative("weight").floatValue = 1f;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(shop);
        }

        static void CreateSettings(ItemDefinition basic)
        {
            var settings = AssetDatabase.LoadAssetAtPath<PlayerBowSettings>(SettingsPath);
            if (settings == null)
            {
                settings = PlayerBowSettings.Create(basic, supplyPosition: GroundAt(SupplySpot));
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            var data = new SerializedObject(settings);
            data.FindProperty("startingBow").objectReferenceValue = basic;
            data.FindProperty("supplyVisual").objectReferenceValue = SupplyVisual();
            data.FindProperty("bowController").objectReferenceValue = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(PlayerAnimationSetup.BowController)
                ?? Load<RuntimeAnimatorController>(Animation + "AC_Unit_Ground_Masc_Bow.controller");
            data.FindProperty("bowAnimation").objectReferenceValue = AssetDatabase.LoadAssetAtPath<CharacterAnimationProfile>(PlayerAnimationSetup.BowProfile)
                ?? Load<CharacterAnimationProfile>(Animation + "CAP_Unit_Ground_Masc_Bow.asset");
            data.FindProperty("bowModel").objectReferenceValue = BowModel();
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);

            var start = new SerializedObject(Load<RunConfig>(RunStartPath));
            start.FindProperty("playerBow").objectReferenceValue = settings;
            start.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(start.targetObject);
        }

        // The pack bow uses built-in materials, so keep a prefab with URP copies (like the unit weapons) and no colliders.
        static GameObject BowModel()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(BowPath);
            if (existing != null) return existing;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(BowModelPath));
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
                return PrefabUtility.SaveAsPrefabAsset(instance, BowPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }

        // Reads the ground height from the open Game scene.
        static Vector3 GroundAt(Vector2 spot)
        {
            if (!Physics.Raycast(new Vector3(spot.x, 100f, spot.y), Vector3.down, out RaycastHit hit, 300f, ~0, QueryTriggerInteraction.Ignore))
                throw new InvalidOperationException("Open the Game scene first: no ground under the arrow supply spot.");
            return hit.point;
        }

        // Placeholder: a low post with arrows standing in it, no colliders.
        static GameObject SupplyVisual()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(SupplyPath);
            if (existing != null) return existing;
            var root = new GameObject("ArrowSupply");
            try
            {
                var converted = new Dictionary<Material, Material>();
                var arrow = Load<GameObject>(ArrowModelSetup.ArrowModelPath);
                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.name = "Post";
                post.transform.SetParent(root.transform, false);
                post.transform.localScale = new Vector3(0.7f, 0.35f, 0.7f);
                post.transform.localPosition = Vector3.up * 0.35f;
                for (int i = 0; i < 7; i++)
                {
                    float angle = i * Mathf.PI * 2f / 7f;
                    GameObject copy = UnityEngine.Object.Instantiate(arrow, root.transform);
                    copy.name = "Arrow" + i;
                    copy.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.2f, 0.75f, Mathf.Sin(angle) * 0.2f);
                    copy.transform.localRotation = Quaternion.Euler(90f, angle * Mathf.Rad2Deg, 0f);
                    foreach (Renderer renderer in copy.GetComponentsInChildren<Renderer>(true))
                    {
                        Material[] materials = renderer.sharedMaterials;
                        for (int m = 0; m < materials.Length; m++) materials[m] = CharacterModelSetup.ToUrp(materials[m], converted);
                        renderer.sharedMaterials = materials;
                    }
                }
                foreach (Collider body in root.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(body);
                return PrefabUtility.SaveAsPrefabAsset(root, SupplyPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Asset missing: " + path);
    }
}
