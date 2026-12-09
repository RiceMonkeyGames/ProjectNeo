using System;
using System.Collections.Generic;
using System.Linq;
using ProjectNeo.Combat;
using ProjectNeo.Flow;
using ProjectNeo.Town;
using ProjectNeo.Walls;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace ProjectNeo.Editor
{
    /// <summary>ART-09: 프로젝트 전용 장인 프리팹·애니메이션과 Town 연결을 Editor API로 만든다.</summary>
    public static class GameArtisanSetup
    {
        const string Folder = "Assets/_Project/Art/Town/Artisans";
        const string PrefabPath = Folder + "/Artisan.prefab";
        const string SettingsPath = "Assets/_Project/Data/GameFlow/Artisans.asset";
        const string ControllerPath = Folder + "/AC_Artisan.controller";
        const string ClipPath = Folder + "/HammerWall.anim";
        const string SourceClip = "Assets/ThirdParty/ExplosiveLLC/Crafting Mecanim Animation Pack/Animations/Crafter@Item-Hammer-Wall.FBX";

        [MenuItem("ProjectNeo/Setup/Apply Artisan NPCs (ART-09)")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Project/Scenes/Game.unity") throw new InvalidOperationException("Open Game.unity first.");
            TownDirector town = UnityEngine.Object.FindAnyObjectByType<TownDirector>();
            GameBuildEconomy economy = UnityEngine.Object.FindAnyObjectByType<GameBuildEconomy>();
            ConstructionWorld world = UnityEngine.Object.FindAnyObjectByType<ConstructionWorld>();
            ConstructionStation station = UnityEngine.Object.FindAnyObjectByType<ConstructionStation>();
            if (town == null || economy == null || world == null || station?.Npc == null)
                throw new InvalidOperationException("Game requires Town, construction station NPC and build economy.");
            GameCourtyardArtSetup.EnsureFolder(Folder);
            RuntimeAnimatorController controller = CreateController();
            TownResident prefab = CreatePrefab(controller);
            ArtisanSettings settings = CombatPrototypeSetup.Save(ArtisanSettings.Create(prefab), SettingsPath);
            var settingsData = new SerializedObject(settings);
            settingsData.FindProperty("prefab").objectReferenceValue = prefab;
            settingsData.ApplyModifiedPropertiesWithoutUndo();
            ArtisanDirector director = town.GetComponent<ArtisanDirector>();
            if (director == null) director = town.gameObject.AddComponent<ArtisanDirector>();
            var directorData = new SerializedObject(director);
            directorData.FindProperty("m_Name").stringValue = town.gameObject.name;
            directorData.ApplyModifiedPropertiesWithoutUndo();
            Vector3 home = station.Npc.transform.position + station.Npc.transform.forward * 2f;
            director.Configure(town, settings, economy, world, home);
            EditorUtility.SetDirty(director);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("ART-09: Artisan prefab, settings and Town director applied.");
        }

        static RuntimeAnimatorController CreateController()
        {
            StripClipEvents(AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath));
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (existing != null) return existing;
            string source = "Assets/_Project/Art/Town/AC_Town_Femn.controller";
            if (!AssetDatabase.CopyAsset(source, ControllerPath)) throw new InvalidOperationException("Missing " + source);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            if (clip == null)
            {
                AnimationClip original = AssetDatabase.LoadAllAssetsAtPath(SourceClip).OfType<AnimationClip>()
                    .First(c => !c.name.StartsWith("__preview", StringComparison.Ordinal));
                clip = UnityEngine.Object.Instantiate(original);
                clip.name = "ArtisanHammerWall";
                var options = AnimationUtility.GetAnimationClipSettings(clip);
                options.loopTime = true;
                options.loopBlend = true;
                AnimationUtility.SetAnimationClipSettings(clip, options);
                AnimationUtility.SetAnimationEvents(clip, Array.Empty<AnimationEvent>());
                AssetDatabase.CreateAsset(clip, ClipPath);
            }
            controller.AddParameter(ArtisanWorkVisual.WorkingParameter, AnimatorControllerParameterType.Bool);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState idle = machine.defaultState;
            AnimatorState work = machine.AddState("Working");
            work.motion = clip;
            AnimatorStateTransition start = idle.AddTransition(work);
            start.hasExitTime = false; start.duration = 0.15f;
            start.AddCondition(AnimatorConditionMode.If, 0f, ArtisanWorkVisual.WorkingParameter);
            AnimatorStateTransition stop = work.AddTransition(idle);
            stop.hasExitTime = false; stop.duration = 0.15f;
            stop.AddCondition(AnimatorConditionMode.IfNot, 0f, ArtisanWorkVisual.WorkingParameter);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        static void StripClipEvents(AnimationClip clip)
        {
            if (clip == null || AnimationUtility.GetAnimationEvents(clip).Length == 0) return;
            AnimationUtility.SetAnimationEvents(clip, Array.Empty<AnimationEvent>());
            EditorUtility.SetDirty(clip);
        }

        static TownResident CreatePrefab(RuntimeAnimatorController controller)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TownResident>(PrefabPath);
            if (existing != null) return existing;
            var root = new GameObject("Artisan");
            try
            {
                var agent = root.AddComponent<NavMeshAgent>();
                agent.radius = 0.25f; agent.height = 1.85f;
                agent.acceleration = 10f; agent.angularSpeed = 540f; agent.stoppingDistance = 0.2f;
                agent.avoidancePriority = 99;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
                agent.enabled = false;
                var resident = root.AddComponent<TownResident>();
                var visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                var materials = new Dictionary<Material, Material>();
                GameObject model = GameCourtyardArtSetup.Spawn(visual.transform, "Model", "Characters/SM_Chr_Blacksmith_Female_01",
                    0f, materials, false, materialFolder: "Assets/_Project/Art/Town/Materials");
                Animator animator = model.GetComponent<Animator>();
                if (animator == null) animator = model.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (model.GetComponent<CharacterAnimationEventSink>() == null) model.AddComponent<CharacterAnimationEventSink>();
                Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                if (hand == null) throw new InvalidOperationException("Artisan requires humanoid right hand.");
                GameObject hammer = GameCourtyardArtSetup.Spawn(hand, "WorkHammer", "Items/SM_Item_Hammer_01", 0f, materials,
                    false, materialFolder: "Assets/_Project/Art/Town/Materials");
                hammer.transform.localRotation = Quaternion.identity;
                hammer.SetActive(false);
                resident.Configure(agent, animator, true, Vector3.zero, 0f);
                visual.AddComponent<ArtisanWorkVisual>().Configure(resident, animator, hammer);
                foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    var componentData = new SerializedObject(component);
                    componentData.FindProperty("m_Name").stringValue = component.gameObject.name;
                    componentData.ApplyModifiedPropertiesWithoutUndo();
                }
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath).GetComponent<TownResident>();
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
