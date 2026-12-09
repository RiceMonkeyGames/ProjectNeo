using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 크레넬 자리 옮기기(COMBAT-17). 자리를 지키는 원거리 <see cref="UnitCombatAI"/>가 쏠 대상 없이 사거리 안 적을
    /// 구조물에 막혀 못 쏘는 시간을 판단 주기마다 잰다. 기다림 시간을 넘기면 지시받은 자리 근처 빈 크레넬로 옮겨
    /// 그곳을 새 지킬 자리로 삼는다. 쏘기 전까지 한 번만 옮긴다.
    /// </summary>
    sealed class UnitCrenelMover
    {
        Vector3 anchor;
        float blockedSeconds;
        float lastCheck = -1f;
        bool moveUsed;
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<int> order = new List<int>();

        /// <summary>크레넬 자리를 찾는 기준인 지시받은 지킬 자리(옮겨도 바뀌지 않는다).</summary>
        internal Vector3 Anchor => anchor;

        internal void SetAnchor(Vector3 point) => anchor = point;

        /// <summary>새 지시를 받았다. 기준 자리를 바꾸고 막힘 시간과 옮김 기회를 되돌린다.</summary>
        internal void Reset(Vector3 point)
        {
            anchor = point;
            MarkEngaged();
        }

        /// <summary>지금 자리에서 대상을 쳤다. 막힘 시간과 옮김 기회를 되돌린다.</summary>
        internal void MarkEngaged()
        {
            blockedSeconds = 0f;
            moveUsed = false;
        }

        internal void Update(UnitCombatAI unit)
        {
            UnitAISettings settings = unit.Settings;
            float now = Time.time;
            float elapsed = lastCheck < 0f ? 0f : Mathf.Min(now - lastCheck, 1f);
            lastCheck = now;
            if (!unit.IsRangedUnit || UnitCombatAI.CrenelStandPoints == null || moveUsed || unit.Opening != null
                || settings.CrenelRepositionDelay <= 0f || unit.Actor.IsOnLadder || !IsBlockedByStructure(unit))
            {
                blockedSeconds = 0f;
                return;
            }
            blockedSeconds += elapsed;
            if (!CrenelRepositionRules.ShouldReposition(blockedSeconds, settings.CrenelRepositionDelay)) return;
            blockedSeconds = 0f;
            moveUsed = true;
            TryMove(unit);
        }

        // 사거리 안 가장 가까운 적이 구조물에 막혀 있는지.
        static bool IsBlockedByStructure(UnitCombatAI unit)
        {
            CharacterActor actor = unit.Actor;
            List<CharacterActor> spatialCandidates = unit.SpatialCandidates;
            float range = CombatPhysics.MaximumAttackRange(actor);
            CombatSpatialIndex.QueryEnemies(actor.Team, unit.transform.position, range, spatialCandidates);
            CharacterActor nearest = null;
            float best = float.PositiveInfinity;
            for (int i = 0; i < spatialCandidates.Count; i++)
            {
                CharacterActor candidate = spatialCandidates[i];
                float distance = unit.SqrDistanceTo(candidate);
                if (distance >= best || !actor.IsEnemy(candidate) || !CombatPhysics.CanTarget(actor, candidate)
                    || !CombatPhysics.IsInRange(actor, candidate)) continue;
                best = distance;
                nearest = candidate;
            }
            return nearest != null && CombatPhysics.ClassifyShot(actor, nearest, out _) == ShotBlock.Structure;
        }

        bool TryMove(UnitCombatAI unit)
        {
            UnitAISettings settings = unit.Settings;
            NavMeshAgent agent = unit.Agent;
            NavMeshPath path = unit.Path;
            UnitCombatAI.CrenelStandPoints(anchor, settings.CrenelRepositionRadius, points);
            Vector3 self = unit.transform.position;
            order.Clear();
            for (int i = 0; i < points.Count; i++)
            {
                if (!CrenelRepositionRules.IsCandidate(points[i], anchor, self, settings.CrenelRepositionRadius,
                        settings.MeleeSlotLevelTolerance) || IsOccupied(unit, points[i])) continue;
                float distance = (points[i] - self).sqrMagnitude;
                int at = order.Count;
                while (at > 0 && (points[order[at - 1]] - self).sqrMagnitude > distance) at--;
                order.Insert(at, i);
            }
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            foreach (int index in order)
            {
                if (!NavMesh.SamplePosition(points[index], out NavMeshHit hit, 0.5f, filter)) continue;
                if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                if (settings.HoldMaxDescent > 0f
                    && !HoldDescentRule.StaysAbove(path.corners, unit.HoldPost.y - settings.HoldMaxDescent)) continue;
                unit.HoldPost = hit.position;
                agent.SetPath(path);
                agent.isStopped = false;
                unit.ReturningToPost = true;
                unit.Stall.Reset();
                return true;
            }
            return false;
        }

        // 다른 유닛이 그 자리에 서 있거나 그 자리를 지킬 자리로 삼았으면 찬 자리다.
        // 서 있는 같은 편은 플레이어까지 본다.
        static bool IsOccupied(UnitCombatAI unit, Vector3 point)
        {
            CharacterActor actor = unit.Actor;
            List<CharacterActor> spatialCandidates = unit.SpatialCandidates;
            CombatSpatialIndex.QueryTeam(actor.Team, point, CrenelRepositionRules.OccupiedDistance + 0.5f, spatialCandidates);
            for (int i = 0; i < spatialCandidates.Count; i++)
            {
                CharacterActor other = spatialCandidates[i];
                if (other == actor || other.Health == null || other.Health.IsDead) continue;
                if (CrenelRepositionRules.IsNear(other.transform.position, point, CrenelRepositionRules.OccupiedDistance)
                    && Mathf.Abs(other.transform.position.y - point.y) <= 1f) return true;
            }
            IReadOnlyList<UnitCombatAI> units = UnitCombatAI.ActiveUnits;
            for (int i = 0; i < units.Count; i++)
            {
                UnitCombatAI other = units[i];
                CharacterActor otherActor = other.Actor;
                if (other == unit || otherActor == null || otherActor.Team != actor.Team || otherActor.Health == null
                    || otherActor.Health.IsDead) continue;
                if (other.Directive == UnitDirective.Hold
                    && CrenelRepositionRules.IsNear(other.HoldPost, point, CrenelRepositionRules.OccupiedDistance)
                    && Mathf.Abs(other.HoldPost.y - point.y) <= 1f) return true;
            }
            return false;
        }
    }
}
