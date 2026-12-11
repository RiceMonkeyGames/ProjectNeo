using System;
using System.Collections.Generic;
using ProjectNeo.Characters;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// ART-12: 영웅마다 전용 몸체 프리팹(<see cref="PrefabFolder"/>)을 만들어 영웅 정의의 몸체로 넣는다.
    /// 몸체는 일반 병사 프리팹(근접·원거리)의 변형이라 전투 부품과 동작 묶음은 그대로 물려받고 모델·무기만 다르다.
    /// PolygonFantasyHeroCharacters 셰이더는 Built-in 전용(URP에서 분홍색)이라, 팩에 든 색 아틀라스를 입힌 URP Lit 머티리얼을
    /// 영웅마다 만들어 쓴다(검사 파랑 01, 궁수 청록 04, 성기사 금색·흰색 03의 머리털을 금발로 바꾼 복사본).
    /// 다시 실행해도 같은 결과가 나온다. 모델 선택은 사용자 결정(2026-12-11, ART-12 작업 파일).
    /// </summary>
    public static class HeroModelSetup
    {
        public const string PrefabFolder = "Assets/_Project/Prefabs/Heroes";
        public const string ArtFolder = "Assets/_Project/Art/Characters/Heroes";
        const string HeroData = "Assets/_Project/Data/GameFlow/Heroes/";
        const string Units = "Assets/_Project/Prefabs/UnitBattlePrototype/";
        const string FantasyHero = "Assets/ThirdParty/PolygonFantasyHeroCharacters/";
        const string Preset = FantasyHero + "Prefabs/Characters_Presets/Chr_FantasyHero_Preset_";
        const string Atlas = FantasyHero + "Textures/Textures/PolygonFantasyHero_Texture_";
        const string FantasyHeroMaterial = FantasyHero + "Materials/FantasyHero.mat";
        const string Parts = "Modular_Characters/";
        const string HairDye = "Blond";
        static readonly Color BlondColor = new Color(0.86f, 0.70f, 0.40f);

        /// <summary>한 영웅의 몸체 규칙. <c>atlas</c>가 있으면 PolygonFantasyHeroCharacters 모듈 모델이다.</summary>
        readonly struct HeroBody
        {
            public readonly string Id;
            public readonly string BaseUnit;
            public readonly string Model;
            public readonly bool Bow;
            public readonly string Weapon;
            public readonly string AtlasId;
            public readonly bool BlondHair;
            public readonly string[] Hide;
            public readonly string[] Show;

            public HeroBody(string id, string baseUnit, string model, bool bow, string weapon, string atlasId = null,
                bool blondHair = false, string[] hide = null, string[] show = null)
            {
                Id = id; BaseUnit = baseUnit; Model = model; Bow = bow; Weapon = weapon; AtlasId = atlasId;
                BlondHair = blondHair; Hide = hide ?? Array.Empty<string>(); Show = show ?? Array.Empty<string>();
            }
        }

        // 성기사: 프리셋 47 몸에서 투구 머리를 빼고 맨얼굴·눈썹·짧은 머리·턱수염을 끼운다(Adventure 흰 기사 얼굴을 본뜸).
        static readonly string[] PaladinShow =
        {
            Parts + "Male_Parts/Male_00_Head/Male_Head_All_Elements/Chr_Head_Male_00",
            Parts + "Male_Parts/Male_01_Eyebrows/Chr_Eyebrow_Male_01",
            Parts + "All_Gender_Parts/All_01_Hair/Chr_Hair_03",
            Parts + "Male_Parts/Male_02_FacialHair/Chr_FacialHair_Male_10",
        };

        static readonly HeroBody[] Bodies =
        {
            new HeroBody("hero_swordsman", Units + "allied_melee.prefab", Preset + "5.prefab", false,
                FantasyHero + "Prefabs/Weapons/SM_Wep_Sword_01.prefab", "01_A"),
            new HeroBody("hero_archer", Units + "allied_ranged.prefab", Preset + "12.prefab", true,
                "Assets/ThirdParty/PolygonFantasyKingdom/Prefabs/Weapons/SM_Prop_Bow_01.prefab", "04_A"),
            new HeroBody("hero_knight", Units + "allied_melee.prefab",
                "Assets/ThirdParty/PolygonDungeon/Prefabs/Characters/Character_Hero_Knight_Male.prefab", false,
                "Assets/ThirdParty/PolygonDungeon/Prefabs/Weapons/SM_Wep_Ornate_Sword_01.prefab"),
            new HeroBody("hero_paladin", Units + "allied_melee.prefab", Preset + "47.prefab", false,
                FantasyHero + "Prefabs/Weapons/SM_Wep_Mace_01.prefab", "03_A", true,
                new[] { Parts + "Male_Parts/Male_00_Head/Male_Head_No_Elements/Chr_Head_No_Elements_Male_05" }, PaladinShow),
        };

        [MenuItem("ProjectNeo/Setup/Apply Hero Models (ART-12)")]
        public static void Apply()
        {
            EnsureFolder(PrefabFolder);
            EnsureFolder(ArtFolder);
            var fantasyHero = AssetDatabase.LoadAssetAtPath<Material>(FantasyHeroMaterial);
            if (fantasyHero == null) throw new InvalidOperationException("Missing " + FantasyHeroMaterial + " (init the ThirdParty submodule).");
            foreach (HeroBody body in Bodies)
            {
                string unitPath = PrefabFolder + "/" + body.Id + ".prefab";
                EnsureVariant(unitPath, body.BaseUnit);
                var converted = new Dictionary<Material, Material>();
                if (body.AtlasId != null) converted[fantasyHero] = HeroMaterial(body);
                Action<GameObject> prepare = body.AtlasId != null ? instance => PrepareModular(instance, body) : null;
                CharacterModelSetup.ApplyHeroModel(unitPath, body.BaseUnit, body.Model, body.Bow, body.Weapon, prepare, converted);
                AssignToHero(body.Id, AssetDatabase.LoadAssetAtPath<GameObject>(unitPath));
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>기반 유닛의 변형 프리팹이 없으면 만든다. 이미 있으면 그대로 둔다(모델은 매번 다시 단다).</summary>
        static void EnsureVariant(string unitPath, string basePath)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(unitPath) != null) return;
            var baseUnit = AssetDatabase.LoadAssetAtPath<GameObject>(basePath);
            if (baseUnit == null) throw new InvalidOperationException("Missing base unit " + basePath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(baseUnit);
            try { PrefabUtility.SaveAsPrefabAsset(instance, unitPath); }
            finally { Object.DestroyImmediate(instance); }
        }

        /// <summary>
        /// 모듈 모델을 풀어 고른 부품만 남긴다. 프리셋은 720개 부품을 모두 품고 대부분 꺼 두므로,
        /// 꺼진 부품을 지워 프리팹을 가볍게 하고 영웅 규칙대로 부품을 끄고 켠다.
        /// </summary>
        static void PrepareModular(GameObject instance, HeroBody body)
        {
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (string path in body.Hide) Part(instance, path).gameObject.SetActive(false);
            foreach (string path in body.Show) Part(instance, path).gameObject.SetActive(true);
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                if (!ShownWithin(renderer.transform, instance.transform)) Object.DestroyImmediate(renderer.gameObject);
        }

        static Transform Part(GameObject instance, string path)
        {
            Transform part = instance.transform.Find(path);
            if (part == null) throw new InvalidOperationException(instance.name + " has no part " + path);
            return part;
        }

        static bool ShownWithin(Transform node, Transform top)
        {
            for (Transform t = node; t != null && t != top; t = t.parent)
                if (!t.gameObject.activeSelf) return false;
            return true;
        }

        /// <summary>영웅 전용 URP Lit 머티리얼(<c>Hero_아이디.mat</c>). 기본 맵은 팩의 색 아틀라스 또는 금발 복사본이다.</summary>
        static Material HeroMaterial(HeroBody body)
        {
            string path = ArtFolder + "/Hero_" + body.Id.Replace("hero_", "") + ".mat";
            Texture2D atlas = body.BlondHair ? DyedAtlas(body, HairDye, BlondColor) : LoadAtlas(body.AtlasId);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = material == null;
            if (created) material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetTexture("_BaseMap", atlas);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.1f);
            material.enableInstancing = true;
            if (created) AssetDatabase.CreateAsset(material, path);
            else EditorUtility.SetDirty(material);
            return material;
        }

        static Texture2D LoadAtlas(string atlasId)
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Atlas + atlasId + ".png");
            if (atlas == null) throw new InvalidOperationException("Missing atlas " + Atlas + atlasId + ".png");
            return atlas;
        }

        /// <summary>
        /// 아틀라스 복사본에서 머리털(머리카락·눈썹·수염) 색칸만 <paramref name="dye"/>로 바꿔 PNG로 저장한다.
        /// 켜진 머리털 부품의 UV가 가리키는 픽셀에서 같은 색으로 이어진 칸을 채우고, 원래 명암 비율은 남긴다.
        /// </summary>
        static Texture2D DyedAtlas(HeroBody body, string dyeName, Color dye)
        {
            Texture2D source = LoadAtlas(body.AtlasId);
            string path = ArtFolder + "/PolygonFantasyHero_Texture_" + body.AtlasId + "_" + dyeName + ".png";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(body.Model);
            var seeds = new List<Vector2>();
            foreach (string part in body.Show)
            {
                if (!part.Contains("Hair") && !part.Contains("Eyebrow")) continue;
                Transform node = model.transform.Find(part);
                if (node != null && node.TryGetComponent(out SkinnedMeshRenderer skinned)) seeds.AddRange(skinned.sharedMesh.uv);
            }
            Texture2D copy = ReadableCopy(source);
            try
            {
                Color[] pixels = copy.GetPixels();
                Dye(pixels, copy.width, copy.height, seeds, dye);
                copy.SetPixels(pixels);
                System.IO.File.WriteAllBytes(path, copy.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(copy); }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var from = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(source));
            var to = (TextureImporter)AssetImporter.GetAtPath(path);
            to.sRGBTexture = from.sRGBTexture;
            to.mipmapEnabled = from.mipmapEnabled;
            to.filterMode = from.filterMode;
            to.maxTextureSize = from.maxTextureSize;
            to.textureCompression = from.textureCompression;
            to.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Texture2D ReadableCopy(Texture2D source)
        {
            RenderTexture target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            try
            {
                Graphics.Blit(source, target);
                RenderTexture.active = target;
                var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, false);
                copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
                copy.Apply();
                return copy;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        /// <summary>씨앗 UV마다 같은 색(허용 오차 안)으로 이어진 픽셀을 반경 안에서 채운다. 원래 밝기 비율을 곱해 명암을 남긴다.</summary>
        static void Dye(Color[] pixels, int width, int height, List<Vector2> seeds, Color dye)
        {
            const float Tolerance = 0.06f;
            const int Radius = 48;
            var done = new bool[pixels.Length];
            var open = new Stack<int>();
            foreach (Vector2 uv in seeds)
            {
                int sx = Mathf.Clamp((int)(uv.x * width), 0, width - 1);
                int sy = Mathf.Clamp((int)(uv.y * height), 0, height - 1);
                int start = sy * width + sx;
                if (done[start]) continue;
                Color seed = pixels[start];
                float seedLight = (seed.r + seed.g + seed.b) / 3f + 0.0001f;
                open.Push(start);
                while (open.Count > 0)
                {
                    int i = open.Pop();
                    if (done[i]) continue;
                    Color c = pixels[i];
                    if (Mathf.Abs(c.r - seed.r) + Mathf.Abs(c.g - seed.g) + Mathf.Abs(c.b - seed.b) > Tolerance) continue;
                    done[i] = true;
                    int x = i % width, y = i / width;
                    if (Mathf.Abs(x - sx) > Radius || Mathf.Abs(y - sy) > Radius) continue;
                    Color dyed = dye * Mathf.Clamp((c.r + c.g + c.b) / 3f / seedLight, 0.6f, 1.4f);
                    dyed.a = c.a;
                    pixels[i] = dyed;
                    if (x > 0) open.Push(i - 1);
                    if (x < width - 1) open.Push(i + 1);
                    if (y > 0) open.Push(i - width);
                    if (y < height - 1) open.Push(i + width);
                }
            }
        }

        static void AssignToHero(string heroId, GameObject unit)
        {
            var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(HeroData + heroId + ".asset");
            if (hero == null) throw new InvalidOperationException("Missing hero data " + heroId + " (run Create Tavern Heroes).");
            hero.SetUnitPrefab(unit);
            EditorUtility.SetDirty(hero);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
