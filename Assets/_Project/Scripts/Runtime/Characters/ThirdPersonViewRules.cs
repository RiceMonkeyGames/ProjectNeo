using UnityEngine;

namespace ProjectNeo.Characters
{
    /// <summary>3인칭 카메라와 조준의 순수 규칙(COMBAT-26).</summary>
    public static class ThirdPersonViewRules
    {
        /// <summary>막히면 바로 당기고, 트이면 정한 속도로 천천히 물러난다.</summary>
        public static float NextDistance(float current, float allowed, float returnSpeed, float deltaTime) =>
            allowed <= current ? allowed : Mathf.Min(allowed, current + Mathf.Max(0f, returnSpeed) * Mathf.Max(0f, deltaTime));

        /// <summary>
        /// 화면 가운데 조준선을 플레이어 옆까지 당겨 시작한다. 카메라와 플레이어 사이의 물체를 조준하지 않고
        /// 조준 거리도 플레이어 쪽에서 잰다. 방향은 그대로라 조준점은 달라지지 않는다.
        /// </summary>
        public static Ray AimRay(Ray center, Vector3 pivot) =>
            new Ray(center.origin + center.direction * Mathf.Max(0f, Vector3.Dot(pivot - center.origin, center.direction)), center.direction);
    }
}
