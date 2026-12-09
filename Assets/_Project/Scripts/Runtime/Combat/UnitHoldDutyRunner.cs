using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 중지 임무(SIEGE-31: 성벽 위 사다리 밀기·출구 길목). 중지 중인 <see cref="UnitCombatAI"/>가 자리 대신 맡은 곳으로 가서
    /// 그 둘레에 올라온 적만 상대한다. 지킬 자리는 바꾸지 않으므로 임무가 끝나면 그 자리로 돌아간다.
    /// </summary>
    sealed class UnitHoldDutyRunner
    {
        const float SampleDistance = 0.75f;
        const float SamePlaceTolerance = 0.1f;

        HoldDuty duty;
        bool active;
        bool returning;

        internal bool IsActive => active;
        internal HoldDuty Current => duty;

        /// <summary>임무를 조용히 지운다(지시 변경·사망·비활성화).</summary>
        internal void Reset()
        {
            active = false;
            returning = false;
        }

        /// <summary>
        /// 임무 자리가 NavMesh 위에 없거나, 걸어서 닿지 않거나, 허용 하강 높이 밑으로 내려가는 길이면 거절한다.
        /// 같은 자리의 임무를 다시 주면 길을 새로 찾지 않는다.
        /// </summary>
        internal bool TrySet(UnitCombatAI unit, HoldDuty next)
        {
            CharacterActor actor = unit.Actor;
            NavMeshAgent agent = unit.Agent;
            NavMeshPath path = unit.Path;
            UnitAISettings settings = unit.Settings;
            if (unit.Directive != UnitDirective.Hold || actor.IsOnLadder || actor.Health == null || actor.Health.IsDead
                || !agent.enabled || !agent.isOnNavMesh) return false;
            if (active && duty.SamePlace(next, SamePlaceTolerance)) return true;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(next.Point, out NavMeshHit hit, SampleDistance, filter)
                || Mathf.Abs(hit.position.y - next.Point.y) > SampleDistance) return false;
            UnitCombatAI.Scheduler.RecordPathQuery(Time.frameCount);
            if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            if (settings.HoldMaxDescent > 0f
                && !HoldDescentRule.StaysAbove(path.corners, unit.HoldPost.y - settings.HoldMaxDescent)) return false;
            duty = new HoldDuty(hit.position, next.FacePoint, next.Focus, next.TargetRadius, next.HeightTolerance);
            active = true;
            unit.ReleaseOpening();
            if (!ReferenceEquals(unit.Target, null) && !IsTarget(unit, unit.Target)) unit.Target = null;
            unit.ClearRetaliation();
            unit.ReturningToPost = false;
            returning = true;
            unit.Stall.Reset();
            unit.DecisionRemaining = 0f;
            agent.SetPath(path);
            agent.isStopped = actor.IsAttacking;
            return true;
        }

        /// <summary>임무를 끝낸다. 유닛은 평소 중지 행동으로 돌아가 자리로 돌아간다.</summary>
        internal void Clear(UnitCombatAI unit)
        {
            if (!active) return;
            active = false;
            returning = false;
            unit.ClearRetaliation();
            unit.Stall.Reset();
            unit.DecisionRemaining = 0f;
        }

        /// <summary>임무 중이고 other가 맡은 곳 둘레의, 사다리 위가 아닌 적인지.</summary>
        internal bool IsTarget(UnitCombatAI unit, CharacterActor other) => active && other != null
            && unit.Actor.IsEnemy(other) && !other.IsOnLadder && CombatPhysics.CanTarget(unit.Actor, other)
            && duty.Covers(other.transform.position);

        /// <summary>
        /// 임무 중 행동: 맡은 곳 둘레에 올라온 적만 상대하고, 없으면 임무 자리에 서서 맡은 곳을 바라본다.
        /// 그 밖의 적(성벽 아래, 멀리서 쏘는 적)은 대상으로 삼지 않는다.
        /// </summary>
        internal void Update(UnitCombatAI unit, UnitTargetFinder targets)
        {
            CharacterActor actor = unit.Actor;
            NavMeshAgent agent = unit.Agent;
            UnitAISettings settings = unit.Settings;
            bool refreshed = false;
            if (!ReferenceEquals(unit.Target, null) && !IsTarget(unit, unit.Target))
            {
                unit.Target = null;
                unit.ClearRetaliation();
                unit.DecisionRemaining = 0f;
            }
            if (unit.DecisionRemaining <= 0f)
            {
                unit.DecisionRemaining = unit.NextDecisionInterval();
                refreshed = true;
                if (unit.Target == null)
                {
                    unit.Target = targets.FindDutyTarget(unit, this);
                    if (unit.Target != null) unit.LockTarget();
                }
            }
            CharacterActor target = unit.Target;
            if (target != null && unit.CanStrikeFromHere(target))
            {
                agent.isStopped = true;
                agent.updateRotation = false;
                unit.Face(target);
                if (actor.CanAttack(target)) actor.TryAttack(target);
                returning = true;
                return;
            }
            agent.updateRotation = true;
            agent.isStopped = actor.IsAttacking;
            if (target != null)
            {
                unit.Stall.Reset();
                if (refreshed)
                {
                    if (unit.CanReachInHold(target)) unit.ApplyApproachPath(true);
                    else unit.Target = null;
                }
                if (unit.Target != null) { returning = true; return; }
            }
            // 임무 자리로 가기. 평소 자리 돌아가기와 같은 여유 거리·막힘 기준을 쓴다.
            Vector3 offset = duty.Point - unit.transform.position;
            offset.y = 0f;
            float away = offset.magnitude;
            if (!returning && away > settings.HoldReturnDistance)
            {
                returning = true;
                unit.Stall.Reset();
            }
            if (returning && (HoldDutyRules.HasArrived(unit.transform.position, duty.Point, settings.ArrivalDistance)
                || unit.HasArrivedAtPost(away)))
                returning = false;
            if (!returning)
            {
                if (agent.hasPath) agent.ResetPath();
                agent.isStopped = true;
                agent.updateRotation = false;
                unit.FacePoint(duty.FacePoint);
                return;
            }
            if (refreshed || !agent.hasPath) agent.SetDestination(duty.Point);
        }
    }
}
