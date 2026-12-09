using System.Collections.Generic;
using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// <see cref="UnitCombatAI"/> 하나의 대상 찾기와 대상 점수. 공간 해시 그리드로 주변 적만 조회한 뒤
    /// 점수가 좋은 상위 K명에게만 길찾기를 시험한다(PERF-ai-query-budget, PERF-ai-spatial-grid).
    /// </summary>
    sealed class UnitTargetFinder
    {
        readonly TargetCandidateBuffer<CharacterActor> topCandidates = new TargetCandidateBuffer<CharacterActor>(4);

        // 위협 우선순위를 쓰는 원거리 유닛이면 대상의 위협 배율, 아니면 1(COMBAT-14).
        internal static float ThreatFactor(UnitCombatAI unit, CharacterActor other) =>
            unit.IsRangedUnit && unit.Settings.RangedThreatPriority ? unit.Settings.ThreatDistanceFactor(other.Threat) : 1f;

        // 점수에 쓰는 거리 배율: 원거리 위협 배율 × 분산 배율(근접 혼잡 또는 원거리 과잉 사격, COMBAT-17).
        static float ScoreFactor(UnitCombatAI unit, CharacterActor other) =>
            ThreatFactor(unit, other) * UnitTargetSpread.Factor(unit, other);

        static float Score(UnitCombatAI unit, CharacterActor other, float sqrDistance) => RangedTargetPriorityRules.Score(
            sqrDistance, unit.TargetDistanceScale != null ? unit.TargetDistanceScale(other) : 1f, ScoreFactor(unit, other));

        /// <summary>대상 비교 값: 제곱 거리에 보스 선호 배율과 원거리 위협 배율(COMBAT-14)을 곱한다. 둘 다 없으면 제곱 거리 그대로다.</summary>
        internal static float Priority(UnitCombatAI unit, CharacterActor other) => Score(unit, other, unit.SqrDistanceTo(other));

        /// <summary>탐지 거리 안에서 걸어서 닿는 적 중 점수가 가장 좋은 적.</summary>
        internal CharacterActor FindTarget(UnitCombatAI unit)
        {
            UnitAISettings settings = unit.Settings;
            CharacterActor actor = unit.Actor;
            Vector3 position = unit.transform.position;
            List<CharacterActor> spatialCandidates = unit.SpatialCandidates;
            float detection = settings.DetectionRange * settings.DetectionRange;
            topCandidates.Reset(unit.CurrentCandidateLimit());
            CombatSpatialIndex.QueryEnemies(actor.Team, position, settings.DetectionRange, spatialCandidates);
            for (int i = 0; i < spatialCandidates.Count; i++)
            {
                CharacterActor candidate = spatialCandidates[i];
                float distance = (candidate.transform.position - position).sqrMagnitude;
                if (distance >= detection) continue;
                // 선호·위협 배율이 없으면 score는 거리 그대로라 예전과 같은 대상을 고른다.
                float score = Score(unit, candidate, distance);
                if (score >= topCandidates.WorstScore || !actor.IsEnemy(candidate)
                    || !CombatPhysics.CanTarget(actor, candidate)) continue;
                topCandidates.TryAdd(candidate, score);
            }
            for (int i = 0; i < topCandidates.Count; i++)
            {
                CharacterActor candidate = topCandidates[i];
                if (unit.CanReach(candidate)) return candidate;
            }
            // 상위 K명 모두가 섬이나 끊긴 벽 너머에 있을 때는 나머지 후보 중 가장 점수가 좋은 도달 가능 대상을 찾는다.
            if (topCandidates.Count == topCandidates.Capacity)
            {
                float floor = topCandidates.WorstScore;
                CharacterActor fallback = null;
                float best = float.PositiveInfinity;
                for (int i = 0; i < spatialCandidates.Count; i++)
                {
                    CharacterActor candidate = spatialCandidates[i];
                    float distance = (candidate.transform.position - position).sqrMagnitude;
                    if (distance >= detection) continue;
                    float score = Score(unit, candidate, distance);
                    if (score < floor || score >= best || !actor.IsEnemy(candidate)
                        || !CombatPhysics.CanTarget(actor, candidate)) continue;
                    if (WasChecked(candidate) || !unit.CanReach(candidate)) continue;
                    best = score;
                    fallback = candidate;
                }
                return fallback;
            }
            return null;
        }

        /// <summary>
        /// 지금 자리에서 쏠/칠 수 있는 적 중 점수(거리 × 원거리 위협 배율)가 가장 낮은 적. 보스 선호 배율은 쓰지 않는다(예전과 같게).
        /// belowFactor를 주면 위협 배율이 그보다 확실히 작은 적만 본다(COMBAT-14 더 위협적인 대상 찾기).
        /// </summary>
        internal CharacterActor FindTargetInReach(UnitCombatAI unit, float belowFactor = float.PositiveInfinity)
        {
            CharacterActor actor = unit.Actor;
            List<CharacterActor> spatialCandidates = unit.SpatialCandidates;
            CharacterActor nearest = null;
            float nearestDistance = float.PositiveInfinity;
            bool onlyHigher = !float.IsPositiveInfinity(belowFactor);
            Vector3 position = unit.transform.position;
            Vector3 aim = actor.AimPoint;
            // 높은 곳 보너스까지 더한 가장 긴 사거리로 거른다. 실제 사거리는 뒤의 정밀 판정이 대상별로 다시 잰다.
            float range = CombatPhysics.MaximumAttackRange(actor);
            CombatSpatialIndex.QueryEnemies(actor.Team, position, range, spatialCandidates);
            for (int i = 0; i < spatialCandidates.Count; i++)
            {
                CharacterActor candidate = spatialCandidates[i];
                if (candidate.Body == null) continue;
                // AABB는 실제 콜라이더를 포함하므로 범위 밖 후보만 안전하게 제외한다.
                // 큰/오프셋 콜라이더는 통과시키고 기존 정밀 판정과 시야 검사를 그대로 적용한다.
                // 공중 대상의 근접 사거리는 몸통이 아니라 바닥 투영점 기준이므로 이 예비 검사를 건너뛴다.
                if (candidate.Airborne == null && candidate.Body.bounds.SqrDistance(aim) > range * range) continue;
                float factor = ThreatFactor(unit, candidate);
                if (onlyHigher && !RangedTargetPriorityRules.IsHigherThreat(belowFactor, factor)) continue;
                float distance = RangedTargetPriorityRules.Score((candidate.transform.position - position).sqrMagnitude, 1f,
                    factor * UnitTargetSpread.Factor(unit, candidate));
                if (distance >= nearestDistance || !unit.CanStrikeFromHere(candidate)) continue;
                nearestDistance = distance;
                nearest = candidate;
            }
            return nearest;
        }

        /// <summary>
        /// 자리 반경 안에서 걸어서 닿는 적 중 지금 위치에서 가장 가까운 적.
        /// 성벽 아래 적처럼 허용 하강 높이 밖 후보는 사전에 거르고, 상위 K 전원이 막혔으면 잔여 후보에서 도달 가능한 적을 찾는다(BUG-ai-core-defects).
        /// </summary>
        internal CharacterActor FindTargetNearPost(UnitCombatAI unit)
        {
            UnitAISettings settings = unit.Settings;
            CharacterActor actor = unit.Actor;
            List<CharacterActor> spatialCandidates = unit.SpatialCandidates;
            Vector3 position = unit.transform.position;
            topCandidates.Reset(unit.CurrentCandidateLimit());
            CombatSpatialIndex.QueryEnemies(actor.Team, unit.HoldPost, unit.HoldChaseRadius, spatialCandidates);
            bool limitDescent = settings.HoldMaxDescent > 0f;
            float floorY = unit.HoldPost.y - settings.HoldMaxDescent;
            for (int i = 0; i < spatialCandidates.Count; i++)
            {
                CharacterActor candidate = spatialCandidates[i];
                if (!IsPostCandidate(unit, candidate, limitDescent, floorY)) continue;
                float distance = RangedTargetPriorityRules.Score((candidate.transform.position - position).sqrMagnitude,
                    1f, ScoreFactor(unit, candidate));
                if (distance >= topCandidates.WorstScore) continue;
                topCandidates.TryAdd(candidate, distance);
            }
            for (int i = 0; i < topCandidates.Count; i++)
            {
                CharacterActor candidate = topCandidates[i];
                if (unit.CanReachInHold(candidate)) return candidate;
            }
            if (topCandidates.Count == topCandidates.Capacity)
            {
                float scoreFloor = topCandidates.WorstScore;
                CharacterActor fallback = null;
                float best = float.PositiveInfinity;
                for (int i = 0; i < spatialCandidates.Count; i++)
                {
                    CharacterActor candidate = spatialCandidates[i];
                    if (!IsPostCandidate(unit, candidate, limitDescent, floorY)) continue;
                    float score = RangedTargetPriorityRules.Score((candidate.transform.position - position).sqrMagnitude,
                        1f, ScoreFactor(unit, candidate));
                    if (score < scoreFloor || score >= best) continue;
                    if (WasChecked(candidate) || !unit.CanReachInHold(candidate)) continue;
                    best = score;
                    fallback = candidate;
                }
                return fallback;
            }
            return null;
        }

        /// <summary>맡은 곳 둘레의 적 중 가장 가까운 적(SIEGE-31). 지금 자리에서 닿거나 걸어서 닿는(허용 하강 높이 안) 적만 고른다.</summary>
        internal CharacterActor FindDutyTarget(UnitCombatAI unit, UnitHoldDutyRunner duty)
        {
            List<CharacterActor> spatialCandidates = unit.SpatialCandidates;
            HoldDuty current = duty.Current;
            topCandidates.Reset(unit.CurrentCandidateLimit());
            CombatSpatialIndex.QueryEnemies(unit.Actor.Team, current.Focus, current.TargetRadius, spatialCandidates);
            for (int i = 0; i < spatialCandidates.Count; i++)
            {
                CharacterActor candidate = spatialCandidates[i];
                if (!duty.IsTarget(unit, candidate)) continue;
                float distance = unit.SqrDistanceTo(candidate);
                if (distance >= topCandidates.WorstScore) continue;
                topCandidates.TryAdd(candidate, distance);
            }
            for (int i = 0; i < topCandidates.Count; i++)
            {
                CharacterActor candidate = topCandidates[i];
                if (unit.CanStrikeFromHere(candidate) || unit.CanReachInHold(candidate)) return candidate;
            }
            return null;
        }

        static bool IsPostCandidate(UnitCombatAI unit, CharacterActor candidate, bool limitDescent, float floorY)
        {
            CharacterActor actor = unit.Actor;
            if (!unit.IsNearPost(candidate) || !actor.IsEnemy(candidate) || !CombatPhysics.CanTarget(actor, candidate)) return false;
            return !limitDescent || HoldDescentRule.EndpointMayStayAbove(CombatPhysics.ReachPoint(candidate).y, floorY);
        }

        bool WasChecked(CharacterActor candidate)
        {
            for (int k = 0; k < topCandidates.Count; k++)
                if (ReferenceEquals(topCandidates[k], candidate)) return true;
            return false;
        }
    }
}
