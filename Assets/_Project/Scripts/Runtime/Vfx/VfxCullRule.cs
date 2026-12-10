using UnityEngine;

namespace ProjectNeo.Vfx
{
    /// <summary>카메라에서 너무 먼 효과는 내지 않는다(ART-10, Q-84: 맞음·피 60m, 폭발·붕괴 200m).</summary>
    public static class VfxCullRule
    {
        /// <summary>cullDistance가 0 이하면 거리 제한이 없다. 경계 거리와 같으면 낸다.</summary>
        public static bool IsWithin(Vector3 effect, Vector3 camera, float cullDistance)
        {
            if (cullDistance <= 0f) return true;
            return (effect - camera).sqrMagnitude <= cullDistance * cullDistance;
        }
    }
}
