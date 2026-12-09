using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 근접 위협 후퇴(COMBAT-14, COMBAT-16). 원거리 <see cref="UnitCombatAI"/>가 위협 반경 안의 근접 적을 바로 대상으로 삼고,
    /// 물러날 공간이 있으면 짧게 물러난다. 시간·대기 상태는 순수 규칙 <see cref="RangedFallbackState"/>가 든다.
    /// </summary>
    sealed class UnitRangedFallback
    {
        readonly RangedFallbackState state = new RangedFallbackState();

        internal bool IsActive => state.IsActive;
        internal void TickCooldown(float deltaTime) => state.TickCooldown(deltaTime);
        /// <summary>후퇴를 멈춘다. 대기 시간은 남긴다(곧바로 다시 물러나지 않게).</summary>
        internal void Cancel() => state.Cancel();

        internal static bool IsMeleeThreat(UnitCombatAI unit, CharacterActor other) => other != null && other.Profile != null
            && RangedMeleeThreatRules.IsMeleeThreat(unit.IsRangedUnit, other.Profile.AttackKind == AttackKind.Melee,
                unit.SqrDistanceTo(other), unit.Settings.RangedMeleeThreatRadius);

        static bool IsEnabledFor(UnitCombatAI unit) =>
            unit.IsRangedUnit && !unit.IsRetaliationSuppressed && unit.Settings.RangedMeleeThreatRadius > 0f;

        /// <summary>판단 주기에 근접 위협을 보고 후퇴를 시작한다. 물러나는 동안 true(이번 프레임의 나머지 판단을 건너뛴다).</summary>
        internal bool UpdateMeleeThreat(UnitCombatAI unit, bool refreshed, bool holding)
        {
            if (!IsEnabledFor(unit)) return false;
            if (!refreshed || state.IsActive) return false;
            CharacterActor threat = FindMeleeThreat(unit);
            if (threat == null) return false;
            if (!ReferenceEquals(threat, unit.Target)) unit.SwitchTarget(threat, false);
            return TryBegin(unit, threat, holding);
        }

        /// <summary>
        /// 진행 중인 후퇴를 이어 간다. 판단 주기의 대상 갱신(접근 경로 적용)보다 먼저 불러야 후퇴 경로를 덮어쓰지 않는다.
        /// 후퇴 중이면 true(이번 프레임의 나머지 판단을 건너뛴다).
        /// </summary>
        internal bool Continue(UnitCombatAI unit)
        {
            if (!state.IsActive) return false;
            if (!IsEnabledFor(unit))
            {
                End(unit);
                return false;
            }
            NavMeshAgent agent = unit.Agent;
            bool timeLeft = state.Advance(Time.deltaTime);
            bool arrived = !agent.pathPending && agent.remainingDistance <= unit.Settings.ArrivalDistance;
            if (timeLeft && agent.hasPath && !arrived)
            {
                agent.stoppingDistance = 0f;
                agent.isStopped = false;
                agent.updateRotation = true;
                return true;
            }
            End(unit);
            // 후퇴를 마치면 바로 대상과 경로를 다시 본다.
            unit.DecisionRemaining = 0f;
            return false;
        }

        static CharacterActor FindMeleeThreat(UnitCombatAI unit)
        {
            CharacterActor actor = unit.Actor;
            List<CharacterActor> spatialCandidates = unit.SpatialCandidates;
            CharacterActor nearest = null;
            float nearestDistance = float.PositiveInfinity;
            CombatSpatialIndex.QueryEnemies(actor.Team, unit.transform.position, unit.Settings.RangedMeleeThreatRadius,
                spatialCandidates);
            for (int i = 0; i < spatialCandidates.Count; i++)
            {
                CharacterActor candidate = spatialCandidates[i];
                if (!IsMeleeThreat(unit, candidate)) continue;
                float distance = unit.SqrDistanceTo(candidate);
                if (distance >= nearestDistance || !actor.IsEnemy(candidate) || !CombatPhysics.CanTarget(actor, candidate)
                    || !unit.CanStrikeFromHere(candidate)) continue;
                nearestDistance = distance;
                nearest = candidate;
            }
            return nearest;
        }

        bool TryBegin(UnitCombatAI unit, CharacterActor threat, bool holding)
        {
            UnitAISettings settings = unit.Settings;
            CharacterActor actor = unit.Actor;
            if (settings.RangedFallbackDistance <= 0f || state.IsCoolingDown || actor.IsAttacking
                || actor.IsOnLadder) return false;
            Vector3 self = unit.transform.position;
            Vector3 threatPosition = threat.transform.position;
            // 정반대 방향부터 ±45°, ±90° 순서로 찾아 성벽 통로에서는 통로를 따라 비켜선다(COMBAT-16).
            for (int i = 0; i < RangedMeleeThreatRules.FallbackCandidateCount; i++)
            {
                Vector3 point = RangedMeleeThreatRules.FallbackPoint(self, threatPosition, -unit.transform.forward,
                    settings.RangedFallbackDistance, RangedMeleeThreatRules.FallbackAngle(i));
                if (TryFallbackPath(unit, self, threatPosition, point, holding)) return Start(unit);
            }
            // 어느 쪽에도 물러날 곳이 없으면 RangedFallbackCooldown 동안 서서 쏜다(판단 주기마다 길찾기를 하지 않게).
            state.StartCooldown(settings.RangedFallbackCooldown);
            return false;
        }

        // 후보 지점이 쓸 수 있으면 unit.Path에 경로를 담고 true. 같은 층, 위협에서 더 멀어짐, 자리 지키기 거리,
        // 짧은 경로, HoldMaxDescent 아래로 내려가지 않음을 모두 만족해야 한다.
        static bool TryFallbackPath(UnitCombatAI unit, Vector3 self, Vector3 threatPosition, Vector3 point, bool holding)
        {
            UnitAISettings settings = unit.Settings;
            NavMeshAgent agent = unit.Agent;
            NavMeshPath path = unit.Path;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 1f, filter)) return false;
            if (!RangedMeleeThreatRules.AllowsFallback(self, hit.position, settings.MeleeSlotLevelTolerance, holding,
                    unit.HoldPost, settings.RangedFallbackHoldLeash)) return false;
            if (!RangedMeleeThreatRules.IncreasesSeparation(self, threatPosition, hit.position)) return false;
            if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            if (!RangedMeleeThreatRules.IsShortPath(UnitCombatAI.CalculatePathLength(path), Vector3.Distance(self, hit.position), 2f))
                return false;
            float floor = (holding ? unit.HoldPost.y : self.y) - settings.HoldMaxDescent;
            return settings.HoldMaxDescent <= 0f || HoldDescentRule.StaysAbove(path.corners, floor);
        }

        bool Start(UnitCombatAI unit)
        {
            NavMeshAgent agent = unit.Agent;
            agent.stoppingDistance = 0f;
            agent.SetPath(unit.Path);
            agent.isStopped = false;
            agent.updateRotation = true;
            state.Begin(unit.Settings.RangedFallbackMaxSeconds);
            unit.ReturningToPost = false;
            return true;
        }

        void End(UnitCombatAI unit)
        {
            NavMeshAgent agent = unit.Agent;
            state.Finish(unit.Settings.RangedFallbackCooldown);
            if (agent.enabled && agent.isOnNavMesh && agent.hasPath) agent.ResetPath();
        }
    }
}
