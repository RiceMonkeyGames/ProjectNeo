using UnityEngine;

namespace ProjectNeo.Siege
{
    /// <summary>
    /// 후퇴 목적지 규칙(BUG-basin-retreat-outward). 씬을 알지 않는다.
    /// 성 바깥 방향 축에서 판 바깥 끝과 "지금 자리에서 일정 거리 더 바깥" 중 더 먼 쪽으로 간다.
    /// 분지 맵처럼 적이 판 바깥에서 나오면 판 끝이 성 쪽에 있으므로, 이미 끝을 지난 적은 지금 자리보다 더 바깥으로 간다.
    /// 다른 축 좌표는 그대로 둔다.
    /// </summary>
    public static class SiegeRetreatRules
    {
        /// <summary>
        /// 판 기준 로컬 좌표의 후퇴 목적지. <paramref name="outward"/>는 성 바깥을 향하는 격자 방향,
        /// 판 크기는 <paramref name="width"/>×<paramref name="depth"/>(미터)이다. 높이는 0으로 둔다.
        /// </summary>
        public static Vector3 LocalPoint(Vector3 local, Vector2Int outward, float width, float depth, float edgeMargin, float outwardDistance)
        {
            float step = Mathf.Max(0f, outwardDistance);
            if (outward.x > 0) local.x = Mathf.Max(width - edgeMargin, local.x + step);
            else if (outward.x < 0) local.x = Mathf.Min(edgeMargin, local.x - step);
            else if (outward.y > 0) local.z = Mathf.Max(depth - edgeMargin, local.z + step);
            else local.z = Mathf.Min(edgeMargin, local.z - step);
            local.y = 0f;
            return local;
        }
    }
}
