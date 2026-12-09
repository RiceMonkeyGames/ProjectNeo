using System.Collections.Generic;
using ProjectNeo.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Walls
{
    /// <summary>
    /// 성벽 위 아군이 내려갈 길이 없을 때 성 안쪽으로 뛰어내린다(SIEGE-44, 사용자 결정 2026-11-30).
    /// 이동 지시(또는 전진점이 있는 교전 지시)의 목적지까지 길이 끊겼고 사다리로도 갈 수 없을 때만 움직인다:
    /// 남은 통로로 갈 수 있는 가장자리(<see cref="WallDropRules"/>) 가운데, 뛰어내린 땅에서 목적지까지 길이 이어지는 곳을 골라
    /// 걸어간 뒤 기존 낙하(<see cref="UnitFallController"/>)로 떨어진다. 낙하 피해는 기존 규칙 그대로다.
    /// 남은 계단·성문탑으로 가는 길이 있으면 길찾기가 그쪽으로 이끌므로 이 동작은 끼어들지 않는다.
    /// </summary>
    public sealed class WallDropTraveller : MonoBehaviour
    {
        // 가장자리에서 통로 안쪽으로 물러선 걷는 점, 가장자리 밖 착지 점까지의 거리(m), 가까운 후보만 시험하는 수.
        const float EdgeInset = 0.7f, EdgeClearance = 0.45f, LandingOut = 1.5f, ReachDistance = 0.8f, LeapSpeed = 2.5f, HeightPenalty = 2f;
        const int MaxCandidates = 12;

        static readonly List<WallDropEdge> edges = new List<WallDropEdge>();
        static readonly HashSet<Vector2Int> outside = new HashSet<Vector2Int>();
        static readonly HashSet<int> unfinished = new HashSet<int>();

        CharacterActor actor;
        NavMeshAgent agent;
        UnitCombatAI ai;
        UnitFallController fall;
        NavMeshPath path;
        float retry;
        bool hasTarget;
        Vector3 edgePoint, leap, leapStart;

        /// <summary>뛰어내릴 가장자리로 걸어가는 중인지.</summary>
        public bool IsHeadingToDrop => hasTarget;

        void Awake()
        {
            actor = GetComponent<CharacterActor>(); agent = GetComponent<NavMeshAgent>();
            ai = GetComponent<UnitCombatAI>(); fall = GetComponent<UnitFallController>();
            path = new NavMeshPath();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RegisterHooks() => UnitTraversalHooks.AllyWallDrop = HandleAI;

        public static bool HandleAI(UnitCombatAI unit)
        {
            if (unit.Actor.Team != CombatTeam.Allied) return false;
            var traveller = unit.GetComponent<WallDropTraveller>();
            if (traveller == null)
            {
                if (!Moving(unit)) return false;
                var falling = unit.GetComponent<UnitFallController>();
                if (falling == null || falling.World == null || !OnWall(falling.World, unit.transform.position)) return false;
                traveller = unit.gameObject.AddComponent<WallDropTraveller>();
            }
            return traveller.TickAI();
        }

        static bool Moving(UnitCombatAI unit) =>
            unit.Directive == UnitDirective.Move || (unit.Directive == UnitDirective.Engage && unit.HasAdvancePoint);

        static bool OnWall(ConstructionWorld world, Vector3 position) =>
            world.transform.InverseTransformPoint(position).y >= WallDropRules.MinHeight;

        bool TickAI()
        {
            if (fall == null || fall.World == null || fall.IsFalling) { hasTarget = false; return false; }
            if (actor.Health == null || actor.Health.IsDead || agent == null || !agent.enabled || !agent.isOnNavMesh) return false;
            if (!Moving(ai)) { hasTarget = false; return false; }
            ConstructionWorld world = fall.World;
            if (hasTarget)
            {
                if (world.IsRebuilding || world.RebuildPending) return true;
                Vector3 offset = edgePoint - transform.position;
                offset.y = 0f;
                if (offset.magnitude > ReachDistance)
                {
                    agent.isStopped = false;
                    agent.SetDestination(edgePoint);
                    return true;
                }
                hasTarget = false;
                agent.ResetPath();
                fall.BeginFall(true, leap);
                // 통로 바닥 위에서 떨어지기 시작하면 곧바로 그 바닥에 내려앉으므로 가장자리 밖으로 옮긴 뒤 떨어진다.
                transform.position = leapStart;
                return true;
            }
            retry -= Time.deltaTime;
            if (retry > 0f) return false;
            retry = Mathf.Max(0.25f, ai.DecisionInterval * 2f);
            if (!OnWall(world, transform.position) || world.IsRebuilding || world.RebuildPending) return false;
            if (agent.CalculatePath(ai.MoveDestination, path) && path.status == NavMeshPathStatus.PathComplete) return false;
            var ladder = GetComponent<IUnitTraversal>();
            if (ladder != null && ladder.HoldsRoute) return false;
            hasTarget = FindDrop(world, ai.MoveDestination);
            return hasTarget;
        }

        // 남은 통로로 걸어갈 수 있고, 뛰어내린 땅에서 목적지까지 길이 이어지는 가장 가까운(낮은) 가장자리.
        bool FindDrop(ConstructionWorld world, Vector3 destination)
        {
            unfinished.Clear();
            foreach (PlacedStructure structure in world.Structures)
                if (structure != null && structure.Placement != null && structure.IsUnderConstruction) unfinished.Add(structure.Placement.Id);
            BattlementRules.CollectOutside(world.Layout, world.Grid, outside);
            WallDropRules.Collect(world.Layout, world.Grid, outside, unfinished, edges);
            if (edges.Count == 0) return false;
            float size = world.Grid.CellSize;
            Transform castle = world.transform;
            Vector3 here = castle.InverseTransformPoint(transform.position);
            edges.Sort((a, b) => Distance(a, here, size).CompareTo(Distance(b, here, size)));

            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            float best = float.PositiveInfinity;
            int tried = 0;
            foreach (WallDropEdge edge in edges)
            {
                if (tried++ >= MaxCandidates) break;
                Vector2Int d = BattlementRules.Directions[edge.Face];
                var dir = new Vector3(d.x, 0f, d.y);
                Vector3 center = new Vector3((edge.Cell.x + 0.5f) * size, edge.Top, (edge.Cell.y + 0.5f) * size);
                Vector3 walk = castle.TransformPoint(center + dir * (size * 0.5f - EdgeInset));
                if (!NavMesh.SamplePosition(walk, out NavMeshHit onWall, 1f, filter) || Mathf.Abs(onWall.position.y - walk.y) > 0.5f) continue;
                if (!agent.CalculatePath(onWall.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                Vector3 below = castle.TransformPoint(center + dir * (size * 0.5f + LandingOut));
                if (!FindGround(below, edge.Top + 40f, out Vector3 floor)) continue;
                if (!NavMesh.SamplePosition(floor, out NavMeshHit ground, 1.5f, filter)) continue;
                if (ground.position.y > onWall.position.y - WallDropRules.MinHeight) continue;
                if (!NavMesh.CalculatePath(ground.position, destination, filter, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                float score = Vector3.Distance(transform.position, onWall.position) + Vector3.Distance(ground.position, destination)
                    + (onWall.position.y - ground.position.y) * HeightPenalty;
                if (score >= best) continue;
                best = score;
                edgePoint = onWall.position;
                leap = castle.TransformDirection(dir) * LeapSpeed;
                leapStart = castle.TransformPoint(center + dir * (size * 0.5f + EdgeClearance));
            }
            return best < float.PositiveInfinity;
        }

        // 가장자리 밖 점에서 아래로 가장 먼저 닿는 땅(유닛·트리거 제외).
        bool FindGround(Vector3 start, float depth, out Vector3 point)
        {
            point = default;
            float nearest = float.PositiveInfinity;
            foreach (RaycastHit hit in Physics.RaycastAll(start, Vector3.down, depth, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.gameObject.scene != gameObject.scene || hit.collider.GetComponentInParent<CharacterActor>() != null) continue;
                if (hit.distance >= nearest) continue;
                nearest = hit.distance; point = hit.point;
            }
            return nearest < float.PositiveInfinity;
        }

        static float Distance(WallDropEdge edge, Vector3 here, float size)
        {
            float dx = (edge.Cell.x + 0.5f) * size - here.x, dz = (edge.Cell.y + 0.5f) * size - here.z;
            return dx * dx + dz * dz;
        }
    }
}
