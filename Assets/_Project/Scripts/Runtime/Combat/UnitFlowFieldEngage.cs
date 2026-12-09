using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 원거리 행군 중인 지상 <see cref="UnitCombatAI"/>가 적과 아직 멀리 떨어져 있을 때는 개별 CalculatePath와 SetDestination을
    /// 생략하고 공유 Flow Field 방향 벡터로 직접 전진한다(PERF-ai-flow-field). 방향·활성 상태는 <see cref="FlowFieldAdvanceState"/>가 든다.
    /// </summary>
    sealed class UnitFlowFieldEngage
    {
        readonly FlowFieldAdvanceState state = new FlowFieldAdvanceState();

        internal bool IsActive => state.IsActive;
        internal Vector3 Direction => state.Direction;
        internal void Stop() => state.Stop();

        /// <summary>
        /// Flow Field 전진을 쓸 수 있으면 시작하고 true. 적과 가까워지거나(FlowFieldMinDistance 안) 다층 고저차가 있으면
        /// false를 돌려줘 기존 정밀 NavMesh 경로로 넘긴다.
        /// </summary>
        internal bool TryUpdate(UnitCombatAI unit)
        {
            UnitAISettings settings = unit.Settings;
            CharacterActor actor = unit.Actor;
            if (settings == null || !settings.EnableFlowField || actor.Character != null
                || unit.LodTier != AILodTier.Lod2 || unit.TargetDistanceScale != null) return false;
            if (CharacterActor.ActiveActors.Count < 24) return false;
            List<CharacterActor> spatialCandidates = unit.SpatialCandidates;
            Vector3 selfPos = unit.transform.position;
            float minDist = Mathf.Max(settings.FlowFieldMinDistance, CombatPhysics.MaximumAttackRange(actor) + 4f);
            float minDistSqr = minDist * minDist;

            // 이미 타겟이 있고 가까워졌으면 정밀 길찾기로 전환한다.
            if (unit.Target != null && (unit.Target.transform.position - selfPos).sqrMagnitude <= minDistSqr)
                return false;

            // 반경 minDist 안에 적이 하나라도 들어왔으면 정밀 타겟팅·길찾기로 전환한다.
            CombatSpatialIndex.QueryEnemies(actor.Team, selfPos, minDist, spatialCandidates);
            for (int i = 0; i < spatialCandidates.Count; i++)
            {
                CharacterActor candidate = spatialCandidates[i];
                if (actor.IsEnemy(candidate) && CombatPhysics.CanTarget(actor, candidate)
                    && (candidate.transform.position - selfPos).sqrMagnitude <= minDistSqr)
                    return false;
            }

            CharacterActor flowTarget = unit.Target;
            bool pickedNewTarget = false;
            if (flowTarget == null)
            {
                // CalculatePath 없이 가장 가까운 적 하나를 임시 타겟으로 고른다.
                IReadOnlyList<CharacterActor> enemies = CombatSpatialIndex.AllEnemiesOf(actor.Team);
                CharacterActor best = null;
                float bestSqr = settings.DetectionRange * settings.DetectionRange;
                for (int i = 0; i < enemies.Count; i++)
                {
                    CharacterActor candidate = enemies[i];
                    if (!actor.IsEnemy(candidate) || !CombatPhysics.CanTarget(actor, candidate)) continue;
                    // 지상 Flow Field 임시 대상은 같은 층(높이 차 1.5m 안) 적만 고른다(BUG-ai-core-defects).
                    if (Mathf.Abs(candidate.transform.position.y - selfPos.y) > 1.5f) continue;
                    float sqr = (candidate.transform.position - selfPos).sqrMagnitude;
                    if (sqr < bestSqr) { bestSqr = sqr; best = candidate; }
                }
                if (best == null) return false;
                flowTarget = best;
                pickedNewTarget = true;
            }

            // 대상과 층 높이가 크게 다르면(성벽 위 수비병 등) NavMesh 길찾기에 맡긴다.
            if (Mathf.Abs(flowTarget.transform.position.y - selfPos.y) > 1.5f) return false;

            if (!BattleFlowFieldService.TryGetFlowDirection(actor.Team, selfPos, out Vector3 flowDir))
                return false;
            // 성벽 위 등 지상 Flow Field 대역 밖 유닛은 정밀 NavMesh 길찾기에 맡긴다(BUG-ai-core-defects).
            if (!FlowFieldGrid.IsWithinGroundBand(selfPos.y, BattleFlowFieldService.GroundElevation, 1.5f)
                || !FlowFieldGrid.IsWithinGroundBand(flowTarget.transform.position.y, BattleFlowFieldService.GroundElevation, 1.5f))
                return false;

            if (pickedNewTarget)
            {
                unit.Target = flowTarget;
                unit.LockTarget();
            }
            UnitCombatAI.MeleeSlots.Release(unit);
            NavMeshAgent agent = unit.Agent;
            if (agent.hasPath) agent.ResetPath();
            state.Begin(flowDir);
            return true;
        }
    }
}
