using System.Collections.Generic;
using ProjectNeo.Combat;
using ProjectNeo.Stats;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Siege
{
    /// <summary>
    /// <see cref="SiegeAttackerBrain"/>의 사다리 운반(SIEGE-37). 들고 나온 사다리를 성벽 빈틈 자리로 가져가 내려놓고,
    /// 떨어진 사다리를 주워 든다. 든 동안은 느리게 걷는다.
    /// </summary>
    sealed class SiegeLadderCarrier
    {
        // 걸 자리를 고를 때 길찾기로 확인하는 상위 후보 수.
        const int SlotPathChecks = 4;
        static readonly LadderSlotCatalog slotCatalog = new LadderSlotCatalog();
        static readonly List<Vector3> takenTops = new List<Vector3>();
        static float[] slotScores = new float[0];
        static bool[] slotChecked = new bool[0];

        // 들고 가는 사다리, 주우러 가는 떨어진 사다리, 가는 중인 걸 자리.
        SiegeLadder carried;
        SiegeLadder pickup;
        LadderSlot carrySlot;
        bool hasCarrySlot;
        readonly object carrySpeedSource = new object();
        bool carrySpeedApplied;

        /// <summary>모든 운반병이 함께 쓰는 빈틈 자리 목록을 다음 고르기에서 다시 만든다.</summary>
        internal static void InvalidateSlots() => slotCatalog.Invalidate();

        internal SiegeLadder Carried => carried;
        internal SiegeLadder Pickup => pickup;

        internal bool TryGetSlot(out LadderSlot slot)
        {
            slot = carrySlot;
            return carried != null && hasCarrySlot;
        }

        /// <summary>고른 걸 자리 밑에 닿았는지.</summary>
        internal bool IsAtSlot(SiegeAttackerBrain brain) => hasCarrySlot
            && SiegeAttackerBrain.FlatDistance(brain.transform.position, carrySlot.BasePoint) <= brain.Settings.LadderUseRadius;

        /// <summary>주우러 가는 사다리에 닿았는지.</summary>
        internal bool IsAtPickup(SiegeAttackerBrain brain) => pickup != null
            && SiegeAttackerBrain.FlatDistance(brain.transform.position, pickup.LoosePosition) <= brain.Settings.LadderUseRadius;

        internal void Give(SiegeLadder ladderToCarry)
        {
            carried = ladderToCarry;
            hasCarrySlot = false;
        }

        /// <summary>판에 나올 때 넘겨받은 사다리를 든다.</summary>
        internal void TakeUp(SiegeAttackerBrain brain)
        {
            if (carried == null) return;
            if (carried.Carrier != brain)
            {
                if (!carried.gameObject.activeSelf) carried.gameObject.SetActive(true);
                if (!carried.Lift(brain)) { carried = null; return; }
            }
            ApplyCarrySpeed(brain, true);
        }

        void ApplyCarrySpeed(SiegeAttackerBrain brain, bool carrying)
        {
            carrySpeedApplied = false;
            CharacterActor actor = brain.Actor;
            if (actor == null || actor.Stats == null) return;
            actor.Stats.RemoveModifiersFrom(carrySpeedSource);
            if (!carrying) return;
            carrySpeedApplied = true;
            SiegeSettings settings = brain.Settings;
            if (settings != null && settings.LadderCarrySpeedMultiplier < 1f)
                actor.Stats.AddModifier(StatModifier.Percent(StatType.MoveSpeed,
                    settings.LadderCarrySpeedMultiplier - 1f), carrySpeedSource);
        }

        internal void StopCarrying(SiegeAttackerBrain brain)
        {
            if (carried != null) carried.ClearClaim();
            carried = null;
            hasCarrySlot = false;
            ApplyCarrySpeed(brain, false);
        }

        /// <summary>판에서 빠지면(물러나 사라짐) 들고 있던 사다리도 함께 사라진다. 얼리기만 하면 그대로 둔다.</summary>
        internal void HideWithCarrier(SiegeAttackerBrain brain)
        {
            if (carried != null && !brain.gameObject.activeInHierarchy && carried.Carrier == brain)
                carried.gameObject.SetActive(false);
        }

        /// <summary>죽으면 든 사다리는 죽은 자리에 떨어진다. 다른 사다리 적이 주워 갈 수 있다.</summary>
        internal void DropOnDeath(SiegeAttackerBrain brain)
        {
            if (carried != null) carried.DropLoose(brain);
            StopCarrying(brain);
        }

        internal void Decide(SiegeAttackerBrain brain)
        {
            UnitCombatAI ai = brain.Ai;
            if (!carried.IsLoose || carried.Carrier != brain)
            {
                StopCarrying(brain);
                brain.CurrentMode = SiegeAttackerBrain.Mode.Deciding;
                brain.Think = 0f;
                return;
            }
            // 활성화 순서상 능력치가 늦게 만들어질 수 있어 판단마다 느린 걸음을 다시 건다(같은 출처라 겹치지 않는다).
            if (!carrySpeedApplied) ApplyCarrySpeed(brain, true);
            brain.CurrentMode = SiegeAttackerBrain.Mode.Carrying;
            if (!TryChooseSlot(brain, out LadderSlot slot))
            {
                // 걸 자리가 없으면(모두 찼거나 닿지 않음) 든 채로 기다린다. 자리가 나면 다음 판단에서 간다.
                carried.ClearClaim();
                hasCarrySlot = false;
                if (ai.Directive != UnitDirective.Hold) ai.SetDirective(UnitDirective.Hold);
                return;
            }
            if (!hasCarrySlot || !slot.SameAs(carrySlot))
            {
                carrySlot = slot;
                hasCarrySlot = true;
                carried.Claim(slot);
                ai.SetDirective(UnitDirective.Move, slot.BasePoint);
            }
            if (SiegeAttackerBrain.FlatDistance(brain.transform.position, slot.BasePoint) > brain.Settings.LadderUseRadius)
            {
                if (ai.Directive != UnitDirective.Move) ai.SetDirective(UnitDirective.Move, slot.BasePoint);
                return;
            }
            // 자리에 닿았다: 사다리를 성벽 쪽에 내려놓고, 바로 그 사다리를 세우러 간다.
            SiegeLadder placed = carried;
            StopCarrying(brain);
            if (!placed.PlaceAt(slot))
            {
                brain.CurrentMode = SiegeAttackerBrain.Mode.Deciding;
                brain.Think = 0f;
                return;
            }
            brain.Climber.Hold(brain, placed, Time.time);
            brain.CurrentMode = SiegeAttackerBrain.Mode.ToLadder;
            brain.Think = 0f;
        }

        /// <summary>
        /// 비어 있는 빈틈 자리 중 점수(거리·근처 사다리 수·위쪽 끝 수비병)가 좋은 순서로, 걸어서 닿는 첫 자리.
        /// 상위 후보가 모두 끝까지 닿지 않으면 가장 좋은 빈 자리. 다른 사다리(서 있거나 다른 운반병이 고른 자리)와 너무 가까운 자리는 뺀다.
        /// </summary>
        bool TryChooseSlot(SiegeAttackerBrain brain, out LadderSlot chosen)
        {
            chosen = default;
            SiegeSettings settings = brain.Settings;
            slotCatalog.Refresh(brain.World, settings, brain.Outward);
            var slots = slotCatalog.Slots;
            int count = slots.Count;
            if (count == 0) return false;
            CollectTakenTops(brain);
            if (slotScores.Length < count) { slotScores = new float[count]; slotChecked = new bool[count]; }
            Vector3 here = brain.transform.position;
            for (int i = 0; i < count; i++)
            {
                LadderSlot slot = slots[i];
                slotChecked[i] = false;
                if (!LadderSlotRules.IsFree(slot.TopPoint, takenTops, settings.LadderSlotSpacing))
                {
                    slotScores[i] = float.PositiveInfinity;
                    continue;
                }
                slotScores[i] = LadderSlotRules.Score(SiegeAttackerBrain.FlatDistance(here, slot.BasePoint),
                    LadderSlotRules.CountNearby(slot.TopPoint, takenTops, settings.LadderSlotCrowdRadius),
                    DefendersNear(brain, slot.TopPoint), hasCarrySlot && slot.SameAs(carrySlot),
                    settings.LadderSlotCrowdPenalty, settings.LadderDefenderPenalty);
            }
            NavMeshAgent agent = brain.Agent;
            NavMeshPath path = brain.Path;
            int fallback = -1;
            for (int checks = 0; checks < SlotPathChecks; checks++)
            {
                int index = LadderChoiceRules.NextBest(slotScores, slotChecked, count);
                if (index < 0) break;
                if (fallback < 0) fallback = index;
                slotChecked[index] = true;
                UnitCombatAI.Scheduler.RecordPathQuery(Time.frameCount);
                if (agent.CalculatePath(slots[index].BasePoint, path) && path.status == NavMeshPathStatus.PathComplete)
                {
                    chosen = slots[index];
                    return true;
                }
            }
            // 끝까지 닿는 자리가 없어도 가장 좋은 빈 자리 쪽으로 갈 수 있는 데까지 간다(전에 사다리가 없을 때 성문 쪽으로 가던 것처럼).
            // 가까워지면 다음 판단에서 다시 고른다.
            if (fallback < 0) return false;
            chosen = slots[fallback];
            return true;
        }

        void CollectTakenTops(SiegeAttackerBrain brain)
        {
            takenTops.Clear();
            IReadOnlyList<SiegeLadder> list = brain.Ladders;
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                SiegeLadder other = list[i];
                if (other == null || other == carried) continue;
                if (other.HasWall) takenTops.Add(other.TopPoint);
                else if (other.TryGetClaimedSlot(out LadderSlot claimed)) takenTops.Add(claimed.TopPoint);
            }
        }

        static int DefendersNear(SiegeAttackerBrain brain, Vector3 top)
        {
            SiegeSettings settings = brain.Settings;
            List<CharacterActor> spatialCandidates = brain.SpatialCandidates;
            CombatSpatialIndex.QueryTeam(CombatTeam.Allied, top, settings.LadderBlockRadius, spatialCandidates);
            int count = 0;
            for (int i = 0; i < spatialCandidates.Count; i++)
            {
                CharacterActor defender = spatialCandidates[i];
                if (defender == null || defender.Health == null || defender.Health.IsDead) continue;
                if (Mathf.Abs(defender.transform.position.y - top.y) <= settings.LadderHeightTolerance) count++;
            }
            return count;
        }

        /// <summary>
        /// 떨어진 사다리를 주우러 가거나 줍는다. 그 일을 하는 중이면 true. 이미 사다리 밑에 있거나 세우는·오르는 중이면 줍지 않는다.
        /// </summary>
        internal bool DecidePickup(SiegeAttackerBrain brain)
        {
            SiegeAttackerBrain.Mode mode = brain.CurrentMode;
            if (mode == SiegeAttackerBrain.Mode.Raising || mode == SiegeAttackerBrain.Mode.Climbing) return false;
            UnitCombatAI ai = brain.Ai;
            SiegeSettings settings = brain.Settings;
            if (pickup != null && !pickup.IsFreeToPickUp(brain)) ReleasePickup(brain);
            if (pickup == null)
            {
                SiegeLadder held = brain.Climber.Current;
                if (held != null && SiegeAttackerBrain.FlatDistance(brain.transform.position, held.BasePoint)
                    <= settings.LadderUseRadius) return false;
                SiegeLadder found = NearestLooseLadder(brain);
                if (found == null || !found.TryClaimPickup(brain)) return false;
                brain.Climber.Leave(brain);
                pickup = found;
                brain.CurrentMode = SiegeAttackerBrain.Mode.ToPickup;
                ai.SetDirective(UnitDirective.Move, PickupPoint(pickup));
                return true;
            }
            if (SiegeAttackerBrain.FlatDistance(brain.transform.position, pickup.LoosePosition) > settings.LadderUseRadius)
            {
                brain.CurrentMode = SiegeAttackerBrain.Mode.ToPickup;
                if (ai.Directive != UnitDirective.Move) ai.SetDirective(UnitDirective.Move, PickupPoint(pickup));
                return true;
            }
            SiegeLadder lifted = pickup;
            pickup = null;
            if (!lifted.Lift(brain)) { lifted.ReleasePickup(brain); return false; }
            carried = lifted;
            hasCarrySlot = false;
            ApplyCarrySpeed(brain, true);
            Decide(brain);
            return true;
        }

        SiegeLadder NearestLooseLadder(SiegeAttackerBrain brain)
        {
            IReadOnlyList<SiegeLadder> list = brain.Ladders;
            if (list == null) return null;
            SiegeLadder best = null;
            float bestDistance = brain.Settings.LadderPickupRadius * brain.Settings.LadderPickupRadius;
            Vector3 here = brain.transform.position;
            for (int i = 0; i < list.Count; i++)
            {
                SiegeLadder candidate = list[i];
                if (candidate == null || !candidate.isActiveAndEnabled || !candidate.IsFreeToPickUp(brain)) continue;
                Vector3 offset = candidate.LoosePosition - here;
                offset.y = 0f;
                float distance = offset.sqrMagnitude;
                if (distance > bestDistance) continue;
                bestDistance = distance;
                best = candidate;
            }
            return best;
        }

        static Vector3 PickupPoint(SiegeLadder loose) =>
            NavMesh.SamplePosition(loose.LoosePosition, out NavMeshHit hit, 2f, NavMesh.AllAreas) ? hit.position : loose.LoosePosition;

        internal void ReleasePickup(SiegeAttackerBrain brain)
        {
            if (pickup != null) pickup.ReleasePickup(brain);
            pickup = null;
        }
    }
}
