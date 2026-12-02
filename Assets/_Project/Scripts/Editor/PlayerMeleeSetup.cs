using System;
using System.Linq;
using ProjectNeo.Combat;
using ProjectNeo.Economy;
using ProjectNeo.Run;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// Player directional melee data (COMBAT-23): creates the settings and the sword swing values, links them on RunStart and the
    /// sword items, and lets the player melee controller pause and speed attack states through ActionSpeed.
    /// Existing assets keep their values. Scene files are not touched.
    /// </summary>
    public static class PlayerMeleeSetup
    {
        public const string SettingsPath = "Assets/_Project/Data/GameFlow/PlayerMelee.asset";
        public const string SwordSwingPath = "Assets/_Project/Data/GameFlow/MeleeSwing_Sword.asset";
        const string RunStartPath = "Assets/_Project/Data/GameFlow/Build/RunStart.asset";
        static readonly string[] SwordPaths =
        {
            "Assets/_Project/Data/GameFlow/Rewards/item_iron_sword.asset",
            "Assets/_Project/Data/GameFlow/Rewards/item_steel_sword.asset",
        };

        // Thrust (COMBAT-23): the Kevin 1H attacks have no stab, so the full Synty sword heavy stab is added as one more attack state.
        // Its WindUp sub-clip ends at 0.87 s and the Hit sub-clip lasts 0.20 s, so the blade lands about 0.95 s in.
        const string ThrustClipPath = "Assets/ThirdParty/Synty/AnimationSwordCombat/Animations/Polygon/Attack/HeavyStab01/A_Attack_HeavyStab01_Sword.fbx";
        const string ThrustClipName = "A_Attack_HeavyStab01_Sword";
        const float ThrustContactSeconds = 0.95f;

        [MenuItem("ProjectNeo/Setup/Create Player Melee (COMBAT-23)")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before creating the player melee.");
            var swing = AssetDatabase.LoadAssetAtPath<MeleeSwingProfile>(SwordSwingPath);
            if (swing == null)
            {
                swing = MeleeSwingProfile.Create();
                AssetDatabase.CreateAsset(swing, SwordSwingPath);
            }
            var settings = AssetDatabase.LoadAssetAtPath<PlayerMeleeSettings>(SettingsPath);
            if (settings == null)
            {
                settings = PlayerMeleeSettings.Create(swing);
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            var config = AssetDatabase.LoadAssetAtPath<RunConfig>(RunStartPath)
                ?? throw new InvalidOperationException("Asset missing: " + RunStartPath);
            Link(config, "playerMelee", settings);
            foreach (string path in SwordPaths)
            {
                var sword = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path)
                    ?? throw new InvalidOperationException("Asset missing: " + path);
                var data = new SerializedObject(sword);
                if (data.FindProperty("meleeSwing").objectReferenceValue != null) continue;
                Link(sword, "meleeSwing", swing);
            }
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerAnimationSetup.MeleeController)
                ?? throw new InvalidOperationException("Run Improve Player Animations (ART-14) first.");
            AddThrust(controller, AssetDatabase.LoadAssetAtPath<CharacterAnimationProfile>(PlayerAnimationSetup.MeleeProfile)
                ?? throw new InvalidOperationException("Asset missing: " + PlayerAnimationSetup.MeleeProfile), settings.Clip(MeleeDirection.Thrust));
            SpeedAttackStates(controller);
            AssetDatabase.SaveAssets();
        }

        static void Link(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            var data = new SerializedObject(target);
            data.FindProperty(property).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        static void AddThrust(AnimatorController controller, CharacterAnimationProfile profile, int index)
        {
            AnimatorStateMachine action = controller.layers[CharacterModelAnimator.ActionLayer].stateMachine;
            string name = CharacterModelAnimator.AttackState(index);
            if (action.states.Any(s => s.state.name == name)) return;
            if (profile.MeleeCount != index)
                throw new InvalidOperationException("Thrust state " + name + " must follow the " + profile.MeleeCount + " existing attack states.");
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(ThrustClipPath).OfType<AnimationClip>().FirstOrDefault(c => c.name == ThrustClipName)
                ?? throw new InvalidOperationException("Thrust clip missing: " + ThrustClipPath);
            action.AddState(name).motion = clip;
            var data = new SerializedObject(profile);
            Append(data.FindProperty("meleeContactSeconds"), ThrustContactSeconds);
            Append(data.FindProperty("meleeClipSeconds"), clip.length);
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(profile);
            EditorUtility.SetDirty(controller);
        }

        static void Append(SerializedProperty array, float value)
        {
            int n = array.arraySize;
            array.InsertArrayElementAtIndex(n);
            array.GetArrayElementAtIndex(n).floatValue = value;
        }

        // The ready pose freezes the attack state (ActionSpeed 0) and the release plays it at the weapon's swing or thrust speed.
        static void SpeedAttackStates(AnimatorController controller)
        {
            if (!controller.parameters.Any(p => p.name == CharacterModelAnimator.ActionSpeedParameter))
                controller.AddParameter(new AnimatorControllerParameter
                {
                    name = CharacterModelAnimator.ActionSpeedParameter,
                    type = AnimatorControllerParameterType.Float,
                    defaultFloat = 1f,
                });
            AnimatorStateMachine action = controller.layers[CharacterModelAnimator.ActionLayer].stateMachine;
            int count = 0;
            foreach (ChildAnimatorState child in action.states)
            {
                if (!child.state.name.StartsWith("Attack", StringComparison.Ordinal)) continue;
                child.state.speedParameter = CharacterModelAnimator.ActionSpeedParameter;
                child.state.speedParameterActive = true;
                count++;
            }
            if (count < 6) throw new InvalidOperationException("Player melee controller needs at least 6 attack states, found " + count);
            EditorUtility.SetDirty(controller);
        }
    }
}
