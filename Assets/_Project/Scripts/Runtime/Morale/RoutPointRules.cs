using UnityEngine;

namespace ProjectNeo.Morale
{
    /// <summary>
    /// 도망·공황 부대가 달려갈 지점 규칙(BUG-basin-rout-point). 씬을 알지 않는다.
    /// 분지 맵에는 북쪽 성벽 한 줄만 있으므로, 성 조각들 가운데 적에게서 가장 먼 줄(가장 안쪽 성벽)에서
    /// 적 반대 방향으로 정한 거리만큼 들어간 곳으로 간다. 가로 위치는 성 조각 범위의 가운데다.
    /// </summary>
    public static class RoutPointRules
    {
        /// <summary>
        /// 판 기준 평면 좌표(x, z)의 지점. <paramref name="min"/>·<paramref name="max"/>는 성 조각 위치의 범위,
        /// <paramref name="outward"/>는 적이 오는 쪽(성 바깥) 방향이다. 방향이 없으면 +z로 본다.
        /// </summary>
        public static Vector2 FlatPoint(Vector2 min, Vector2 max, Vector2 outward, float behindWall)
        {
            Vector2 direction = outward.sqrMagnitude < 0.0001f ? Vector2.up : outward.normalized;
            Vector2 middle = (min + max) * 0.5f;
            float extent = Mathf.Abs(direction.x) * (max.x - min.x) * 0.5f + Mathf.Abs(direction.y) * (max.y - min.y) * 0.5f;
            return middle - direction * (extent + Mathf.Max(0f, behindWall));
        }
    }
}
