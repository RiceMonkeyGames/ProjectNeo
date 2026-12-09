using System.Collections.Generic;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Town
{
    /// <summary>ART-09: 건물 크기(게임 격자 기준) 바깥에서 완전한 경로로 닿을 수 있는 작업 자리를 찾는다.</summary>
    public static class ArtisanWorksite
    {
        public static bool TryFind(TownResident artisan, Component target, ConstructionWorld world,
            ArtisanSettings settings, out Vector3 stand)
        {
            stand = default;
            NavMeshAgent agent = artisan.Agent;
            if (target == null || agent == null || !agent.enabled || !agent.isOnNavMesh) return false;
            PlacedStructure support = target as PlacedStructure ?? (target as PlacedSiegeWeapon)?.Support;
            Vector3 center = support != null ? support.transform.position : target.transform.position;
            Vector3 ground = support?.Placement != null ? center - world.transform.up * support.Placement.Elevation : center;
            float halfSize = world.Grid.CellSize * 0.5f;
            if (support?.Placement != null)
                halfSize *= Mathf.Max(support.Placement.Definition.Footprint.x, support.Placement.Definition.Footprint.y);
            var candidates = new List<Vector3>();
            var reachable = new List<bool>();
            var path = new NavMeshPath();
            // 작업 높이·성벽의 실제 바닥·마을 지면을 찾는다. 고층에 닿지 못해도 토대로 걸어갈 수 있다.
            for (int level = 0; level < 3; level++)
                for (int ring = 0; ring < settings.SearchRings; ring++)
                    for (int side = 0; side < settings.RingPoints; side++)
                    {
                        float angle = side * Mathf.PI * 2f / settings.RingPoints;
                        float radius = halfSize + settings.SiteClearance * (ring + 1);
                        Vector3 point = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                        point.y = level == 0 ? center.y : level == 1 ? ground.y : artisan.HomePosition.y;
                        if (!NavMesh.SamplePosition(point, out NavMeshHit hit, settings.SampleDistance, agent.areaMask)) continue;
                        // 벽 꼭대기로 끌려간 샘플은 측면 작업 자리가 아니다.
                        if (Mathf.Abs(hit.position.y - point.y) > settings.SampleDistance) continue;
                        candidates.Add(hit.position);
                        reachable.Add(agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete);
                    }
            int best = ArtisanAssignmentRules.NearestReachable(center, candidates, reachable);
            if (best < 0) return false;
            stand = candidates[best];
            return true;
        }
    }
}
