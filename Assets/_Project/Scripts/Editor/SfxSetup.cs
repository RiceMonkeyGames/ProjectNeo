using System;
using System.Collections.Generic;
using ProjectNeo.Audio;
using UnityEditor;
using UnityEngine;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// AUDIO-02 효과음 에셋을 만든다. 효과음 종류(<see cref="SfxCue"/>)마다 소리 정의(AudioCueDefinition)를 하나씩 만들고
    /// Resources의 효과음 묶음(SfxCueSet)에 잇는다. 클립은 Assets/ThirdParty/Audio의 CC0 파일(Kenney, OpenGameArt)을 쓴다.
    /// 이미 있는 정의는 값을 그대로 두고, 클립이 비어 있을 때만 채운다. 그래서 플레이하며 고친 값은 다시 실행해도 남는다.
    /// 클립 파일이 없으면(서브모듈을 받지 않은 경우) 칸을 비워 두며, 그 소리는 나지 않는다.
    /// 뿔피리·북·함성은 아직 CC0 파일을 찾지 못해(Q-83) 분대 지시·사기 소리는 효과음 클립으로 임시로 채운다.
    /// </summary>
    public static class SfxSetup
    {
        public const string AudioRoot = "Assets/ThirdParty/Audio";
        public const string CueFolder = "Assets/_Project/Audio/Cues";
        public const string ResourceFolder = "Assets/_Project/Resources/Audio";
        public const string CueSetPath = ResourceFolder + "/SfxCueSet.asset";

        const string Rpg = AudioRoot + "/Kenney/RpgAudio/";
        const string Impact = AudioRoot + "/Kenney/ImpactSounds/";
        const string Interface = AudioRoot + "/Kenney/InterfaceSounds/";
        const string Ui = AudioRoot + "/Kenney/UiAudio/";
        const string Sea = AudioRoot + "/OpenGameArt/BattleAtSea/";

        // 3D 거리(m): 근접 유닛 소리, 성 구조물, 대포.
        const float NearMax = 45f;
        const float CastleMax = 120f;
        const float CannonMax = 250f;

        public sealed class Spec
        {
            public SfxCue Cue;
            public string[] Clips;
            public AudioBus Bus = AudioBus.Sfx;
            public float Volume = 0.8f;
            public float VolumeJitter = 0.1f;
            public float Pitch = 1f;
            public float PitchJitter = 0.08f;
            public float Spatial = 1f;
            public float MinDistance = 2f;
            public float MaxDistance = NearMax;
            public int Priority = AudioCueDefinition.DefaultPriority;
            public float Cooldown;
            public int MaxVoices;
        }

        static string[] Files(string folder, params string[] names)
        {
            var paths = new string[names.Length];
            for (int i = 0; i < names.Length; i++) paths[i] = folder + names[i] + ".ogg";
            return paths;
        }

        // Kenney Impact Sounds는 한 종류에 _000~_004 다섯 개다.
        static string[] Group(string name)
        {
            var paths = new string[5];
            for (int i = 0; i < 5; i++) paths[i] = $"{Impact}{name}_{i:000}.ogg";
            return paths;
        }

        static Spec World(SfxCue cue, string[] clips, int priority, float cooldown, int maxVoices, float maxDistance = NearMax,
            float pitch = 1f, float volume = 0.8f) => new Spec
        {
            Cue = cue, Clips = clips, Priority = priority, Cooldown = cooldown, MaxVoices = maxVoices,
            MaxDistance = maxDistance, Pitch = pitch, Volume = volume,
        };

        static Spec Screen(SfxCue cue, string[] clips, AudioBus bus, int priority, float cooldown, int maxVoices,
            float pitch = 1f, float volume = 0.7f) => new Spec
        {
            Cue = cue, Clips = clips, Bus = bus, Spatial = 0f, Priority = priority, Cooldown = cooldown, MaxVoices = maxVoices,
            Pitch = pitch, Volume = volume, PitchJitter = 0.03f, VolumeJitter = 0.05f,
        };

        /// <summary>시작 값. 대규모 전투에서 끊김이 없도록 자주 나는 소리는 대기 시간과 동시 재생 상한을 둔다.</summary>
        public static readonly Spec[] Specs =
        {
            // 전투
            World(SfxCue.MeleeSwing, Files(Rpg, "knifeSlice", "knifeSlice2"), 90, 0.04f, 6, volume: 0.6f),
            World(SfxCue.HitFlesh, Group("impactPunch_medium"), 120, 0.03f, 8),
            World(SfxCue.Block, Group("impactMetal_heavy"), 170, 0.05f, 4),
            World(SfxCue.SwingBounce, Group("impactPlate_light"), 110, 0.05f, 3),
            World(SfxCue.UnitDeath, Group("impactSoft_heavy"), 130, 0.05f, 6),
            Screen(SfxCue.PlayerHurt, Group("impactPunch_heavy"), AudioBus.Sfx, 210, 0.2f, 1, volume: 0.8f),
            Screen(SfxCue.LowHealthWarning, Files(Interface, "error_008"), AudioBus.Ui, 230, 1f, 1),
            World(SfxCue.Stagger, Group("impactGeneric_light"), 100, 0.05f, 4),
            World(SfxCue.BowDraw, Files(Rpg, "creak1", "creak2", "creak3"), 80, 0.05f, 4, volume: 0.5f),
            World(SfxCue.BowRelease, Files(Interface, "pluck_001", "pluck_002"), 100, 0.03f, 6),
            World(SfxCue.ArrowStick, Group("impactWood_light"), 70, 0.03f, 6, volume: 0.6f),
            World(SfxCue.SkillCast, Files(Interface, "maximize_004", "maximize_006"), 180, 0.1f, 3),
            World(SfxCue.SkillImpact, Group("impactGlass_heavy"), 170, 0.1f, 3),
            World(SfxCue.PotionDrink, Files(Interface, "glass_001", "glass_002", "glass_003"), 190, 0.2f, 1),

            // 공성·성
            World(SfxCue.CannonReady, Files(Rpg, "metalLatch", "metalClick"), 150, 0.2f, 4, CastleMax),
            World(SfxCue.CannonFire, Files(Sea, "cannon_fire"), 240, 0.05f, 4, CannonMax, volume: 1f),
            World(SfxCue.ShellExplosion, Files(Sea, "cannon_hit", "cannon_hit_wall_no_splash"), 230, 0.05f, 4, CannonMax, volume: 1f),
            World(SfxCue.LadderRaise, Files(Rpg, "doorOpen_1", "doorOpen_2"), 140, 0.2f, 3, CastleMax),
            World(SfxCue.LadderSettle, Group("impactPlank_medium"), 150, 0.2f, 3, CastleMax),
            World(SfxCue.LadderTopple, Group("impactWood_heavy"), 170, 0.2f, 3, CastleMax, pitch: 0.85f),
            World(SfxCue.ClimberDislodged, Group("impactSoft_heavy"), 160, 0.2f, 3, CastleMax, pitch: 0.9f),
            World(SfxCue.WallHit, Group("impactMining"), 120, 0.1f, 4, CastleMax),
            World(SfxCue.GateHit, Group("impactWood_heavy"), 140, 0.1f, 4, CastleMax),
            World(SfxCue.WallCollapse, Files(Sea, "cannon_hit_wall_no_splash"), 220, 0.1f, 3, CannonMax, pitch: 0.75f, volume: 1f),
            World(SfxCue.GateBreak, Group("impactWood_heavy"), 230, 0.1f, 2, CannonMax, pitch: 0.7f, volume: 1f),
            World(SfxCue.GateOpen, Files(Rpg, "doorOpen_1", "doorOpen_2"), 150, 0.2f, 2, CastleMax, pitch: 0.8f),
            World(SfxCue.GateClose, Files(Rpg, "doorClose_1", "doorClose_2", "doorClose_3", "doorClose_4"), 150, 0.2f, 2, CastleMax, pitch: 0.8f),
            World(SfxCue.BuildPlace, Group("impactWood_medium"), 150, 0.05f, 3, CastleMax),
            World(SfxCue.BuildDemolish, Group("impactPlank_medium"), 150, 0.05f, 3, CastleMax, pitch: 0.8f),
            World(SfxCue.GateRepair, Files(Rpg, "chop"), 150, 0.2f, 2, CastleMax),

            // 분대·사기: 뿔피리·북을 찾을 때까지 종소리(chime)로 임시로 채운다(Q-83).
            Screen(SfxCue.SquadSelect, Files(Interface, "select_002"), AudioBus.Ui, 160, 0.05f, 1),
            Screen(SfxCue.OrderMove, Files(Interface, "confirmation_001"), AudioBus.Ui, 180, 0.1f, 1),
            Screen(SfxCue.OrderAttack, Files(Interface, "confirmation_003"), AudioBus.Ui, 180, 0.1f, 1),
            Screen(SfxCue.OrderHold, Files(Interface, "back_002"), AudioBus.Ui, 180, 0.1f, 1),
            Screen(SfxCue.FormationCycle, Files(Interface, "switch_002"), AudioBus.Ui, 160, 0.05f, 1),
            Screen(SfxCue.MoraleAwaken, Group("impactBell_heavy"), AudioBus.Sfx, 220, 0.5f, 1, pitch: 1.1f),
            Screen(SfxCue.MoraleCollapse, Group("impactBell_heavy"), AudioBus.Sfx, 220, 0.5f, 1, pitch: 0.7f),
            Screen(SfxCue.MoraleRout, Group("impactBell_heavy"), AudioBus.Sfx, 220, 0.5f, 1, pitch: 0.55f),

            // 화면·준비
            Screen(SfxCue.UiHover, Files(Ui, "rollover2"), AudioBus.Ui, 60, 0.05f, 2, volume: 0.4f),
            Screen(SfxCue.UiClick, Files(Ui, "click1"), AudioBus.Ui, 120, 0.03f, 2),
            Screen(SfxCue.PopupOpen, Files(Interface, "open_001"), AudioBus.Ui, 130, 0.1f, 1),
            Screen(SfxCue.PopupClose, Files(Interface, "close_001"), AudioBus.Ui, 130, 0.1f, 1),
            Screen(SfxCue.GoldEarn, Files(Rpg, "handleCoins"), AudioBus.Ui, 140, 0.1f, 2, pitch: 1.1f),
            Screen(SfxCue.GoldSpend, Files(Rpg, "handleCoins2"), AudioBus.Ui, 140, 0.1f, 2, pitch: 0.9f),
            Screen(SfxCue.FacilityUpgrade, Group("impactPlate_heavy"), AudioBus.Ui, 150, 0.2f, 1),
            Screen(SfxCue.PerkActivate, Files(Interface, "maximize_001"), AudioBus.Ui, 150, 0.1f, 1),
            Screen(SfxCue.PrepClockTick, Files(Interface, "tick_001", "tick_002", "tick_004"), AudioBus.Ui, 100, 0.1f, 1),
            Screen(SfxCue.PrepWait, Files(Interface, "bong_001"), AudioBus.Ui, 140, 0.3f, 1),
        };

        [MenuItem("ProjectNeo/Setup/Sound Effects (AUDIO-02)")]
        public static string Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode first.");

            EnsureFolder(CueFolder);
            EnsureFolder(ResourceFolder);

            var created = new List<string>();
            var missing = new List<string>();
            int filledClips = 0;
            var cues = new Dictionary<SfxCue, AudioCueDefinition>();
            foreach (Spec spec in Specs)
            {
                AudioClip[] clips = LoadClips(spec, missing);
                string path = $"{CueFolder}/Sfx_{spec.Cue}.asset";
                var cue = AssetDatabase.LoadAssetAtPath<AudioCueDefinition>(path);
                if (cue == null)
                {
                    cue = AudioCueDefinition.Create(clips, spec.Bus, spec.Volume, spec.VolumeJitter, spec.Pitch, spec.PitchJitter,
                        spec.Spatial, spec.MinDistance, spec.MaxDistance, spec.Priority, spec.Cooldown, spec.MaxVoices);
                    AssetDatabase.CreateAsset(cue, path);
                    created.Add(path);
                }
                else if (!cue.HasClips && clips.Length > 0)
                {
                    var serialized = new SerializedObject(cue);
                    SerializedProperty list = serialized.FindProperty("clips");
                    list.arraySize = clips.Length;
                    for (int i = 0; i < clips.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(cue);
                    filledClips++;
                }
                cues[spec.Cue] = cue;
            }

            var set = AssetDatabase.LoadAssetAtPath<SfxCueSet>(CueSetPath);
            if (set == null)
            {
                set = SfxCueSet.Create();
                AssetDatabase.CreateAsset(set, CueSetPath);
                created.Add(CueSetPath);
            }
            int added = FillEntries(set, cues);
            AssetDatabase.SaveAssets();

            string report = $"created={created.Count} filledClips={filledClips} addedEntries={added} missingClips={missing.Count}"
                + (missing.Count > 0 ? " (" + string.Join(", ", missing) + ")" : string.Empty);
            Debug.Log("SfxSetup: " + report);
            return report;
        }

        static AudioClip[] LoadClips(Spec spec, List<string> missing)
        {
            var clips = new List<AudioClip>();
            foreach (string path in spec.Clips)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) clips.Add(clip);
                else missing.Add(path);
            }
            return clips.ToArray();
        }

        // 묶음에 없는 종류만 더한다. 이미 이어 둔 정의는 바꾸지 않는다.
        static int FillEntries(SfxCueSet set, Dictionary<SfxCue, AudioCueDefinition> cues)
        {
            var serialized = new SerializedObject(set);
            SerializedProperty entries = serialized.FindProperty("entries");
            var present = new HashSet<int>();
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("definition").objectReferenceValue != null)
                    present.Add(entry.FindPropertyRelative("cue").intValue);
            }
            int added = 0;
            foreach (KeyValuePair<SfxCue, AudioCueDefinition> pair in cues)
            {
                if (present.Contains((int)pair.Key)) continue;
                int index = entries.arraySize;
                entries.arraySize = index + 1;
                SerializedProperty entry = entries.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("cue").intValue = (int)pair.Key;
                entry.FindPropertyRelative("definition").objectReferenceValue = pair.Value;
                added++;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);
            return added;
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
