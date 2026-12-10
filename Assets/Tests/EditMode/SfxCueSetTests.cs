using System;
using System.Collections.Generic;
using NUnit.Framework;
using ProjectNeo.Audio;
using UnityEngine;

namespace ProjectNeo.Tests
{
    /// <summary>AUDIO-02: 효과음 종류 값, 묶음 찾기, 프로젝트 묶음이 모든 종류를 잇는지 본다.</summary>
    public class SfxCueSetTests
    {
        readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object item in created) if (item != null) UnityEngine.Object.DestroyImmediate(item);
            created.Clear();
            Sfx.UseCueSet(null);
        }

        AudioCueDefinition Cue(bool withClip)
        {
            AudioClip[] clips = withClip ? new[] { AudioClip.Create("tone", 441, 1, 44100, false) } : new AudioClip[0];
            if (withClip) created.Add(clips[0]);
            var cue = AudioCueDefinition.Create(clips);
            created.Add(cue);
            return cue;
        }

        [Test]
        public void CueValues_AreUniqueAndGroupedByHundreds()
        {
            var seen = new HashSet<int>();
            foreach (SfxCue cue in (SfxCue[])Enum.GetValues(typeof(SfxCue)))
            {
                Assert.IsTrue(seen.Add((int)cue), cue + " 값이 겹친다.");
                Assert.Less((int)cue, 400, "묶음은 0~, 100~, 200~, 300~이다.");
            }
            // 저장되는 값이므로 대표 값이 바뀌지 않았는지 본다.
            Assert.AreEqual(0, (int)SfxCue.MeleeSwing);
            Assert.AreEqual(101, (int)SfxCue.CannonFire);
            Assert.AreEqual(201, (int)SfxCue.OrderMove);
            Assert.AreEqual(301, (int)SfxCue.UiClick);
        }

        [Test]
        public void Get_ReturnsFirstDefinitionAndNullForMissing()
        {
            AudioCueDefinition first = Cue(true);
            AudioCueDefinition second = Cue(true);
            var set = SfxCueSet.Create(new SfxCueSet.Entry(SfxCue.Block, first), new SfxCueSet.Entry(SfxCue.Block, second),
                new SfxCueSet.Entry(SfxCue.UiClick, null));
            created.Add(set);
            Assert.AreSame(first, set.Get(SfxCue.Block));
            Assert.IsNull(set.Get(SfxCue.UiClick), "정의가 빈 칸은 없는 것과 같다.");
            Assert.IsNull(set.Get(SfxCue.CannonFire));
        }

        [Test]
        public void Resolve_SkipsDefinitionsWithoutClips()
        {
            AudioCueDefinition silent = Cue(false);
            AudioCueDefinition audible = Cue(true);
            var set = SfxCueSet.Create(new SfxCueSet.Entry(SfxCue.Block, silent), new SfxCueSet.Entry(SfxCue.HitFlesh, audible));
            created.Add(set);
            Sfx.UseCueSet(set);
            Assert.IsNull(Sfx.Resolve(SfxCue.Block));
            Assert.AreSame(audible, Sfx.Resolve(SfxCue.HitFlesh));
            Assert.IsFalse(Sfx.Play(SfxCue.Block), "클립이 없으면 소리를 내지 않는다.");
            Assert.IsFalse(AudioDirector.HasInstance, "낼 소리가 없으면 재생기를 만들지 않는다.");
        }

        [Test]
        public void ProjectCueSet_CoversEveryCueWithClips()
        {
            var set = Resources.Load<SfxCueSet>(SfxCueSet.ResourcePath);
            Assert.IsNotNull(set, "ProjectNeo/Setup/Sound Effects (AUDIO-02) 메뉴로 만든 묶음이 있어야 한다.");
            foreach (SfxCue cue in (SfxCue[])Enum.GetValues(typeof(SfxCue)))
            {
                AudioCueDefinition definition = set.Get(cue);
                Assert.IsNotNull(definition, cue + " 칸이 비어 있다.");
                Assert.IsTrue(definition.HasClips, cue + " 클립이 없다(Assets/ThirdParty 서브모듈을 받았는지 확인).");
                if (definition.Bus == AudioBus.Ui) Assert.IsFalse(definition.IsSpatial, cue + " 화면 소리는 2D여야 한다.");
            }
        }
    }
}
