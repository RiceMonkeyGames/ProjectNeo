using System.Collections.Generic;

namespace ProjectNeo.Vfx
{
    /// <summary>
    /// 같은 유닛이 같은 효과를 너무 자주 내지 못하게 막는다(ART-10, Q-84: 유닛·효과마다 0.15초).
    /// (효과, 유닛) 쌍마다 다음에 낼 수 있는 시각을 기억한다. 시각은 부르는 쪽이 넘긴다(보통 Time.time).
    /// </summary>
    public sealed class VfxSourceCooldownGate
    {
        readonly Dictionary<(int cue, int source), float> readyAt = new Dictionary<(int cue, int source), float>();
        readonly List<(int cue, int source)> expired = new List<(int cue, int source)>();

        public int Count => readyAt.Count;

        /// <summary>지금 낼 수 있는지만 본다. 기록은 바꾸지 않는다.</summary>
        public bool IsReady(int cue, int source, float now) =>
            !readyAt.TryGetValue((cue, source), out float time) || now >= time;

        /// <summary>낼 수 있으면 기록하고 true. cooldown이 0 이하면 늘 true이고 기록하지 않는다.</summary>
        public bool TryPass(int cue, int source, float now, float cooldown)
        {
            if (cooldown <= 0f) return true;
            if (!IsReady(cue, source, now)) return false;
            readyAt[(cue, source)] = now + cooldown;
            return true;
        }

        /// <summary>대기가 끝난 기록을 지운다. 죽은 유닛의 기록이 쌓이지 않게 가끔 부른다.</summary>
        public void Prune(float now)
        {
            foreach (KeyValuePair<(int cue, int source), float> pair in readyAt)
                if (now >= pair.Value) expired.Add(pair.Key);
            foreach ((int cue, int source) key in expired) readyAt.Remove(key);
            expired.Clear();
        }

        public void Clear() => readyAt.Clear();
    }
}
