using System.Collections.Generic;
using ProjectNeo.Combat;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Siege
{
    /// <summary>
    /// <see cref="SiegeAttackerBrain"/>의 돌격 판단(SIEGE-15). 걸어서 닿는 아군이 있는지, 성 밖 땅이면 근접 반경 안의 아군이나
    /// 돌파구(성 안·성벽 위 아군에게 닿는 길)가 있는지 본다. 근접 반경 돌격 여부와 돌파구를 처음 본 시각을 든다.
    /// </summary>
    sealed class SiegeAssaultFinder
    {
        // 근접 반경 때문에 돌격 중인지(풀림 반경을 쓴다), 궁수가 돌파구로 들어가기로 했는지.
        bool leashAssault;
        bool archerCommitted;
        // 이 공격자가 돌파구가 열린 것을 처음 본 시각. 없으면 -1.
        float breachSeenSince = -1f;

        /// <summary>근접 반경 안의 아군 때문에 돌격 중인지.</summary>
        internal bool LeashAssault { get => leashAssault; set => leashAssault = value; }
        /// <summary>돌파구가 열린 것을 보고 있는지.</summary>
        internal bool BreachSeen => breachSeenSince >= 0f;

        float LeashRadius(SiegeAttackerBrain brain) => SiegeAssaultRules.LeashRadius(
            brain.CurrentMode == SiegeAttackerBrain.Mode.Assault && leashAssault,
            brain.Settings.AssaultLeashRadius, brain.Settings.AssaultLeashReleaseRadius);

        /// <summary>
        /// 돌격 판단과 같은 기준으로 닿는 아군이 있는지. 성 안·성벽 위면 걸어서 닿는 아무 아군, 성 밖 땅이면
        /// 돌파구나 근접 반경 안의 성 밖 아군만 센다.
        /// </summary>
        internal bool CanReachAnyEnemy(SiegeAttackerBrain brain)
        {
            CastleFootprint castle = brain.Footprint();
            if (castle == null || !castle.HasCastle) return AnyReachableEnemy(brain, out _);
            Vector3 here = brain.transform.position;
            if (castle.IsInsideCastle(brain.CellOf(here)) || brain.HeightAboveGround(here) >= SiegeAttackerBrain.WallTopMinimumHeight)
                return AnyReachableEnemy(brain, out _);
            return TryReachableSortie(brain, castle, here, LeashRadius(brain), out _)
                || TryReachableBreach(brain, castle, here, out _);
        }

        /// <summary>
        /// 돌격할지와 그 대상. 성 안이나 성벽 위에 이미 있으면 걸어서 닿는 아무 아군에게나 돌격한다.
        /// 성 밖 땅이면 근접 반경 안의 걸어서 닿는 아군, 또는 돌파구가 있을 때만 돌격한다.
        /// <paramref name="viaLeash"/>는 근접 반경 때문에 돌격하는지다.
        /// </summary>
        internal bool Evaluate(SiegeAttackerBrain brain, out CharacterActor target, out bool viaLeash)
        {
            target = null;
            viaLeash = false;
            CastleFootprint castle = brain.Footprint();
            if (castle == null || !castle.HasCastle) return AnyReachableEnemy(brain, out target);
            Vector3 here = brain.transform.position;
            bool inside = castle.IsInsideCastle(brain.CellOf(here))
                || brain.HeightAboveGround(here) >= SiegeAttackerBrain.WallTopMinimumHeight;
            if (inside)
            {
                archerCommitted = false;
                return AnyReachableEnemy(brain, out target);
            }

            if (TryReachableSortie(brain, castle, here, LeashRadius(brain), out target))
            {
                viaLeash = true;
                return true;
            }

            float now = Time.time;
            bool breach = TryReachableBreach(brain, castle, here, out CharacterActor breachTarget);
            if (!breach)
            {
                breachSeenSince = -1f;
                archerCommitted = false;
                return false;
            }
            if (breachSeenSince < 0f) breachSeenSince = now;
            // 궁수가 쏠 대상 없이 지낸 시간은 돌파구가 열린 뒤부터만 센다.
            float archerIdleSince = brain.Archer.IdleSince;
            float idle = archerIdleSince < 0f ? 0f : now - Mathf.Max(archerIdleSince, breachSeenSince);
            if (!SiegeAssaultRules.ShouldAssault(brain.Role, false, false, true, false, archerCommitted, idle,
                    brain.Settings.ArcherBreachAdvanceDelay))
                return false;
            if (brain.Role == SiegeAttackerRole.Archer) archerCommitted = true;
            target = breachTarget;
            return true;
        }

        static bool IsBreachTarget(SiegeAttackerBrain brain, CastleFootprint castle, CharacterActor candidate)
        {
            Vector3 position = candidate.transform.position;
            return SiegeAssaultRules.IsBreachTarget(castle.IsWithinCastle(brain.CellOf(position)),
                brain.HeightAboveGround(position), SiegeAttackerBrain.WallTopMinimumHeight);
        }

        static bool HasCompletePath(SiegeAttackerBrain brain, CharacterActor candidate)
        {
            UnitCombatAI.Scheduler.RecordPathQuery(Time.frameCount);
            NavMeshPath path = brain.Path;
            return brain.Agent.CalculatePath(candidate.transform.position, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        static bool WasChecked(TargetCandidateBuffer<CharacterActor> checkedCandidates, CharacterActor candidate)
        {
            for (int k = 0; k < checkedCandidates.Count; k++)
                if (ReferenceEquals(checkedCandidates[k], candidate)) return true;
            return false;
        }

        /// <summary>
        /// 근접 반경 안에서 걸어서 닿는, 성 밖 땅의 아군(성 밖으로 나온 아군). 돌파구 대상 아군은 <see cref="TryReachableBreach"/>가 본다.
        /// 길찾기는 가까운 몇 명만 한다(AI LOD 등급에 따라 4·2·1명).
        /// </summary>
        static bool TryReachableSortie(SiegeAttackerBrain brain, CastleFootprint castle, Vector3 here, float radius,
            out CharacterActor target)
        {
            target = null;
            if (radius <= 0f) return false;
            CharacterActor actor = brain.Actor;
            List<CharacterActor> spatialCandidates = brain.SpatialCandidates;
            TargetCandidateBuffer<CharacterActor> reachableCandidates = brain.ReachableCandidates;
            CombatSpatialIndex.QueryEnemies(actor.Team, here, radius, spatialCandidates);
            if (spatialCandidates.Count == 0) return false;
            reachableCandidates.Reset(AILodRules.PathCandidateLimit(brain.Ai.LodTier, 4));
            float sqrRadius = radius * radius;
            for (int i = 0; i < spatialCandidates.Count; i++)
            {
                CharacterActor candidate = spatialCandidates[i];
                if (!actor.IsEnemy(candidate) || IsBreachTarget(brain, castle, candidate)) continue;
                float distance = (candidate.transform.position - here).sqrMagnitude;
                if (distance > sqrRadius || distance >= reachableCandidates.WorstScore) continue;
                reachableCandidates.TryAdd(candidate, distance);
            }
            for (int i = 0; i < reachableCandidates.Count; i++)
            {
                CharacterActor candidate = reachableCandidates[i];
                if (HasCompletePath(brain, candidate))
                {
                    target = candidate;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 걸어서 닿는 돌파구 대상 아군(성 안·성벽 위) 중 가장 가까운 것. 가까운 상위 후보부터 길을 구하고,
        /// '돌파구 없음' 결과는 길찾기 메시·사다리·아군 변화가 없는 동안 성 밖 공격자끼리 함께 쓴다(PERF-siege-ai-scale).
        /// </summary>
        static bool TryReachableBreach(SiegeAttackerBrain brain, CastleFootprint castle, Vector3 here, out CharacterActor target)
        {
            target = null;
            SiegeReachabilityCache cache = SiegeAttackerBrain.ReachabilityCache;
            int navRev = brain.World.NavigationRevision;
            int ladderMask = brain.CurrentLadderMask();
            int actorRev = CharacterActor.RegistryRevision;
            float now = Time.time;
            float ttl = brain.Settings.ReachabilityCacheTtl;
            if (ttl > 0f && cache.HasValidNoBreach(navRev, ladderMask, actorRev, now)) return false;

            CharacterActor actor = brain.Actor;
            TargetCandidateBuffer<CharacterActor> reachableCandidates = brain.ReachableCandidates;
            var enemies = CombatSpatialIndex.AllEnemiesOf(actor.Team);
            reachableCandidates.Reset(AILodRules.PathCandidateLimit(brain.Ai.LodTier, 4));
            int breachTargets = 0;
            for (int i = 0; i < enemies.Count; i++)
            {
                CharacterActor candidate = enemies[i];
                if (!actor.IsEnemy(candidate) || !IsBreachTarget(brain, castle, candidate)) continue;
                breachTargets++;
                float distance = (candidate.transform.position - here).sqrMagnitude;
                if (distance >= reachableCandidates.WorstScore) continue;
                reachableCandidates.TryAdd(candidate, distance);
            }
            for (int i = 0; i < reachableCandidates.Count; i++)
            {
                CharacterActor candidate = reachableCandidates[i];
                if (HasCompletePath(brain, candidate))
                {
                    target = candidate;
                    return true;
                }
            }
            // 가까운 후보가 모두 막혔으면 나머지 중 닿는 것을 찾는다(예: 가까운 성벽 위 수비병은 막혔지만 무너진 틈 안쪽 수비병에게는 닿음).
            if (reachableCandidates.Count < breachTargets)
            {
                float floor = reachableCandidates.WorstScore;
                float best = float.PositiveInfinity;
                for (int i = 0; i < enemies.Count; i++)
                {
                    CharacterActor candidate = enemies[i];
                    if (!actor.IsEnemy(candidate) || !IsBreachTarget(brain, castle, candidate)) continue;
                    float distance = (candidate.transform.position - here).sqrMagnitude;
                    if (distance < floor || distance >= best) continue;
                    if (WasChecked(reachableCandidates, candidate)) continue;
                    if (HasCompletePath(brain, candidate)) { target = candidate; best = distance; }
                }
            }
            if (target == null && ttl > 0f) cache.RecordNoBreach(navRev, ladderMask, actorRev, now, ttl);
            return target != null;
        }

        /// <summary>걸어서 닿는 적 중 직선거리로 가장 가까운 것. 먼저 가까운 상위 후보를 추린 뒤 경로를 구한다(PERF-ai-query-budget).</summary>
        static bool AnyReachableEnemy(SiegeAttackerBrain brain, out CharacterActor nearest)
        {
            nearest = null;
            CharacterActor actor = brain.Actor;
            ConstructionWorld world = brain.World;
            SiegeSettings settings = brain.Settings;
            SiegeReachabilityCache cache = SiegeAttackerBrain.ReachabilityCache;
            List<CharacterActor> spatialCandidates = brain.SpatialCandidates;
            TargetCandidateBuffer<CharacterActor> reachableCandidates = brain.ReachableCandidates;
            Vector3 here = brain.transform.position;
            bool onGround = world != null && Mathf.Abs(here.y - world.transform.position.y) < SiegeAttackerBrain.WallTopMinimumHeight;
            int navRev = world != null ? world.NavigationRevision : 0;
            int ladderMask = brain.CurrentLadderMask();
            int actorRev = CharacterActor.RegistryRevision;
            float now = Time.time;
            float ttl = settings != null ? settings.ReachabilityCacheTtl : 0f;
            if (onGround && ttl > 0f && cache.HasValidGroundUnreachable(navRev, ladderMask, actorRev, now))
            {
                // 성 안 수비대는 막혀 있더라도 공격자 주변(15m) 성 밖에 나와 있는 아군이 있으면 개별 확인한다.
                CombatSpatialIndex.QueryEnemies(actor.Team, here, 15f, spatialCandidates);
                if (spatialCandidates.Count == 0) return false;
            }

            reachableCandidates.Reset(4);
            var enemies = CombatSpatialIndex.AllEnemiesOf(actor.Team);
            for (int i = 0; i < enemies.Count; i++)
            {
                CharacterActor candidate = enemies[i];
                if (!actor.IsEnemy(candidate)) continue;
                float distance = (candidate.transform.position - here).sqrMagnitude;
                if (distance >= reachableCandidates.WorstScore) continue;
                reachableCandidates.TryAdd(candidate, distance);
            }
            for (int i = 0; i < reachableCandidates.Count; i++)
            {
                CharacterActor candidate = reachableCandidates[i];
                if (HasCompletePath(brain, candidate))
                {
                    nearest = candidate;
                    return true;
                }
            }
            if (reachableCandidates.Count == reachableCandidates.Capacity)
            {
                float floor = reachableCandidates.WorstScore;
                float best = float.PositiveInfinity;
                for (int i = 0; i < enemies.Count; i++)
                {
                    CharacterActor candidate = enemies[i];
                    if (!actor.IsEnemy(candidate)) continue;
                    float distance = (candidate.transform.position - here).sqrMagnitude;
                    if (distance < floor || distance >= best) continue;
                    if (WasChecked(reachableCandidates, candidate)) continue;
                    if (HasCompletePath(brain, candidate)) { nearest = candidate; best = distance; }
                }
            }
            if (onGround && ttl > 0f && nearest == null)
                cache.RecordGroundResult(navRev, ladderMask, actorRev, now, ttl, false);
            return nearest != null;
        }
    }
}
