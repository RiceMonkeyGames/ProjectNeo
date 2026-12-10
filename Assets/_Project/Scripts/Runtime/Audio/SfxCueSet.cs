using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectNeo.Audio
{
    /// <summary>
    /// 효과음 종류(<see cref="SfxCue"/>)마다 소리 정의를 하나씩 잇는 묶음(AUDIO-02). Resources에서 읽는다.
    /// 칸이 없거나 클립이 비어 있으면 그 소리는 내지 않는다(조용히 넘어간다).
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectNeo/Audio/Sfx Cue Set", fileName = "SfxCueSet")]
    public sealed class SfxCueSet : ScriptableObject
    {
        public const string ResourcePath = "Audio/SfxCueSet";

        [Serializable]
        public struct Entry
        {
            public SfxCue cue;
            public AudioCueDefinition definition;

            public Entry(SfxCue cue, AudioCueDefinition definition)
            {
                this.cue = cue;
                this.definition = definition;
            }
        }

        [SerializeField] Entry[] entries = new Entry[0];

        Dictionary<SfxCue, AudioCueDefinition> lookup;

        public IReadOnlyList<Entry> Entries => entries;

        /// <summary>그 종류의 소리 정의. 없으면 null. 같은 종류가 두 번 있으면 앞의 것을 쓴다.</summary>
        public AudioCueDefinition Get(SfxCue cue)
        {
            if (lookup == null) Rebuild();
            return lookup.TryGetValue(cue, out AudioCueDefinition definition) ? definition : null;
        }

        void Rebuild()
        {
            lookup = new Dictionary<SfxCue, AudioCueDefinition>();
            if (entries == null) return;
            foreach (Entry entry in entries)
                if (entry.definition != null && !lookup.ContainsKey(entry.cue)) lookup.Add(entry.cue, entry.definition);
        }

        void OnValidate() => lookup = null;

        public static SfxCueSet Create(params Entry[] entries)
        {
            var set = CreateInstance<SfxCueSet>();
            set.entries = entries ?? new Entry[0];
            return set;
        }
    }
}
