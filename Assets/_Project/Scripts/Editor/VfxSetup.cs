using System;
using System.Collections.Generic;
using ProjectNeo.Vfx;
using UnityEditor;
using UnityEngine;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// ART-10 효과 에셋을 만든다. Synty PolygonParticleFX 원본은 건드리지 않고 Assets/_Project/Art/Vfx/Prefabs에 변형 프리팹을 만들고,
    /// 효과 정의(VfxCueDefinition), 전체 예산(VfxBudgetSettings), 전투 효과 묶음(BattleVfxCueSet)을 만든다.
    /// 이미 있는 변형·정의·예산은 그대로 두고 묶음의 빈 칸만 채우므로, 플레이하며 고친 값은 다시 실행해도 남는다.
    /// 시작 수치는 Q-84 예산(맞음 32, 피 24, 폭발 8, 먼지 12, 유닛마다 0.15초, 맞음·피 60m, 폭발·붕괴 200m)을 따른다.
    /// </summary>
    public static class VfxSetup
    {
        public const string SourceFolder = "Assets/ThirdParty/PolygonParticleFX/Prefabs";
        public const string PrefabFolder = "Assets/_Project/Art/Vfx/Prefabs";
        public const string CueFolder = "Assets/_Project/Art/Vfx/Cues";
        public const string ResourceFolder = "Assets/_Project/Resources/Vfx";
        public const string BudgetPath = ResourceFolder + "/VfxBudgetSettings.asset";
        public const string CueSetPath = ResourceFolder + "/BattleVfxCueSet.asset";
        public const string MaterialFolder = "Assets/_Project/Art/Vfx/Materials";
        public const string ArrowTrailMaterialPath = MaterialFolder + "/Vfx_ArrowTrail.mat";
        public const string ArrowTrailSettingsPath = "Assets/_Project/Art/Vfx/Vfx_ArrowTrail.asset";
        public const string TrailChildName = "Trail";
        const string ParticleUnlitShader = "Universal Render Pipeline/Particles/Unlit";

        const float UnitCooldown = 0.15f;
        const float NearCull = 60f;
        const float FarCull = 200f;

        sealed class CueSpec
        {
            public string Name;
            public string Source;
            public int Cap;
            public float Cooldown;
            public float Cull;
            public float Lifetime;
            public bool KeepLoop;
            public bool Lights;
            public string Slot;
        }

        static readonly CueSpec[] Specs =
        {
            new CueSpec { Name = "Vfx_BlockSpark", Source = "FX_Impact_Metal_01", Cap = 32, Cooldown = UnitCooldown, Cull = NearCull, Lifetime = 1.2f, Slot = "blockSpark" },
            new CueSpec { Name = "Vfx_FleshHit", Source = "FX_BloodSplat_Small_01", Cap = 24, Cooldown = UnitCooldown, Cull = NearCull, Lifetime = 1.5f, Slot = "fleshHit" },
            new CueSpec { Name = "Vfx_Stagger", Source = "FX_StarStunned_01", Cap = 12, Cooldown = UnitCooldown, Cull = NearCull, Lifetime = 1.5f, KeepLoop = true, Slot = "stagger" },
            new CueSpec { Name = "Vfx_Heal", Source = "FX_Heal_01", Cap = 4, Cull = NearCull, Lifetime = 3.5f, Slot = "heal" },
            new CueSpec { Name = "Vfx_CannonMuzzle", Source = "FX_CannonShot_01", Cap = 8, Cull = FarCull, Lifetime = 3f, Lights = true, Slot = "cannonMuzzle" },
            new CueSpec { Name = "Vfx_CannonReady", Source = "FX_Sparks_01", Cap = 8, Cull = NearCull, Lifetime = 1f, Slot = "cannonReady" },
            new CueSpec { Name = "Vfx_ShellExplosion", Source = "FX_Explosion_01", Cap = 8, Cull = FarCull, Lifetime = 3f, Slot = "shellExplosion" },
            new CueSpec { Name = "Vfx_WallCollapse", Source = "FX_ShardRock_Explosion_01", Cap = 8, Cull = FarCull, Lifetime = 4f, Slot = "wallCollapse" },
            new CueSpec { Name = "Vfx_CollapseDust", Source = "FX_Dust_Big_01", Cap = 12, Cull = FarCull, Lifetime = 6f, Slot = "collapseDust" },
            new CueSpec { Name = "Vfx_GateBreak", Source = "FX_Impact_Wood_01", Cap = 8, Cull = FarCull, Lifetime = 2f, Slot = "gateBreak" },
        };

        [MenuItem("ProjectNeo/Setup/Battle VFX (ART-10)")]
        public static string Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode first.");

            EnsureFolder(PrefabFolder);
            EnsureFolder(CueFolder);
            EnsureFolder(ResourceFolder);

            var created = new List<string>();
            var missing = new List<string>();
            var cues = new Dictionary<string, VfxCueDefinition>();
            foreach (CueSpec spec in Specs)
            {
                GameObject prefab = EnsureVariant(spec, created);
                if (prefab == null) { missing.Add(spec.Source); continue; }
                cues[spec.Slot] = EnsureCue(spec, prefab, created);
            }

            if (AssetDatabase.LoadAssetAtPath<VfxBudgetSettings>(BudgetPath) == null)
            {
                AssetDatabase.CreateAsset(VfxBudgetSettings.Create(), BudgetPath);
                created.Add(BudgetPath);
            }

            var set = AssetDatabase.LoadAssetAtPath<BattleVfxCueSet>(CueSetPath);
            if (set == null)
            {
                set = BattleVfxCueSet.Create();
                AssetDatabase.CreateAsset(set, CueSetPath);
                created.Add(CueSetPath);
            }
            var serialized = new SerializedObject(set);
            int filled = 0;
            foreach (KeyValuePair<string, VfxCueDefinition> pair in cues)
            {
                SerializedProperty slot = serialized.FindProperty(pair.Key);
                if (slot == null || slot.objectReferenceValue != null) continue;
                slot.objectReferenceValue = pair.Value;
                filled++;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();

            bool trail = ApplyArrowTrail(created);
            string report = $"created={created.Count} filledSlots={filled} missingSources={missing.Count} arrowTrail={trail}"
                + (missing.Count > 0 ? " (" + string.Join(", ", missing) + ")" : string.Empty);
            Debug.Log("VfxSetup: " + report);
            return report;
        }

        /// <summary>원본의 변형 프리팹을 만든다. 한 번만 나오는 효과는 반복을 끈다. 이미 있으면 그대로 쓴다.</summary>
        static GameObject EnsureVariant(CueSpec spec, List<string> created)
        {
            string path = $"{PrefabFolder}/{spec.Name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{SourceFolder}/{spec.Source}.prefab");
            if (source == null) return null;

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                foreach (ParticleSystem system in instance.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ParticleSystem.MainModule main = system.main;
                    if (!spec.KeepLoop) main.loop = false;
                    main.playOnAwake = false;
                    main.stopAction = ParticleSystemStopAction.None;
                    if (!spec.Lights)
                    {
                        ParticleSystem.LightsModule lights = system.lights;
                        lights.enabled = false;
                    }
                }
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
                if (!spec.Lights)
                    foreach (Light light in instance.GetComponentsInChildren<Light>(true)) light.enabled = false;
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, path);
                created.Add(path);
                return saved;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        static VfxCueDefinition EnsureCue(CueSpec spec, GameObject prefab, List<string> created)
        {
            string path = $"{CueFolder}/{spec.Name}.asset";
            var cue = AssetDatabase.LoadAssetAtPath<VfxCueDefinition>(path);
            if (cue != null) return cue;
            cue = VfxCueDefinition.Create(prefab, spec.Cap, spec.Cooldown, spec.Cull, spec.Lifetime, spec.Lights);
            AssetDatabase.CreateAsset(cue, path);
            created.Add(path);
            return cue;
        }

        /// <summary>
        /// 화살 발사체의 Visual 아래에 궤적(TrailRenderer + VfxProjectileTrail)을 붙인다. 이미 있으면 설정만 다시 연결한다.
        /// ArrowModelSetup이 Visual을 다시 만들 때도 부른다. 화살 프리팹이 없으면 false.
        /// </summary>
        public static bool ApplyArrowTrail(List<string> created = null)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ArrowModelSetup.ProjectilePath) == null) return false;
            VfxTrailSettings settings = EnsureArrowTrailSettings(created);

            GameObject root = PrefabUtility.LoadPrefabContents(ArrowModelSetup.ProjectilePath);
            try
            {
                Transform visual = root.transform.Find("Visual");
                if (visual == null) return false;
                Transform child = visual.Find(TrailChildName);
                if (child == null)
                {
                    child = new GameObject(TrailChildName).transform;
                    child.SetParent(visual, false);
                }
                if (!child.TryGetComponent(out TrailRenderer _)) child.gameObject.AddComponent<TrailRenderer>();
                if (!child.TryGetComponent(out VfxProjectileTrail trail)) trail = child.gameObject.AddComponent<VfxProjectileTrail>();
                trail.Configure(settings);
                PrefabUtility.SaveAsPrefabAsset(root, ArrowModelSetup.ProjectilePath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            return true;
        }

        static VfxTrailSettings EnsureArrowTrailSettings(List<string> created)
        {
            EnsureFolder(MaterialFolder);
            var material = AssetDatabase.LoadAssetAtPath<Material>(ArrowTrailMaterialPath);
            if (material == null)
            {
                Shader shader = Shader.Find(ParticleUnlitShader);
                if (shader == null) throw new InvalidOperationException("Shader missing: " + ParticleUnlitShader);
                material = new Material(shader) { name = "Vfx_ArrowTrail" };
                // 투명(알파 섞기). 꼬리로 갈수록 옅어지는 정점 색을 그대로 쓴다.
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                material.SetColor("_BaseColor", Color.white);
                AssetDatabase.CreateAsset(material, ArrowTrailMaterialPath);
                created?.Add(ArrowTrailMaterialPath);
            }
            var settings = AssetDatabase.LoadAssetAtPath<VfxTrailSettings>(ArrowTrailSettingsPath);
            if (settings == null)
            {
                settings = VfxTrailSettings.Create(material);
                AssetDatabase.CreateAsset(settings, ArrowTrailSettingsPath);
                created?.Add(ArrowTrailSettingsPath);
            }
            return settings;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
