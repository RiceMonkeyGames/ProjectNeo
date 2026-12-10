using System;
using System.Linq;
using ProjectNeo.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// ART-11: 지상 유닛·플레이어 애니메이터 컨트롤러에 사다리 오르기 블렌드(Climb)를 더하고, 유닛 컨트롤러에는 낙하 자세(Fall)를 더한다.
    /// 클립은 ExplosiveLLC Crafting 팩의 오르기·내리기 반복과 매달림 클립을 원본 그대로 쓴다(Assets/ThirdParty는 바꾸지 않는다).
    /// 이미 있는 상태는 클립만 다시 맞추므로 여러 번 실행해도 같은 결과다. <see cref="CharacterModelSetup.Apply"/>와
    /// <see cref="PlayerAnimationSetup.Apply"/>가 컨트롤러를 다시 만든 뒤에도 이 메뉴를 부른다.
    /// </summary>
    public static class LadderClimbAnimationSetup
    {
        const string Folder = CharacterModelSetup.AnimationFolder;
        const string Crafting = "Assets/ThirdParty/ExplosiveLLC/Crafting Mecanim Animation Pack/Animations/Crafter@";
        // 발끝 거리를 잴 기준 모델(아군 근접병). 사람 비율로 나눠 저장하므로 다른 모델에도 쓸 수 있다.
        const string MeasureModel = "Assets/ThirdParty/PolygonFantasyKingdom/Prefabs/Characters/SM_Chr_Soldier_Male_01.prefab";
        const string FallClip ="Assets/ThirdParty/Synty/AnimationBaseLocomotion/Animations/Polygon/Masculine/InAir/A_InAir_FallShort_Masc.fbx";

        [MenuItem("ProjectNeo/Setup/Ladder Climb Animation (ART-11)")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before updating ladder climb animations.");
            foreach (string style in new[] { "Melee", "Bow" })
            {
                ApplyTo(Folder + "/AC_Unit_Ground_Masc_" + style + ".controller", Folder + "/CAP_Unit_Ground_Masc_" + style + ".asset", unitFall: true);
                // 플레이어 묶음은 자체 공중 동작(점프·낙하·착지)을 쓴다. 아직 만들어지지 않았으면 건너뛴다.
                ApplyTo(Folder + "/AC_Player_" + style + ".controller", Folder + "/CAP_Player_" + style + ".asset", unitFall: false);
            }
            AssetDatabase.SaveAssets();
        }

        static void ApplyTo(string controllerPath, string profilePath, bool unitFall)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            var profile = AssetDatabase.LoadAssetAtPath<CharacterAnimationProfile>(profilePath);
            if (controller == null || profile == null) return;
            AddFloat(controller, CharacterModelAnimator.ClimbDirectionParameter, 0f);
            AddFloat(controller, CharacterModelAnimator.ClimbRateParameter, 1f);

            AnimationClip up = Clip(Crafting + "Climb-Up-Loop.FBX");
            AnimationClip down = Clip(Crafting + "Climb-Down-Loop.FBX");
            AnimationClip hang = Clip(Crafting + "Climb-Idle.FBX");
            var tree = new BlendTree
            {
                name = CharacterModelAnimator.ClimbState,
                blendType = BlendTreeType.Simple1D,
                blendParameter = CharacterModelAnimator.ClimbDirectionParameter,
                useAutomaticThresholds = false,
                hideFlags = HideFlags.HideInHierarchy,
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(down, -1f);
            tree.AddChild(hang, 0f);
            tree.AddChild(up, 1f);

            AnimatorStateMachine machine = controller.layers[CharacterModelAnimator.BaseLayer].stateMachine;
            AnimatorState climb = State(machine, CharacterModelAnimator.ClimbState);
            ReplaceMotion(climb, tree, controller);
            climb.speedParameter = CharacterModelAnimator.ClimbRateParameter;
            climb.speedParameterActive = true;
            if (unitFall) State(machine, CharacterModelAnimator.FallState).motion = Clip(FallClip);

            // 루트 모션을 끈 채 재생하므로, 클립이 원래 오르내리는 속도에 맞춰 재생 배율을 정한다.
            profile.SetClimbMotion(up.averageSpeed.y, -down.averageSpeed.y, MeasureToeReach(up));
            if (!profile.HasClimbMotion) throw new InvalidOperationException("Ladder climb clips have no vertical speed.");
            if (unitFall) profile.SetFallPose(true);
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(profile);
        }

        /// <summary>
        /// 오르기 클립 한 바퀴 동안 두 발끝이 몸 기준점(루트) 앞으로 나간 평균 거리를 사람 비율 1 기준으로 잰다.
        /// 클립은 몸 앞의 수직 사다리를 디디므로, 런타임은 모델을 이만큼 사다리 바깥으로 물려 몸이 사다리를 뚫지 않게 한다.
        /// </summary>
        static float MeasureToeReach(AnimationClip clip)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MeasureModel), scene);
                var animator = instance.GetComponent<Animator>();
                Transform left = animator.GetBoneTransform(HumanBodyBones.LeftToes);
                Transform right = animator.GetBoneTransform(HumanBodyBones.RightToes);
                if (left == null || right == null || animator.humanScale <= 0f) throw new InvalidOperationException("Measure model has no toes.");
                const int Samples = 20;
                float sum = 0f;
                for (int i = 0; i < Samples; i++)
                {
                    clip.SampleAnimation(instance, clip.length * i / Samples);
                    sum += instance.transform.InverseTransformPoint(left.position).z + instance.transform.InverseTransformPoint(right.position).z;
                }
                return sum / (2f * Samples) / animator.humanScale;
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
        }

        static void AddFloat(AnimatorController controller, string name, float value)
        {
            if (controller.parameters.Any(p => p.name == name)) return;
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = name,
                type = AnimatorControllerParameterType.Float,
                defaultFloat = value,
            });
        }

        static AnimatorState State(AnimatorStateMachine machine, string name) =>
            machine.states.FirstOrDefault(s => s.state.name == name).state ?? machine.AddState(name);

        static void ReplaceMotion(AnimatorState state, Motion motion, AnimatorController controller)
        {
            Motion old = state.motion;
            state.motion = motion;
            if (old is BlendTree && AssetDatabase.GetAssetPath(old) == AssetDatabase.GetAssetPath(controller))
                UnityEngine.Object.DestroyImmediate(old, true);
        }

        static AnimationClip Clip(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview", StringComparison.Ordinal))
            ?? throw new InvalidOperationException("Missing animation " + path + " (init the ThirdParty submodule).");
    }
}
