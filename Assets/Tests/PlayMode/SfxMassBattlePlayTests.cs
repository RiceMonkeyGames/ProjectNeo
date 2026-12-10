using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using ProjectNeo.Audio;
using ProjectNeo.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>
    /// AUDIO-02: 여러 웨이브가 한꺼번에 싸우는 상황처럼 전투 효과음을 몰아서 낼 때, 소리 정의의 동시 재생 상한과
    /// 재생기의 자리 수를 넘지 않는지 본다. 실제 프로젝트 효과음 묶음(Resources)을 쓴다.
    /// </summary>
    [Category(PlayModeCategories.Fast)]
    public class SfxMassBattlePlayTests
    {
        const int SpatialVoices = 32;
        const int FlatVoices = 8;
        string settingsDirectory;
        AudioDirectorConfig config;
        GameObject listener;
        Vector3 origin;

        static readonly SfxCue[] BattleCues =
        {
            SfxCue.MeleeSwing, SfxCue.HitFlesh, SfxCue.Block, SfxCue.UnitDeath, SfxCue.Stagger, SfxCue.BowDraw,
            SfxCue.BowRelease, SfxCue.ArrowStick, SfxCue.CannonFire, SfxCue.ShellExplosion, SfxCue.WallHit,
            SfxCue.GateHit, SfxCue.LadderSettle, SfxCue.PlayerHurt, SfxCue.OrderMove,
        };

        [SetUp]
        public void SetUp()
        {
            settingsDirectory = Path.Combine(Path.GetTempPath(), "ProjectNeoSfxTests_" + Guid.NewGuid().ToString("N"));
            if (AudioDirector.HasInstance) UnityEngine.Object.DestroyImmediate(AudioDirector.Instance.gameObject);
            if (UnityEngine.Object.FindAnyObjectByType<AudioListener>() == null)
                listener = new GameObject("TestAudioListener", typeof(AudioListener));
            origin = UnityEngine.Object.FindAnyObjectByType<AudioListener>().transform.position;
            config = AudioDirectorConfig.Create(spatialVoices: SpatialVoices, flatVoices: FlatVoices);
            AudioDirector.Create(config, new AudioSettingsStore(settingsDirectory), new SeededRandom(7));
            Sfx.UseCueSet(null);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (AudioDirector.HasInstance) UnityEngine.Object.Destroy(AudioDirector.Instance.gameObject);
            if (listener != null) UnityEngine.Object.Destroy(listener);
            if (config != null) UnityEngine.Object.Destroy(config);
            Sfx.UseCueSet(null);
            yield return null;
            if (Directory.Exists(settingsDirectory)) Directory.Delete(settingsDirectory, true);
        }

        [UnityTest]
        public IEnumerator HeavyCombat_StaysWithinCueCapsAndPool()
        {
            Assert.IsNotNull(Sfx.CueSet, "ProjectNeo/Setup/Sound Effects (AUDIO-02) 메뉴로 만든 묶음이 있어야 한다.");
            AudioDirector director = AudioDirector.Instance;
            var random = new System.Random(3);
            int requested = 0;
            int played = 0;
            // 30프레임 동안 프레임마다 소리 종류별로 20번씩, 듣는 사람 둘레 30m 안의 아무 곳에서 낸다.
            for (int frame = 0; frame < 30; frame++)
            {
                foreach (SfxCue cue in BattleCues)
                    for (int i = 0; i < 20; i++)
                    {
                        var position = origin + new Vector3((float)random.NextDouble() * 60f - 30f, 0f, (float)random.NextDouble() * 60f - 30f);
                        requested++;
                        if (Sfx.PlayAt(cue, position)) played++;
                    }

                int total = 0;
                foreach (SfxCue cue in BattleCues)
                {
                    AudioCueDefinition definition = Sfx.Resolve(cue);
                    Assert.IsNotNull(definition, cue + " 소리가 없다.");
                    int active = director.ActiveVoicesOf(definition);
                    total += active;
                    if (definition.MaxVoices > 0)
                        Assert.LessOrEqual(active, definition.MaxVoices, cue + " 동시 재생 상한을 넘었다.");
                }
                Assert.LessOrEqual(total, SpatialVoices + FlatVoices, "재생기 자리 수를 넘었다.");
                yield return null;
            }
            Assert.Greater(played, 0, "소리가 하나도 나지 않았다.");
            Assert.Less(played, requested / 4, "대기 시간·상한이 소리 대부분을 걸러야 한다.");
        }

        [UnityTest]
        public IEnumerator Cooldown_DropsRepeatsWithinWindow()
        {
            AudioCueDefinition hit = Sfx.Resolve(SfxCue.HitFlesh);
            Assert.IsNotNull(hit);
            Assert.Greater(hit.CooldownSeconds, 0f, "자주 나는 소리는 대기 시간이 있어야 한다.");
            Assert.IsTrue(Sfx.PlayAt(SfxCue.HitFlesh, origin + Vector3.forward));
            Assert.IsFalse(Sfx.PlayAt(SfxCue.HitFlesh, origin + Vector3.back), "대기 시간 안의 같은 소리는 거른다.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator FarWorldSounds_AreSkipped()
        {
            AudioCueDefinition swing = Sfx.Resolve(SfxCue.MeleeSwing);
            Assert.IsNotNull(swing);
            Assert.IsFalse(Sfx.PlayAt(SfxCue.MeleeSwing, origin + Vector3.forward * (swing.MaxDistance + 50f)), "들리지 않을 만큼 먼 소리는 내지 않는다.");
            yield return null;
        }
    }
}
