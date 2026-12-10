using System;
using System.Linq;
using ProjectNeo.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectNeo.Editor
{
    /// <summary>ART-14: player-only controllers, directional gaits and grounded/airborne presentation.</summary>
    public static class PlayerAnimationSetup
    {
        const string Folder = CharacterModelSetup.AnimationFolder;
        const string Source = "Assets/ThirdParty/Synty/AnimationBaseLocomotion/Animations/Polygon/Masculine/";
        const string PlayerPrefab = "Assets/_Project/Prefabs/CombatPrototype/Player.prefab";
        public const string MeleeController = Folder + "/AC_Player_Melee.controller";
        public const string BowController = Folder + "/AC_Player_Bow.controller";
        public const string MeleeProfile = Folder + "/CAP_Player_Melee.asset";
        public const string BowProfile = Folder + "/CAP_Player_Bow.asset";
        const string MaskPath = Folder + "/AM_PlayerUpperBody.mask";

        [MenuItem("ProjectNeo/Setup/Improve Player Animations (ART-14)")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before updating player animations.");
            Build("Melee", MeleeController, MeleeProfile);
            Build("Bow", BowController, BowProfile);
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefab);
            try
            {
                var view = root.GetComponentInChildren<CharacterModelAnimator>(true);
                if (view == null) throw new InvalidOperationException("Apply Player Model first.");
                var data = new SerializedObject(view);
                var animator = (Animator)data.FindProperty("animator").objectReferenceValue;
                animator.runtimeAnimatorController = Load<AnimatorController>(MeleeController);
                data.FindProperty("profile").objectReferenceValue = Load<CharacterAnimationProfile>(MeleeProfile);
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefab);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }

            var bow = AssetDatabase.LoadAssetAtPath<PlayerBowSettings>(PlayerBowSetup.SettingsPath);
            if (bow != null)
            {
                var settings = new SerializedObject(bow);
                settings.FindProperty("bowController").objectReferenceValue = Load<AnimatorController>(BowController);
                settings.FindProperty("bowAnimation").objectReferenceValue = Load<CharacterAnimationProfile>(BowProfile);
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.SaveAssets();
            // 플레이어 묶음에도 사다리 오르기를 더한다(ART-11).
            LadderClimbAnimationSetup.Apply();
        }

        static void Build(string style, string controllerPath, string profilePath)
        {
            string sourceController = Folder + "/AC_Unit_Ground_Masc_" + style + ".controller";
            string sourceProfile = Folder + "/CAP_Unit_Ground_Masc_" + style + ".asset";
            CopyOnce(sourceController, controllerPath);
            CopyOnce(sourceProfile, profilePath);
            CopyOnce(CharacterModelSetup.UpperBodyMaskPath, MaskPath);
            var profile = Load<CharacterAnimationProfile>(profilePath);
            EditorUtility.CopySerialized(Load<CharacterAnimationProfile>(sourceProfile), profile);
            profile.name = "CAP_Player_" + style;
            profile.SetPlayerLocomotion(true);
            profile.SetMaximumGaitSpeed(Speed("Sprint", "F"));
            EditorUtility.SetDirty(profile);

            var controller = Load<AnimatorController>(controllerPath);
            if (!controller.parameters.Any(p => p.name == CharacterModelAnimator.GaitRateParameter))
                controller.AddParameter(new AnimatorControllerParameter
                {
                    name = CharacterModelAnimator.GaitRateParameter,
                    type = AnimatorControllerParameterType.Float,
                    defaultFloat = 1f,
                });
            var layers = controller.layers;
            layers[CharacterModelAnimator.ActionLayer].avatarMask = Load<AvatarMask>(MaskPath);
            layers[CharacterModelAnimator.ActionLayer].defaultWeight = 1f;
            layers[CharacterModelAnimator.ActionLayer].blendingMode = AnimatorLayerBlendingMode.Override;
            controller.layers = layers;
            AnimatorStateMachine machine = layers[0].stateMachine;
            foreach (string name in new[] { CharacterModelAnimator.LocomotionState, CharacterModelAnimator.CombatLocomotionState })
            {
                AnimatorState state = State(machine, name);
                var old = state.motion as BlendTree;
                AnimationClip idle = old != null ? old.children[0].motion as AnimationClip : null;
                if (idle == null) throw new InvalidOperationException("Missing idle in " + name);
                ReplaceMotion(state, Directional(controller, name, idle), controller);
                state.speedParameter = CharacterModelAnimator.GaitRateParameter;
                state.speedParameterActive = true;
            }
            var jump = Tree(controller, PlayerAirAnimation.Jump, BlendTreeType.Simple1D);
            jump.blendParameter = CharacterModelAnimator.SpeedParameter;
            jump.useAutomaticThresholds = false;
            jump.AddChild(Clip(Source + "InAir/A_Jump_Idle_Masc.fbx"), 0f);
            jump.AddChild(Clip(Source + "InAir/A_Jump_Running_Masc.fbx"), Speed("Run", "F"));
            jump.AddChild(Clip(Source + "InAir/A_Jump_Sprinting_Masc.fbx"), Speed("Sprint", "F"));
            ReplaceMotion(State(machine, PlayerAirAnimation.Jump), jump, controller);
            State(machine, PlayerAirAnimation.Fall).motion = Clip(Source + "InAir/A_InAir_FallShort_Masc.fbx");
            ReplaceMotion(State(machine, PlayerAirAnimation.Land), Directional(controller, PlayerAirAnimation.Land,
                Clip(Source + "InAir/A_Land_IdleSoft_Masc.fbx")), controller);
            EditorUtility.SetDirty(controller);
        }

        static BlendTree Directional(AnimatorController controller, string name, AnimationClip idle)
        {
            var tree = Tree(controller, name, BlendTreeType.FreeformDirectional2D);
            tree.blendParameter = CharacterModelAnimator.MoveXParameter;
            tree.blendParameterY = CharacterModelAnimator.MoveZParameter;
            tree.AddChild(idle, Vector2.zero);
            var directions = new (string code, Vector2 direction)[]
            {
                ("F", Vector2.up), ("FwdStrafeFR", new Vector2(1f, 1f).normalized),
                ("FwdStrafeR", Vector2.right), ("BckStrafeBR", new Vector2(1f, -1f).normalized),
                ("BckStrafeB", Vector2.down), ("BckStrafeBL", new Vector2(-1f, -1f).normalized),
                ("FwdStrafeL", Vector2.left), ("FwdStrafeFL", new Vector2(-1f, 1f).normalized),
            };
            float sprintSpeed = Speed("Sprint", "F");
            foreach (var (code, direction) in directions)
            {
                foreach (string gait in new[] { "Walk", "Run" })
                    tree.AddChild(Clip(Path(gait, code)), direction * Speed(gait, code));
                // The pack only has a forward sprint. Keep side/back foot placement with faster directional runs.
                bool forward = code == "F";
                tree.AddChild(Clip(Path(forward ? "Sprint" : "Run", code)), direction * sprintSpeed);
                if (!forward)
                {
                    ChildMotion[] children = tree.children;
                    children[children.Length - 1].timeScale = sprintSpeed / Speed("Run", code);
                    tree.children = children;
                }
            }
            return tree;
        }

        static BlendTree Tree(AnimatorController controller, string name, BlendTreeType type)
        {
            var tree = new BlendTree { name = name, blendType = type, hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(tree, controller);
            return tree;
        }

        static void ReplaceMotion(AnimatorState state, Motion motion, AnimatorController controller)
        {
            Motion old = state.motion;
            state.motion = motion;
            if (old is BlendTree && AssetDatabase.GetAssetPath(old) == AssetDatabase.GetAssetPath(controller))
                UnityEngine.Object.DestroyImmediate(old, true);
        }

        static AnimatorState State(AnimatorStateMachine machine, string name) =>
            machine.states.FirstOrDefault(s => s.state.name == name).state ?? machine.AddState(name);

        static string Path(string gait, string code, bool root = false) => Source + "Locomotion/" + gait + "/A_"
            + gait + "_" + code + (root ? "_RootMotion" : "") + "_Masc.fbx";

        static float Speed(string gait, string code)
        {
            float speed = Clip(Path(gait, code, true)).averageSpeed.magnitude;
            if (speed <= 0f) throw new InvalidOperationException("Missing root speed: " + Path(gait, code, true));
            return speed;
        }

        static AnimationClip Clip(string path)
        {
            AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).ToArray();
            // One left-strafe FBX in the source pack names its only subclip as the right-strafe clip.
            return clips.FirstOrDefault(c => c.name == System.IO.Path.GetFileNameWithoutExtension(path))
                ?? (clips.Length == 1 ? clips[0] : null)
                ?? throw new InvalidOperationException("Missing animation: " + path);
        }

        static void CopyOnce(string source, string destination)
        {
            if (AssetDatabase.LoadMainAssetAtPath(destination) == null && !AssetDatabase.CopyAsset(source, destination))
                throw new InvalidOperationException("Cannot copy " + source + " to " + destination);
        }

        static T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path)
            ?? throw new InvalidOperationException("Missing asset: " + path);
    }
}
