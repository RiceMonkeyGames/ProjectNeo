using ProjectNeo.Combat;
using ProjectNeo.Walls;
using UnityEngine;

namespace ProjectNeo.Siege
{
    /// <summary>
    /// 보스 기술(CONTENT-02)이 대상의 발밑을 보는 규칙: 성 구조물(성벽·탑·성문) 위에 서 있고 그 구조물 바닥보다
    /// <see cref="WallTopMinimumHeight"/> 이상 높으면 성벽 위다. 분지 맵처럼 땅 높이가 곳곳에서 달라도 발밑만 보므로 맞다.
    /// 낮은 바닥 조각이나 맨땅 위는 땅으로 본다.
    /// </summary>
    public static class BossFooting
    {
        /// <summary>성벽 위로 보는 높이(m). 공성 판단의 기준과 같다.</summary>
        public const float WallTopMinimumHeight = 1f;
        const float ProbeUp = 0.5f;
        const float ProbeDown = 2.5f;
        static readonly RaycastHit[] hits = new RaycastHit[16];

        /// <summary>발밑 구조물 바닥에서 선 자리까지의 높이(m). 구조물 위가 아니면 0.</summary>
        public static float StructureHeightBelow(Vector3 position)
        {
            int count = Physics.RaycastNonAlloc(position + Vector3.up * ProbeUp, Vector3.down, hits, ProbeUp + ProbeDown,
                ~0, QueryTriggerInteraction.Ignore);
            Collider nearest = null;
            float nearestDistance = float.MaxValue;
            Vector3 point = position;
            for (int i = 0; i < count; i++)
            {
                Collider body = hits[i].collider;
                if (body == null || hits[i].distance >= nearestDistance || body.GetComponentInParent<CharacterActor>() != null) continue;
                nearest = body;
                nearestDistance = hits[i].distance;
                point = hits[i].point;
            }
            if (nearest == null || nearest.GetComponentInParent<PlacedStructure>() == null) return 0f;
            return Mathf.Max(0f, point.y - nearest.bounds.min.y);
        }

        public static bool IsOnWallTop(Vector3 position) => StructureHeightBelow(position) >= WallTopMinimumHeight;
    }
}
