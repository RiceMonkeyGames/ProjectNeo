using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>넉백은 처음 빠르고 끝에서 느려진다. 누적 거리를 써서 프레임 간격에 무관하게 끝난다.</summary>
    public static class ImpactMotionRules
    {
        public static float DistanceAt(float elapsed, float duration, float distance)
        {
            float t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
            return Mathf.Max(0f, distance) * t * (2f - t);
        }
    }
}
