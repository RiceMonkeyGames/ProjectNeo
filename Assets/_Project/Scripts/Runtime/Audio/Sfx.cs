using UnityEngine;

namespace ProjectNeo.Audio
{
    /// <summary>
    /// 효과음을 종류 이름으로 낸다(AUDIO-02). 연출 쪽(Flow·UI 발표자)만 부르고, 게임 규칙은 부르지 않는다.
    /// 묶음은 처음 쓸 때 Resources에서 읽는다. 묶음·정의·클립이 없으면 <see cref="AudioDirector"/>를 만들지 않고 false다.
    /// </summary>
    public static class Sfx
    {
        static SfxCueSet set;
        static bool loaded;

        // 도메인 다시 읽기를 끈 플레이 모드에서도 묶음을 새로 읽는다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnLoad()
        {
            set = null;
            loaded = false;
        }

        /// <summary>지금 쓰는 묶음. 처음 읽을 때 Resources에서 찾는다.</summary>
        public static SfxCueSet CueSet
        {
            get
            {
                if (!loaded)
                {
                    loaded = true;
                    set = Resources.Load<SfxCueSet>(SfxCueSet.ResourcePath);
                }
                return set;
            }
        }

        /// <summary>묶음을 바꾼다(테스트용). null이면 다음에 Resources에서 다시 읽는다.</summary>
        public static void UseCueSet(SfxCueSet cueSet)
        {
            set = cueSet;
            loaded = cueSet != null;
        }

        /// <summary>소리를 낼 수 있는 정의. 클립이 없으면 null.</summary>
        public static AudioCueDefinition Resolve(SfxCue cue)
        {
            SfxCueSet cueSet = CueSet;
            AudioCueDefinition definition = cueSet != null ? cueSet.Get(cue) : null;
            return definition != null && definition.HasClips ? definition : null;
        }

        /// <summary>화면 소리(2D)로 낸다.</summary>
        public static bool Play(SfxCue cue)
        {
            AudioCueDefinition definition = Resolve(cue);
            return definition != null && AudioDirector.Instance.Play(definition);
        }

        /// <summary>그 자리에서 낸다(3D). 정의가 2D면 위치는 무시된다.</summary>
        public static bool PlayAt(SfxCue cue, Vector3 position)
        {
            AudioCueDefinition definition = Resolve(cue);
            if (definition == null) return false;
            return definition.IsSpatial ? AudioDirector.Instance.PlayAt(definition, position) : AudioDirector.Instance.Play(definition);
        }
    }
}
