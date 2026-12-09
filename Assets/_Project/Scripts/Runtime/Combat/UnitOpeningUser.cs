using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 마치콜레이션 구멍 쓰기(SIEGE-12). 중지 중인 원거리 <see cref="UnitCombatAI"/>가 쏠 대상이 없을 때, 근처 빈 구멍 아래에
    /// 적이 있으면 그 구멍으로 가서 선다. 서면 아래 적이 보여 평소 공격 분기에서 쏜다. 아래에 적이 없어지면 구멍을 놓는다.
    /// </summary>
    sealed class UnitOpeningUser
    {
        const float LevelTolerance = 1.5f;

        ShotOpening opening;
        readonly List<MachicolationCandidate> candidates = new List<MachicolationCandidate>();
        readonly List<int> order = new List<int>();

        /// <summary>지금 쓰러 가거나 쓰고 있는 구멍. 없으면 null.</summary>
        internal ShotOpening Current => opening;

        /// <summary>구멍으로 가는 중이거나 구멍에 서 있으면 true(이번 프레임의 나머지 판단을 건너뛴다).</summary>
        internal bool Update(UnitCombatAI unit, bool refreshed)
        {
            CharacterActor actor = unit.Actor;
            NavMeshAgent agent = unit.Agent;
            if (opening != null && refreshed
                && MachicolationRules.ShouldRelease(opening.isActiveAndEnabled, opening.HasEnemyBelow(actor)))
                Release(unit);
            if (opening != null && !opening.isActiveAndEnabled) Release(unit);
            // 원경(LOD 2)이거나 분대 슬립 상태에서는 새 마치콜레이션 구멍 길찾기를 생략한다(PERF-ai-lod, BUG-ai-core-defects).
            if (opening == null && refreshed && !unit.IsSquadNeighborhoodClear && unit.LodTier != AILodTier.Lod2) Claim(unit);
            if (opening == null) return false;
            if (opening.IsAtStand(unit.transform.position))
            {
                if (agent.hasPath) agent.ResetPath();
                agent.isStopped = true;
                agent.updateRotation = false;
                unit.ReturningToPost = false;
                return true;
            }
            agent.updateRotation = true;
            agent.isStopped = actor.IsAttacking;
            if (refreshed || !agent.hasPath) agent.SetDestination(opening.StandPoint);
            return true;
        }

        void Claim(UnitCombatAI unit)
        {
            var all = ShotOpening.Active;
            if (all.Count == 0) return;
            CharacterActor actor = unit.Actor;
            NavMeshAgent agent = unit.Agent;
            NavMeshPath path = unit.Path;
            UnitAISettings settings = unit.Settings;
            Vector3 post = unit.HoldPost;
            candidates.Clear();
            float radius = 0f;
            foreach (ShotOpening candidate in all)
            {
                bool usable = candidate.CanBeUsedBy(actor);
                Vector3 offset = candidate.StandPoint - post;
                bool sameLevel = Mathf.Abs(offset.y) <= LevelTolerance;
                offset.y = 0f;
                radius = Mathf.Max(radius, candidate.SearchRadius);
                // 반경 밖이거나 쓸 수 없는 구멍은 아래 적을 세지 않는다(비싼 검사를 줄인다).
                bool near = usable && sameLevel && offset.sqrMagnitude <= candidate.SearchRadius * candidate.SearchRadius;
                candidates.Add(new MachicolationCandidate(offset.sqrMagnitude, sameLevel,
                    near && candidate.IsFreeFor(unit), near && candidate.HasEnemyBelow(actor)));
            }
            MachicolationRules.Rank(candidates, radius, order);
            foreach (int index in order)
            {
                ShotOpening candidate = all[index];
                if (!agent.CalculatePath(candidate.StandPoint, path) || path.status != NavMeshPathStatus.PathComplete
                    || (settings.HoldMaxDescent > 0f
                        && !HoldDescentRule.StaysAbove(path.corners, post.y - settings.HoldMaxDescent))) continue;
                opening = candidate;
                opening.Claim(unit);
                agent.SetPath(path);
                return;
            }
        }

        internal void Release(UnitCombatAI unit)
        {
            if (opening != null) opening.Release(unit);
            opening = null;
        }
    }
}
