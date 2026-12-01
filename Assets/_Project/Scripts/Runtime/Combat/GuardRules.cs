using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>방패 방어 규칙(COMBAT-21).</summary>
    public static class GuardRules
    {
        /// <summary>공격한 쪽이 정면 방어 각도(전체 각도) 안에 있는지. 높이 차이는 보지 않는다.</summary>
        public static bool Covers(Vector3 forward, Vector3 toAttacker, float arcDegrees)
        {
            forward.y = 0f;
            toAttacker.y = 0f;
            if (forward.sqrMagnitude < 1e-6f || toAttacker.sqrMagnitude < 1e-6f) return false;
            return Vector3.Angle(forward, toAttacker) <= arcDegrees * 0.5f;
        }

        public static float Reduce(float damage, float reduction) => damage * (1f - Mathf.Clamp01(reduction));
    }
}
