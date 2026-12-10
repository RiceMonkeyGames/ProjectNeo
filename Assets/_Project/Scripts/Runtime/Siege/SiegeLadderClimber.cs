using System.Collections.Generic;
using ProjectNeo.Combat;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Siege
{
    /// <summary>
    /// <see cref="SiegeAttackerBrain"/>의 사다리 고르기·세우기·오르기(SIEGE-17). 붙든 사다리, 후보별 점수와 닿는지 기록,
    /// 막힘 판정, 오르는 진행도를 든다. 걸어서 닿는 사다리가 없으면 성문으로 넘긴다.
    /// </summary>
    sealed class SiegeLadderClimber
    {
        SiegeLadder ladder;
        // 후보별 점수·확인 여부, 막혀서 포기한 시각, 길찾기로 닿는지와 그 결과를 구한 길찾기 판.
        float[] ladderScores;
        bool[] ladderChecked;
        float[] ladderAvoidUntil;
        int[] ladderReachKeys;
        bool[] ladderReachable;
        readonly LadderStallTracker ladderStall = new LadderStallTracker();
        float lastRaiseProgress;
        int seenToppleCount;
        Vector3 climbStart;
        float climbProgress;

        /// <summary>지금 붙든 사다리. 없으면 null.</summary>
        internal SiegeLadder Current => ladder;

        /// <summary>사다리 목록이 바뀌었다. 다음 고르기에서 후보 기록을 새로 만든다.</summary>
        internal void ForgetChoices() => ladderScores = null;

        internal void Decide(SiegeAttackerBrain brain)
        {
            SiegeSettings settings = brain.Settings;
            UnitCombatAI ai = brain.Ai;
            float now = Time.time;
            // 붙들던 사다리가 쓰러졌으면 놓고 처음부터 다시 고른다(SIEGE-17). 밑에 몰려 있던 인원이 다른 사다리로 흩어진다.
            if (ladder != null && ladder.State.ToppleCount != seenToppleCount) Leave(brain);
            // 가까이 떨어진 사다리가 있으면 먼저 주워 든다(SIEGE-37).
            if (brain.Carrier.DecidePickup(brain)) return;
            SiegeLadder best = Choose(brain, now);
            if (best == null)
            {
                // 걸어서 닿는 사다리가 하나도 없으면 멈춰 서지 않고 성문으로 간다.
                Leave(brain);
                brain.Striker.DecideGate(brain);
                return;
            }
            if (best != ladder)
            {
                Hold(brain, best, now);
                ai.SetDirective(UnitDirective.Move, ladder.BasePoint);
                brain.CurrentMode = SiegeAttackerBrain.Mode.ToLadder;
                return;
            }
            if (brain.CurrentMode == SiegeAttackerBrain.Mode.Raising && ladder.IsRaiser(brain)
                && ladder.State.Phase != LadderPhase.Up) return;
            float distance = SiegeAttackerBrain.FlatDistance(brain.transform.position, ladder.BasePoint);
            // 다가가지도 못하고 사다리 일(세우기·오르기)도 진행되지 않으면 막힌 것으로 보고 잠시 피한다(SIEGE-17).
            bool advanced = ladder.State.HasClimber || ladder.State.RaiseProgress > lastRaiseProgress + 0.0001f;
            lastRaiseProgress = ladder.State.RaiseProgress;
            ladderStall.Observe(now, distance, advanced);
            if (ladderStall.IsStalled(now, settings.LadderStallSeconds))
            {
                int index = IndexOf(brain, ladder);
                if (index >= 0 && ladderAvoidUntil != null) ladderAvoidUntil[index] = now + settings.LadderAvoidSeconds;
                Leave(brain);
                brain.Think = 0f;
                return;
            }
            if (distance > settings.LadderUseRadius)
            {
                // 밀려났거나 아직 가는 중이다.
                if (ai.Directive != UnitDirective.Move) ai.SetDirective(UnitDirective.Move, ladder.BasePoint);
                brain.CurrentMode = SiegeAttackerBrain.Mode.ToLadder;
                return;
            }
            if (ladder.State.Phase == LadderPhase.Up)
            {
                if (ladder.TryBeginClimb(brain)) BeginClimb(brain);
                else Wait(brain);
            }
            else if (ladder.TryRaise(brain))
            {
                brain.CurrentMode = SiegeAttackerBrain.Mode.Raising;
                if (ai.Directive != UnitDirective.Hold) ai.SetDirective(UnitDirective.Hold);
            }
            else Wait(brain);
        }

        /// <summary>
        /// 이 사다리를 붙든다(고른 사다리, 또는 운반병이 방금 내려놓은 사다리). 이전 사다리는 놓고, 쓰러짐·세우기·막힘 기록을 새로 잡는다.
        /// </summary>
        internal void Hold(SiegeAttackerBrain brain, SiegeLadder next, float now)
        {
            Leave(brain);
            ladder = next;
            ladder.Join(brain);
            seenToppleCount = ladder.State.ToppleCount;
            lastRaiseProgress = ladder.State.RaiseProgress;
            ladderStall.Reset(now, SiegeAttackerBrain.FlatDistance(brain.transform.position, ladder.BasePoint));
        }

        // 한 명이 다 오를 때까지 나머지는 사다리 밑에서 기다린다.
        static void Wait(SiegeAttackerBrain brain)
        {
            brain.CurrentMode = SiegeAttackerBrain.Mode.ToLadder;
            if (brain.Ai.Directive != UnitDirective.Hold) brain.Ai.SetDirective(UnitDirective.Hold);
        }

        /// <summary>
        /// 점수(거리·몰린 인원·이미 고른 사다리·막혀서 피하는 사다리)가 좋은 순서로, 걸어서 사다리 밑에 닿고
        /// 다 오른 뒤 내려설 성벽 위 자리가 있는 첫 사다리(SIEGE-17). 없으면 null.
        /// </summary>
        SiegeLadder Choose(SiegeAttackerBrain brain, float now)
        {
            IReadOnlyList<SiegeLadder> list = brain.Ladders;
            if (list == null || list.Count == 0) return null;
            SiegeSettings settings = brain.Settings;
            EnsureBuffers(brain);
            int count = list.Count;
            for (int i = 0; i < count; i++)
            {
                SiegeLadder candidate = list[i];
                ladderChecked[i] = false;
                if (candidate == null || !candidate.HasWall) { ladderScores[i] = float.PositiveInfinity; continue; }
                bool current = candidate == ladder;
                ladderScores[i] = LadderChoiceRules.Score(Vector3.Distance(brain.transform.position, candidate.BasePoint),
                    candidate.Crowd - (current ? 1 : 0), current, ladderAvoidUntil[i] > now,
                    settings.LadderCrowdPenalty, settings.LadderAvoidPenalty,
                    candidate.State.Phase == LadderPhase.Up, candidate.DefendersAtTop,
                    settings.LadderRaisedBonus, settings.LadderDefenderPenalty);
            }
            int key = ReachKey(brain);
            int index;
            while ((index = LadderChoiceRules.NextBest(ladderScores, ladderChecked, count)) >= 0)
            {
                ladderChecked[index] = true;
                if (IsReachable(brain, index, key)) return list[index];
            }
            return null;
        }

        // 운반병이 사다리를 들고 나오면 목록이 늘어난다(SIEGE-37). 사다리는 전투 중에 목록에서 빠지지 않으므로
        // 번호가 바뀌지 않고, 늘어난 만큼만 새 칸을 붙이고 기존 기록(피하는 시각·닿는지)은 그대로 둔다.
        void EnsureBuffers(SiegeAttackerBrain brain)
        {
            int count = brain.Ladders.Count;
            if (ladderScores != null && ladderScores.Length == count) return;
            int kept = ladderScores != null ? Mathf.Min(ladderScores.Length, count) : 0;
            System.Array.Resize(ref ladderScores, count);
            System.Array.Resize(ref ladderChecked, count);
            System.Array.Resize(ref ladderAvoidUntil, count);
            System.Array.Resize(ref ladderReachKeys, count);
            System.Array.Resize(ref ladderReachable, count);
            for (int i = kept; i < count; i++) { ladderReachKeys[i] = int.MinValue; ladderAvoidUntil[i] = 0f; }
        }

        static int IndexOf(SiegeAttackerBrain brain, SiegeLadder target)
        {
            IReadOnlyList<SiegeLadder> list = brain.Ladders;
            if (list == null || target == null) return -1;
            for (int i = 0; i < list.Count; i++) if (list[i] == target) return i;
            return -1;
        }

        // 길찾기 메시가 바뀌거나 땅·성벽 위를 오가면 닿는지 다시 구한다. 그 밖에는 사다리마다 한 번만 구한다.
        static int ReachKey(SiegeAttackerBrain brain) => brain.World.NavigationRevision * 2
            + (brain.HeightAboveGround(brain.transform.position) < SiegeAttackerBrain.WallTopMinimumHeight ? 1 : 0);

        bool IsReachable(SiegeAttackerBrain brain, int index, int key)
        {
            if (ladderReachKeys[index] == key) return ladderReachable[index];
            SiegeSettings settings = brain.Settings;
            NavMeshAgent agent = brain.Agent;
            NavMeshPath path = brain.Path;
            SiegeLadder candidate = brain.Ladders[index];
            bool reachable = false;
            Vector3 basePoint = candidate.BasePoint, topPoint = candidate.TopPoint;
            if (NavMesh.SamplePosition(basePoint, out NavMeshHit foot, settings.LadderUseRadius, agent.areaMask)
                && Mathf.Abs(foot.position.y - basePoint.y) <= settings.LadderHeightTolerance
                // 다 오른 뒤 내려설 곳이 없으면 오르기만 하고 떨어진다(UpdateClimb과 같은 기준).
                && NavMesh.SamplePosition(topPoint, out NavMeshHit top, 1.5f, NavMesh.AllAreas)
                && Mathf.Abs(top.position.y - topPoint.y) <= settings.LadderHeightTolerance)
            {
                UnitCombatAI.Scheduler.RecordPathQuery(Time.frameCount);
                reachable = agent.CalculatePath(foot.position, path) && path.status == NavMeshPathStatus.PathComplete;
            }
            ladderReachKeys[index] = key;
            ladderReachable[index] = reachable;
            return reachable;
        }

        void BeginClimb(SiegeAttackerBrain brain)
        {
            brain.CurrentMode = SiegeAttackerBrain.Mode.Climbing;
            climbProgress = 0f;
            climbStart = brain.transform.position;
            ReportClimb(brain, 0f);
            brain.Ai.enabled = false;
            brain.Agent.enabled = false;
        }

        internal void UpdateClimb(SiegeAttackerBrain brain)
        {
            if (brain.Actor.IsMovementLocked) { ReportClimb(brain, 0f); FollowTilt(brain); return; }
            if (ladder == null) { Drop(brain); return; }
            if (ladder.State.PushProgress > 0f) { ReportClimb(brain, 0f); FollowTilt(brain); return; }
            float before = brain.transform.position.y;
            climbProgress += Time.deltaTime / ladder.ClimbSeconds;
            FollowTilt(brain);
            ReportClimb(brain, Time.deltaTime > 0f ? (brain.transform.position.y - before) / Time.deltaTime : 0f);
            brain.Face(-ladder.OutwardWorld);
            if (climbProgress < 1f) return;
            if (!NavMesh.SamplePosition(ladder.TopPoint, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)
                || Mathf.Abs(hit.position.y - ladder.TopPoint.y) > brain.Settings.LadderHeightTolerance)
            {
                Drop(brain);
                return;
            }
            UnitCombatAI ai = brain.Ai;
            brain.transform.position = hit.position;
            brain.Agent.enabled = true;
            ai.enabled = true;
            Leave(brain);
            ai.SetRetaliationSuppressed(false);
            ai.SetDirective(UnitDirective.Engage);
            brain.CurrentMode = SiegeAttackerBrain.Mode.Deciding;
            brain.Think = 0f;
        }

        // 오르기 외형(ART-11)에 세로 속도와 성벽 쪽 방향을 알린다. 판정에는 쓰지 않는다.
        void ReportClimb(SiegeAttackerBrain brain, float verticalSpeed)
        {
            if (ladder != null) brain.Actor.SetLadderClimb(verticalSpeed, -ladder.OutwardWorld);
        }

        /// <summary>등반 진행도는 유지하면서 현재 사다리 기울기를 따라간다.</summary>
        internal void FollowTilt(SiegeAttackerBrain brain)
        {
            if (ladder == null || brain.CurrentMode != SiegeAttackerBrain.Mode.Climbing) return;
            // 대부분의 시간은 사다리를 오르고, 마지막에 성벽 위로 넘어간다.
            const float onLadder = 0.85f;
            Vector3 raisedPosition = climbProgress < onLadder
                ? Vector3.Lerp(climbStart, ladder.EdgePoint, climbProgress / onLadder)
                : Vector3.Lerp(ladder.EdgePoint, ladder.TopPoint, (climbProgress - onLadder) / (1f - onLadder));
            brain.transform.position = ladder.FollowTilt(raisedPosition);
        }

        /// <summary>사다리에서 떨어진다. 사다리가 쓰러지는 방향으로 떨어지고 낙하 피해를 받는다.</summary>
        internal void Drop(SiegeAttackerBrain brain)
        {
            Vector3 fallVelocity = Vector3.zero;
            if (ladder != null && ladder.TryGetFallMotion(brain.transform.position, out Vector3 separatedPosition,
                    out Vector3 outwardVelocity))
            {
                brain.transform.position = separatedPosition;
                fallVelocity = outwardVelocity;
            }
            Leave(brain);
            brain.Ai.enabled = true;
            brain.CurrentMode = SiegeAttackerBrain.Mode.Falling;
            UnitFallController fall = brain.Fall;
            if (fall != null) fall.BeginFall(true, fallVelocity);
            else
            {
                // 낙하 부품이 없으면 사다리 밑으로 되돌린다.
                brain.transform.position = climbStart;
                brain.Agent.enabled = true;
            }
        }

        /// <summary>붙든 사다리를 놓는다.</summary>
        internal void Leave(SiegeAttackerBrain brain)
        {
            if (ladder != null) ladder.Leave(brain);
            ladder = null;
            ladderStall.Stop();
        }
    }
}
