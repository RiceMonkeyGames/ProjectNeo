using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>플레이어 활 당기기(COMBAT-20): 오래 당길수록 빠르고 정확하다. 씬을 알지 않는 순수 규칙이다.</summary>
    public static class BowDrawRules
    {
        /// <summary>당긴 정도 0~1. 다 당기는 시간이 0이면 바로 1이다.</summary>
        public static float Ratio(float heldSeconds, float fullDrawSeconds) =>
            fullDrawSeconds > 0f ? Mathf.Clamp01(heldSeconds / fullDrawSeconds) : 1f;

        /// <summary>화살 속도 배율. 조금 당기면 <paramref name="minimumRatio"/>, 다 당기면 1이다.</summary>
        public static float SpeedRatio(float draw, float minimumRatio) =>
            Mathf.Lerp(Mathf.Clamp01(minimumRatio), 1f, Mathf.Clamp01(draw));

        /// <summary>탄퍼짐 각도. 조금 당기면 <paramref name="loose"/>, 다 당기면 <paramref name="full"/>이다.</summary>
        public static float Spread(float draw, float loose, float full) =>
            Mathf.Max(0f, Mathf.Lerp(loose, full, Mathf.Clamp01(draw)));
    }
}
