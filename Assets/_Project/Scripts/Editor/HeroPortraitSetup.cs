using System;
using System.IO;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Flow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// ART-12: 영웅·병사·플레이어의 UI 얼굴 그림을 몸체 프리팹에서 찍어(<see cref="Folder"/>) 정의의 Portrait에 넣는다.
    /// 모델을 전투 대기 자세로 두고 머리 뼈를 앞·오른쪽에서 가슴까지 담는다. 배경은 UI 칸 바탕과 같은 남색이다.
    /// 같은 메뉴가 Game 씬 장비 창의 얼굴 칸(<c>Portrait/SPR_Portrait</c>)이 없으면 만들어 연결한다.
    /// 모델을 바꾼 뒤(<see cref="HeroModelSetup"/>) 다시 실행하면 그림을 새로 찍는다.
    /// </summary>
    public static class HeroPortraitSetup
    {
        public const string Folder = "Assets/_Project/Art/UI/Portraits";
        public const int Size = 256;
        const string GameScene = "Assets/_Project/Scenes/Game.unity";
        const string HeroData = "Assets/_Project/Data/GameFlow/Heroes/";
        const string SoldierData = "Assets/_Project/Data/UnitBattlePrototype/";
        const string PlayerData = "Assets/_Project/Data/CombatPrototype/Player.asset";
        const string PlayerPrefab = "Assets/_Project/Prefabs/CombatPrototype/Player.prefab";
        // 머리 뼈 위로 올려 볼 높이와 카메라 거리(모델 키 1.8m 안팎 기준). 머리·어깨·가슴 위가 담긴다.
        const float FaceLift = 0.07f;
        const float Distance = 1.35f;
        const float FieldOfView = 30f;
        static readonly Vector3 ViewDirection = new Vector3(0.35f, 0.08f, 1f);
        // UI 얼굴 칸 바탕(장비 창 navy fill)과 같은 색. 미리보기 렌더는 알파를 남기지 않아 바탕을 칠해 둔다.
        static readonly Color Background = new Color32(0x12, 0x2A, 0x5A, 0xFF);

        [MenuItem("ProjectNeo/Setup/Capture Unit Portraits (ART-12)")]
        public static string Apply()
        {
            EnsureFolder(Folder);
            int captured = 0;
            foreach (string id in new[] { "hero_swordsman", "hero_archer", "hero_knight", "hero_paladin" })
            {
                var hero = Load<HeroDefinition>(HeroData + id + ".asset");
                hero.SetPortrait(Capture(hero.UnitPrefab, id));
                EditorUtility.SetDirty(hero);
                captured++;
            }
            foreach (string id in new[] { "allied_melee", "allied_ranged" })
            {
                var soldier = Load<SoldierDefinition>(SoldierData + id + ".asset");
                soldier.SetPortrait(Capture(soldier.UnitPrefab, id));
                EditorUtility.SetDirty(soldier);
                captured++;
            }
            var player = Load<HeroDefinition>(PlayerData);
            player.SetPortrait(Capture(Load<GameObject>(PlayerPrefab), "player"));
            EditorUtility.SetDirty(player);
            captured++;
            AssetDatabase.SaveAssets();
            return "portraits=" + captured + " " + WireEquipmentWindow();
        }

        /// <summary>몸체 프리팹을 대기 자세로 찍어 <c>Portrait_아이디.png</c> 스프라이트로 저장한다.</summary>
        public static Sprite Capture(GameObject unitPrefab, string id)
        {
            if (unitPrefab == null) throw new InvalidOperationException("No body prefab for " + id);
            string path = Folder + "/Portrait_" + id + ".png";
            File.WriteAllBytes(path, Render(unitPrefab));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = Size;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static byte[] Render(GameObject unitPrefab)
        {
            var preview = new PreviewRenderUtility();
            Texture2D image = null;
            try
            {
                GameObject instance = Object.Instantiate(unitPrefab);
                instance.SetActive(true);
                preview.AddSingleGO(instance);
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Animator animator = ModelAnimator(instance);
                Pose(animator);
                Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
                Vector3 face = (head != null ? head.position : instance.transform.position + Vector3.up * 1.6f) + Vector3.up * FaceLift;

                preview.lights[0].transform.rotation = Quaternion.Euler(30f, 200f, 0f);
                preview.lights[0].intensity = 1.25f;
                preview.lights[1].transform.rotation = Quaternion.Euler(15f, 330f, 0f);
                preview.lights[1].intensity = 0.55f;
                preview.ambientColor = new Color(0.40f, 0.40f, 0.43f);
                Camera camera = preview.camera;
                camera.fieldOfView = FieldOfView;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Background;
                camera.transform.position = face + ViewDirection.normalized * Distance;
                camera.transform.LookAt(face);
                camera.nearClipPlane = 0.05f;
                camera.farClipPlane = Distance + 5f;
                preview.BeginStaticPreview(new Rect(0, 0, Size, Size));
                preview.Render(true);
                image = preview.EndStaticPreview();
                return image.EncodeToPNG();
            }
            finally
            {
                preview.Cleanup();
                if (image != null) Object.DestroyImmediate(image);
            }
        }

        /// <summary>몸체의 보이는 모델 애니메이터(변형 프리팹이 끈 기반 모델은 건너뛴다).</summary>
        static Animator ModelAnimator(GameObject instance)
        {
            var driver = instance.GetComponentInChildren<CharacterModelAnimator>(true);
            Transform root = driver != null ? driver.transform : instance.transform;
            foreach (Animator animator in root.GetComponentsInChildren<Animator>(false))
                if (animator.isHuman) return animator;
            throw new InvalidOperationException(instance.name + " has no visible humanoid model.");
        }

        /// <summary>컨트롤러의 전투 대기(근접·활) 클립 한 장면으로 자세를 잡는다. 없으면 기본 자세로 찍는다.</summary>
        static void Pose(Animator animator)
        {
            if (animator.runtimeAnimatorController == null) return;
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (!clip.name.Contains("CombatIdle") && !clip.name.Contains("BowIdle")) continue;
                clip.SampleAnimation(animator.gameObject, clip.length * 0.25f);
                return;
            }
        }

        /// <summary>Game 씬 장비 창 얼굴 칸에 그림 칸이 없으면 만들고 연결한다. 이미 있으면 연결만 확인한다.</summary>
        static string WireEquipmentWindow()
        {
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty) return "equipment window skipped: save or discard open scene changes first";
            var scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
            GameEquipment equipment = Object.FindFirstObjectByType<GameEquipment>(FindObjectsInactive.Include);
            if (equipment == null) return "equipment window not found";
            Transform portrait = DollPortrait();
            if (portrait == null) return "equipment portrait box not found";
            Transform face = portrait.Find("SPR_Portrait");
            Image image;
            if (face == null)
            {
                var node = new GameObject("SPR_Portrait", typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)node.transform;
                rect.SetParent(portrait, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(4f, 4f);
                rect.offsetMax = new Vector2(-4f, -4f);
                Transform frame = portrait.Find("SPR_Frame");
                if (frame != null) rect.SetSiblingIndex(frame.GetSiblingIndex());
                image = node.GetComponent<Image>();
                image.preserveAspect = true;
                image.raycastTarget = false;
                image.enabled = false;
            }
            else image = face.GetComponent<Image>();
            equipment.ConfigurePortrait(image);
            EditorUtility.SetDirty(equipment);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return face == null ? "equipment portrait added" : "equipment portrait wired";
        }

        /// <summary>장비 창 인형 상자(<c>DollBox</c>)의 얼굴 칸. 장비 창 UI는 GameEquipment와 다른 HUD 루트 아래에 있다.</summary>
        static Transform DollPortrait()
        {
            foreach (RectTransform node in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (node.name == "Portrait" && node.parent != null && node.parent.name == "DollBox") return node;
            return null;
        }

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("Missing " + path);
            return asset;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
