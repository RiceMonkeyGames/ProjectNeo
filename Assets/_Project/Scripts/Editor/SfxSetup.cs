using System;
using System.Collections.Generic;
using ProjectNeo.Audio;
using UnityEditor;
using UnityEngine;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// AUDIO-02 효과음 에셋을 만든다. 효과음 종류(<see cref="SfxCue"/>)마다 소리 정의(AudioCueDefinition)를 하나씩 만들고
    /// Resources의 효과음 묶음(SfxCueSet)에 잇는다. 클립은 Assets/ThirdParty/Audio에서 가져온다. AUDIO-04부터 전투·UI·분대 소리는
    /// 구매한 Book of the Dead 전투 소리와 다크 판타지 UI 팩을 쓰고, 공성(대포·사다리·성벽)과 시계 틱은 CC0 파일(Kenney, OpenGameArt)을 유지한다.
    /// 기본 메뉴는 이미 있는 정의의 값을 그대로 두고 클립이 비어 있을 때만 채운다. 덮어쓰기 메뉴는 시작 값으로 모두 바꾼다.
    /// 클립 파일이 없으면(서브모듈을 받지 않은 경우) 칸을 비워 두며, 그 소리는 나지 않는다.
    /// 뿔피리·북·함성은 아직 없어(Q-83) 분대 지시·사기 소리는 UI 소리로 채운다.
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

        // AUDIO-04: 구매한 팩. 전투는 Book of the Dead 전투 소리 묶음, 화면·분대는 다크 판타지 UI 팩.
        const string Battle = AudioRoot + "/Book of the Dead - URP/New Content/Audio/Battle Sound Library/";
        const string Raw = Battle + "Battle/";
        const string Mixed = Battle + "_Combined Clips (Battle)/";
        const string Magic = Battle + "Magic (Mono)/";
        const string DarkUi = AudioRoot + "/User Interface Dark Fantasy/AUDIO/";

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

        // 번호가 붙은 wav 묶음: prefix + first ~ prefix + (first+count-1) + suffix + ".wav".
        static string[] Numbered(string folder, string prefix, int first, int count, string suffix = "")
        {
            var paths = new string[count];
            for (int i = 0; i < count; i++) paths[i] = $"{folder}{prefix}{first + i}{suffix}.wav";
            return paths;
        }

        // 다크 판타지 UI 팩은 한 묶음에 _001~ 서너 개다.
        static string[] UiSet(string folder, string name, int count)
        {
            var paths = new string[count];
            for (int i = 0; i < count; i++) paths[i] = $"{DarkUi}{folder}/SFXUI_{name}_{i + 1:000}.wav";
            return paths;
        }

        static string[] Join(params string[][] groups)
        {
            var paths = new List<string>();
            foreach (string[] group in groups) paths.AddRange(group);
            return paths.ToArray();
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
            // 전투 (AUDIO-04: Book of the Dead 전투 소리로 교체)
            // 휘두르기: 칼로 베는 소리의 칼날 층(사용자가 들어보고 고름). 스킬 시전은 Miss_Hit 유지.
            World(SfxCue.MeleeSwing, Numbered(Raw + "Sword/Sword_On_Flesh/Sword/", "Sword_On_Flesh_Sword_", 1, 5), 90, 0.04f, 6, volume: 0.6f),
            World(SfxCue.HitFlesh, Numbered(Mixed + "Sword/OnFlesh/", "SwordOnFlesh_", 0, 8), 120, 0.03f, 8),
            World(SfxCue.Block, Numbered(Mixed + "Sword/OnMetal/", "SwordOnMetal_", 0, 6), 170, 0.05f, 4),
            World(SfxCue.SwingBounce, Numbered(Mixed + "Shield/Impacts/", "Impact_", 0, 5), 110, 0.05f, 3),
            World(SfxCue.UnitDeath, Numbered(Mixed + "Club/OnFlesh/", "ClubOnFlesh_", 0, 6), 130, 0.05f, 6, pitch: 0.85f),
            Screen(SfxCue.PlayerHurt, Numbered(Mixed + "Axe/OnFlesh/", "AxeOnFlesh_", 0, 6), AudioBus.Sfx, 210, 0.2f, 1, volume: 0.8f),
            Screen(SfxCue.LowHealthWarning, UiSet("NOTIFICATION", "NotificationNegative", 4), AudioBus.Ui, 230, 1f, 1),
            World(SfxCue.Stagger, Numbered(Mixed + "Shield/OnFlesh/", "ShieldOnFlesh_", 0, 5), 100, 0.05f, 4),
            World(SfxCue.BowDraw, Numbered(Raw + "Bow & Arrow/Arrow Pulled Back/", "Arrow_Pulled_Back_", 1, 5), 80, 0.05f, 4, volume: 0.5f),
            World(SfxCue.BowRelease, Numbered(Raw + "Bow & Arrow/Arrow Shot/", "Arrow_Shot_", 1, 5), 100, 0.03f, 6),
            World(SfxCue.ArrowStick, Join(Numbered(Mixed + "Arrow/OnWood/", "ArrowOnWood_", 0, 4),
                Numbered(Mixed + "Arrow/OnFlesh/", "ArrowOnFlesh_", 0, 4)), 70, 0.03f, 6, volume: 0.6f),
            // 지원 스킬(치유·함성·결집·발 묶기)은 마법 소리, 물리 스킬(회오리 베기·방패 강타)은 무기 소리를 쓴다(AUDIO-04).
            World(SfxCue.SkillCast, Numbered(Magic + "Generic/Buff/", "Generic_Buff_", 1, 5, "_M"), 180, 0.1f, 3),
            World(SfxCue.SkillImpact, Numbered(Magic + "HolyLight/Hit/", "HolyLight_Hit_", 1, 3, "_M"), 170, 0.1f, 3),
            World(SfxCue.SkillStrikeCast, Numbered(Raw + "Miss/", "Miss_Hit_", 1, 5), 180, 0.1f, 3, pitch: 0.85f, volume: 0.9f),
            World(SfxCue.SkillStrikeImpact, Numbered(Mixed + "Sword/OnFlesh/", "SwordOnFlesh_", 20, 6), 170, 0.1f, 3, volume: 1f),
            // 방패 강타: 금속·살 층을 뺀 둔탁한 충격 층만 쓰고 피치를 낮춘다.
            World(SfxCue.SkillBashImpact, Numbered(Raw + "Shield/Impact/", "Shield_On_Flesh_Impact_", 1, 5), 170, 0.1f, 3, pitch: 0.8f, volume: 1f),
            World(SfxCue.PotionDrink, Join(UiSet("EQUIP", "Inventory_EquipPotion_Set01", 3),
                UiSet("EQUIP", "Inventory_EquipPotion_Set02", 3)), 190, 0.2f, 1),

            // 공성·성
            World(SfxCue.CannonReady, Files(Rpg, "metalLatch", "metalClick"), 150, 0.2f, 4, CastleMax),
            World(SfxCue.CannonFire, Files(Sea, "cannon_fire"), 240, 0.05f, 4, CannonMax, volume: 1f),
            World(SfxCue.ShellExplosion, Files(Sea, "cannon_hit", "cannon_hit_wall_no_splash"), 230, 0.05f, 4, CannonMax, volume: 1f),
            World(SfxCue.LadderRaise, Files(Rpg, "doorOpen_1", "doorOpen_2"), 140, 0.2f, 3, CastleMax),
            World(SfxCue.LadderSettle, Group("impactPlank_medium"), 150, 0.2f, 3, CastleMax),
            World(SfxCue.LadderTopple, Group("impactWood_heavy"), 170, 0.2f, 3, CastleMax, pitch: 0.85f),
            World(SfxCue.ClimberDislodged, Numbered(Mixed + "Club/OnFlesh/", "ClubOnFlesh_", 6, 5), 160, 0.2f, 3, CastleMax, pitch: 0.9f),
            World(SfxCue.WallHit, Group("impactMining"), 120, 0.1f, 4, CastleMax),
            World(SfxCue.GateHit, Numbered(Mixed + "Club/OnWood/", "ClubOnWood_", 0, 6), 140, 0.1f, 4, CastleMax),
            World(SfxCue.WallCollapse, Files(Sea, "cannon_hit_wall_no_splash"), 220, 0.1f, 3, CannonMax, pitch: 0.75f, volume: 1f),
            World(SfxCue.GateBreak, Numbered(Raw + "Breaks/Shield Break/", "Shield_Break_", 1, 5), 230, 0.1f, 2, CannonMax, pitch: 0.7f, volume: 1f),
            World(SfxCue.GateOpen, Files(Rpg, "doorOpen_1", "doorOpen_2"), 150, 0.2f, 2, CastleMax, pitch: 0.8f),
            World(SfxCue.GateClose, Files(Rpg, "doorClose_1", "doorClose_2", "doorClose_3", "doorClose_4"), 150, 0.2f, 2, CastleMax, pitch: 0.8f),
            World(SfxCue.BuildPlace, Group("impactWood_medium"), 150, 0.05f, 3, CastleMax),
            World(SfxCue.BuildDemolish, Numbered(Raw + "Breaks/Wood Weapon/", "Wood_Weapon_Break_", 1, 5), 150, 0.05f, 3, CastleMax, pitch: 0.8f),
            World(SfxCue.GateRepair, Numbered(Raw + "Axe/Axe On Wood/Axe/", "Axe_On_Wood_Axe_", 1, 5), 150, 0.2f, 2, CastleMax),

            // 분대·사기: 뿔피리·북·함성은 아직 없어(Q-83) 다크 판타지 UI 소리로 채운다(AUDIO-04).
            Screen(SfxCue.SquadSelect, UiSet("CLICKS", "ClickSelect_Set03", 4), AudioBus.Ui, 160, 0.05f, 1),
            Screen(SfxCue.OrderMove, UiSet("CLICKS", "ClickConfirm", 4), AudioBus.Ui, 180, 0.1f, 1),
            Screen(SfxCue.OrderAttack, UiSet("PICKUP_PLACE", "Inventory_PlaceWeaponSword_Set01", 4), AudioBus.Ui, 180, 0.1f, 1),
            Screen(SfxCue.OrderHold, UiSet("PICKUP_PLACE", "Inventory_PlaceArmor_Set01", 3), AudioBus.Ui, 180, 0.1f, 1),
            Screen(SfxCue.FormationCycle, UiSet("SWIPE_WHOOSH", "Swipe_Set01", 3), AudioBus.Ui, 160, 0.05f, 1),
            Screen(SfxCue.MoraleAwaken, Join(UiSet("SUCCESS_BONUS_FAIL", "BonusUnlock_Set01", 3),
                UiSet("SUCCESS_BONUS_FAIL", "BonusUnlock_Set02", 3)), AudioBus.Sfx, 220, 0.5f, 1),
            Screen(SfxCue.MoraleCollapse, UiSet("SUCCESS_BONUS_FAIL", "Fail_Set02", 4), AudioBus.Sfx, 220, 0.5f, 1),
            Screen(SfxCue.MoraleRout, UiSet("SUCCESS_BONUS_FAIL", "Fail_Set04", 4), AudioBus.Sfx, 220, 0.5f, 1, pitch: 0.85f),

            // 화면·준비 (시계 틱은 새 팩에 맞는 소리가 없어 Kenney를 유지한다)
            Screen(SfxCue.UiHover, UiSet("CLICKS", "ClickSelect_Set02", 4), AudioBus.Ui, 60, 0.05f, 2, volume: 0.35f),
            Screen(SfxCue.UiClick, UiSet("CLICKS", "ClickSelect_Set01", 4), AudioBus.Ui, 120, 0.03f, 2),
            // 창 열기·닫기: 책 펴고 덮는 소리(AUDIO-04, 두 차례 들어보고 고름).
            Screen(SfxCue.PopupOpen, Files(Rpg, "bookOpen"), AudioBus.Ui, 130, 0.1f, 1),
            Screen(SfxCue.PopupClose, Files(Rpg, "bookClose"), AudioBus.Ui, 130, 0.1f, 1),
            Screen(SfxCue.GoldEarn, Join(UiSet("PICKUP_PLACE", "Inventory_PickUpCoins_Set01", 4),
                UiSet("PICKUP_PLACE", "Inventory_PickUpCoins_Set02", 4)), AudioBus.Ui, 140, 0.1f, 2),
            Screen(SfxCue.GoldSpend, UiSet("CLICKS", "ClickBuy_Set01", 4), AudioBus.Ui, 140, 0.1f, 2),
            Screen(SfxCue.FacilityUpgrade, UiSet("COMBINE", "Inventory_Combine_Set01", 3), AudioBus.Ui, 150, 0.2f, 1),
            Screen(SfxCue.PerkActivate, UiSet("SUCCESS_BONUS_FAIL", "Bonus_Set01", 3), AudioBus.Ui, 150, 0.1f, 1),
            Screen(SfxCue.PrepClockTick, Files(Interface, "tick_001", "tick_002", "tick_004"), AudioBus.Ui, 100, 0.1f, 1),
            Screen(SfxCue.PrepWait, UiSet("NOTIFICATION", "Notification_Set01", 3), AudioBus.Ui, 140, 0.3f, 1),
        };

        [MenuItem("ProjectNeo/Setup/Sound Effects (AUDIO-02)")]
        public static string Apply() => Apply(false);

        /// <summary>
        /// AUDIO-04: 이미 있는 소리 정의도 위 시작 값(클립·크기·높이 등)으로 덮어쓴다. 에셋 파일과 GUID는 그대로라 묶음 연결은 유지된다.
        /// 클립 파일이 하나라도 없으면(서브모듈을 받지 않은 경우) 그 정의는 건드리지 않는다. 플레이하며 고친 값은 이 메뉴를 쓰면 사라진다.
        /// </summary>
        [MenuItem("ProjectNeo/Setup/Sound Effects - Replace All Clips (AUDIO-04)")]
        public static string ApplyReplace() => Apply(true);

        public static string Apply(bool replaceExisting)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode first.");

            EnsureFolder(CueFolder);
            EnsureFolder(ResourceFolder);

            var created = new List<string>();
            var missing = new List<string>();
            int filledClips = 0;
            int replaced = 0;
            var cues = new Dictionary<SfxCue, AudioCueDefinition>();
            foreach (Spec spec in Specs)
            {
                AudioClip[] clips = LoadClips(spec, missing);
                string path = $"{CueFolder}/Sfx_{spec.Cue}.asset";
                var cue = AssetDatabase.LoadAssetAtPath<AudioCueDefinition>(path);
                if (cue == null)
                {
                    cue = CreateFromSpec(spec, clips);
                    AssetDatabase.CreateAsset(cue, path);
                    created.Add(path);
                }
                else if (replaceExisting && clips.Length == spec.Clips.Length)
                {
                    AudioCueDefinition fresh = CreateFromSpec(spec, clips);
                    fresh.name = cue.name;
                    EditorUtility.CopySerialized(fresh, cue);
                    UnityEngine.Object.DestroyImmediate(fresh);
                    EditorUtility.SetDirty(cue);
                    replaced++;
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

            string report = $"created={created.Count} replaced={replaced} filledClips={filledClips} addedEntries={added} missingClips={missing.Count}"
                + (missing.Count > 0 ? " (" + string.Join(", ", missing) + ")" : string.Empty);
            Debug.Log("SfxSetup: " + report);
            return report;
        }

        static AudioCueDefinition CreateFromSpec(Spec spec, AudioClip[] clips) =>
            AudioCueDefinition.Create(clips, spec.Bus, spec.Volume, spec.VolumeJitter, spec.Pitch, spec.PitchJitter,
                spec.Spatial, spec.MinDistance, spec.MaxDistance, spec.Priority, spec.Cooldown, spec.MaxVoices);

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
