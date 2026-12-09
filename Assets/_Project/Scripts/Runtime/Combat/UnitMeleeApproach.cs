using System.Collections.Generic;
using ProjectNeo.Stats;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 근접 자리 접근(COMBAT-12). 근접 <see cref="UnitCombatAI"/>는 대상 둘레의 링 자리를 맡아 그곳으로 가고,
    /// 쓸 자리가 없으면 예전처럼 대상 중심으로 간다. 자리 표는 <see cref="UnitCombatAI.MeleeSlots"/>가 모든 유닛에 하나다.
    /// </summary>
    sealed class UnitMeleeApproach
    {
        const int SlotPathTries = 3;

        /// <summary>자리 표의 맡은 자리가 아직 유효한지(맡은 유닛이 켜져 있고, 살아 있고, 대상이 그대로).</summary>
        internal static readonly System.Func<UnitCombatAI, object, bool> ClaimStillValid = (unit, target) =>
            unit != null && unit.isActiveAndEnabled && ReferenceEquals(unit.Target, target)
            && unit.Actor != null && unit.Actor.Health != null && !unit.Actor.Health.IsDead;

        readonly List<int> slotOrder = new List<int>();
        NavMeshPath slotPath;

        /// <summary>
        /// 대상에게 가는 길을 적용한다. unit.Path에는 대상 중심까지의 길이 이미 들어 있다(CanReach/CanReachInHold).
        /// </summary>
        internal void Apply(UnitCombatAI unit, bool holdLimited)
        {
            int maxSlotTries = AILodRules.MeleeSlotTries(unit.LodTier, SlotPathTries);
            if (maxSlotTries > 0 && unit.Settings.MeleeSlots && unit.Actor.Profile.AttackKind == AttackKind.Melee
                && unit.Target != null && TryPathToSlot(unit, holdLimited, maxSlotTries)) return;
            UnitCombatAI.MeleeSlots.Release(unit);
            unit.Agent.SetPath(unit.Path);
        }

        /// <summary>맡은 근접 자리로 아직 가는 중인지. 길이 없거나 도착 거리 안이면 아니다.</summary>
        internal static bool IsWalkingToSlot(UnitCombatAI unit)
        {
            NavMeshAgent agent = unit.Agent;
            return unit.Settings.MeleeSlots && unit.Actor.Profile.AttackKind == AttackKind.Melee
                && UnitCombatAI.MeleeSlots.TryGet(unit, unit.Target, out _, out _)
                && agent.hasPath && !agent.pathPending && agent.remainingDistance > unit.Settings.ArrivalDistance;
        }

        bool TryPathToSlot(UnitCombatAI unit, bool holdLimited, int maxSlotTries)
        {
            UnitAISettings settings = unit.Settings;
            CharacterActor actor = unit.Actor;
            CharacterActor target = unit.Target;
            MeleeSlotBoard<UnitCombatAI> board = UnitCombatAI.MeleeSlots;
            Vector3 center = CombatPhysics.ReachPoint(target);
            float inner = MeleeRingRules.InnerRadius(target.Profile.Radius, actor.Profile.Radius, settings.MeleeSlotGap,
                actor.Stats.GetValue(StatType.AttackRange));
            bool held = board.TryGet(unit, target, out int heldRing, out int heldIndex);
            // 판단 주기마다 링 하나에 길찾기는 몇 번만 한다(여러 근접 유닛이 동시에 판단해도 부담이 작게).
            for (int ring = MeleeRingRules.InnerRing; ring <= MeleeRingRules.OuterRing; ring++)
            {
                int tries = 0;
                float radius = MeleeRingRules.RingRadius(ring, inner, settings.MeleeOuterRingOffset);
                int count = MeleeRingRules.SlotCount(radius, settings.MeleeSlotSpacing);
                // 맡은 안쪽 자리는 그대로 쓴다. 바깥 자리를 맡았으면 안쪽 자리가 났는지 먼저 본다.
                if (held && heldRing == ring && heldIndex < count
                    && TrySlot(unit, center, radius, ring, heldIndex, count, holdLimited))
                    return true;
                MeleeRingRules.OrderByDistance(unit.transform.position, center, radius, count, slotOrder);
                foreach (int index in slotOrder)
                {
                    if (tries >= maxSlotTries) break;
                    if (held && heldRing == ring && heldIndex == index) continue;
                    if (board.IsTaken(target, ring, index, unit, ClaimStillValid)) continue;
                    tries++;
                    if (TrySlot(unit, center, radius, ring, index, count, holdLimited)) return true;
                }
            }
            return false;
        }

        bool TrySlot(UnitCombatAI unit, Vector3 center, float radius, int ring, int index, int count, bool holdLimited)
        {
            UnitAISettings settings = unit.Settings;
            NavMeshAgent agent = unit.Agent;
            Vector3 point = center + MeleeRingRules.SlotOffset(radius, index, count);
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(point, out NavMeshHit hit, settings.MeleeSlotSampleDistance, filter)
                || Mathf.Abs(hit.position.y - center.y) > settings.MeleeSlotLevelTolerance) return false;
            if (!AILodRules.UsesFullMeleeSlotPath(unit.LodTier))
            {
                // 중경(LOD 1)에서는 대상까지의 경로(path)가 이미 확인되었으므로 추가 CalculatePath 없이 자리를 배정한다(PERF-ai-lod).
                if (holdLimited && settings.HoldMaxDescent > 0f && hit.position.y < unit.HoldPost.y - settings.HoldMaxDescent)
                    return false;
                UnitCombatAI.MeleeSlots.Take(unit, unit.Target, ring, index);
                agent.SetDestination(hit.position);
                return true;
            }
            if (slotPath == null) slotPath = new NavMeshPath();
            UnitCombatAI.Scheduler.RecordPathQuery(Time.frameCount);
            if (!agent.CalculatePath(hit.position, slotPath) || slotPath.status != NavMeshPathStatus.PathComplete) return false;
            if (holdLimited && settings.HoldMaxDescent > 0f
                && !HoldDescentRule.StaysAbove(slotPath.corners, unit.HoldPost.y - settings.HoldMaxDescent)) return false;
            UnitCombatAI.MeleeSlots.Take(unit, unit.Target, ring, index);
            agent.SetPath(slotPath);
            return true;
        }
    }
}
