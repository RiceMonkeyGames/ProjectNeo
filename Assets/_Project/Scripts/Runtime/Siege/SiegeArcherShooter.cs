using System.Collections.Generic;
using ProjectNeo.Combat;
using ProjectNeo.Stats;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Siege
{
    /// <summary>
    /// <see cref="SiegeAttackerBrain"/>의 궁수 사격 자리 판단(SIEGE-10, SIEGE-15, SIEGE-34). 지금 자리에서 쏠 수 있으면 서서 쏘고,
    /// 아니면 가장 가까운 적을 사거리 안에 두는 바깥 자리로 다가가거나, 가려졌으면 옆 사격 자리를 찾는다.
    /// </summary>
    sealed class SiegeArcherShooter
    {
        // 사거리의 몇 배까지 공간 격자로 찾을지. 그 안에 적이 하나도 없을 때만 전체 목록을 본다(멀리서 다가오는 중).
        const float SearchRangeMultiplier = 2f;

        // 성가퀴에 가려진 궁수의 자리 판단과 고른 옆 사격 자리(SIEGE-10).
        ArcherCoverPlan cover;
        Vector3 coverSpot;
        bool hasShot;
        // 쏠 대상 없이 지낸 시작 시각. 없으면 -1.
        float idleSince = -1f;
        // 마지막으로 쏠 수 있던 수비병. 재장전하느라 웅크리면 잠깐 기다려 준다(SIEGE-15).
        CharacterActor lastShotTarget;
        ArcherBlockedTargetTracker<CharacterActor> blockedTargets;

        /// <summary>이번 판단에서 지금 자리에서 쏠 대상이 있었는지.</summary>
        internal bool HasShot => hasShot;
        /// <summary>자리 판단(옆 자리·기다림). 처음 궁수 판단 전에는 null.</summary>
        internal ArcherCoverPlan Cover => cover;
        /// <summary>쏠 대상 없이 지낸 시작 시각. 없으면 -1.</summary>
        internal float IdleSince => idleSince;

        /// <summary>지금 잠시 빼 둔(가려져 다가가지 않는) 수비병인지(SIEGE-34).</summary>
        internal bool IsAvoiding(CharacterActor target) => blockedTargets != null && blockedTargets.IsAvoided(target, Time.time);

        internal void Decide(SiegeAttackerBrain brain)
        {
            SiegeSettings settings = brain.Settings;
            UnitCombatAI ai = brain.Ai;
            CharacterActor actor = brain.Actor;
            ConstructionWorld world = brain.World;
            List<CharacterActor> spatialCandidates = brain.SpatialCandidates;
            TargetCandidateBuffer<CharacterActor> reachableCandidates = brain.ReachableCandidates;
            Vector3 here = brain.transform.position;
            cover ??= settings.CreateArcherCoverPlan();
            float now = Time.time;
            // 돌격·후퇴 등 다른 일을 하다 돌아왔으면 자리 판단을 처음부터 한다.
            if (brain.CurrentMode != SiegeAttackerBrain.Mode.Shooting)
            {
                cover.Clear();
                idleSince = -1f;
                lastShotTarget = null;
            }
            brain.CurrentMode = SiegeAttackerBrain.Mode.Shooting;
            hasShot = false;
            // 바깥에서 지원 사격하는 동안은 가려진 수비병을 쫓아 들어가지 않는다(SIEGE-15).
            ai.SetHoldChaseSuppressed(true);
            // 지금 자리에서 쏠 수 있는 적이 있으면 그대로 서서 쏜다. 사선 검사는 사거리 안의 가까운 몇 명만 한다(AI LOD 등급에 따라 4·2·1명).
            // SIEGE-34: 주변 적은 공간 격자로만 찾는다. 쏠 대상은 사다리 위쪽 끝·마치콜레이션 구멍의 수비병을 먼저 보고,
            // 다가갈 대상은 완전히 가려져 옆 자리 찾기에 거듭 실패한 수비병을 잠시 뺀 가장 가까운 적이다.
            blockedTargets ??= new ArcherBlockedTargetTracker<CharacterActor>(settings.ArcherBlockedSearchLimit,
                settings.ArcherBlockedAvoidSeconds);
            GatherCandidates(brain);
            CharacterActor nearest = null, nearestAny = null;
            float nearestDistance = float.PositiveInfinity, nearestAnyDistance = float.PositiveInfinity;
            reachableCandidates.Reset(AILodRules.PathCandidateLimit(ai.LodTier, 4));
            for (int i = 0; i < spatialCandidates.Count; i++)
            {
                CharacterActor candidate = spatialCandidates[i];
                if (!actor.IsEnemy(candidate)) continue;
                float distance = (candidate.transform.position - here).sqrMagnitude;
                if (distance < nearestAnyDistance) { nearestAnyDistance = distance; nearestAny = candidate; }
                if (distance < nearestDistance && !blockedTargets.IsAvoided(candidate, now))
                {
                    nearestDistance = distance;
                    nearest = candidate;
                }
                if (!CombatPhysics.IsInRange(actor, candidate)) continue;
                float score = ArcherCoverRules.Score(distance, IsCoverTarget(settings, candidate), settings.ArcherCoverPriorityFactor);
                if (score < reachableCandidates.WorstScore) reachableCandidates.TryAdd(candidate, score);
            }
            if (nearest == null) nearest = nearestAny;
            for (int i = 0; i < reachableCandidates.Count; i++)
            {
                CharacterActor candidate = reachableCandidates[i];
                if (!CombatPhysics.HasClearShot(actor, candidate)) continue;
                cover.Shooting();
                blockedTargets.Reset();
                hasShot = true;
                idleSince = -1f;
                lastShotTarget = candidate;
                if (ai.Directive != UnitDirective.Hold) ai.SetDirective(UnitDirective.Hold);
                // 엄호할 수비병(사다리 위쪽 끝·마치콜레이션)이 먼저 보이면, 다른 대상을 쏘던 중이어도 그쪽으로 바꾼다(SIEGE-34).
                // 대상 고르기는 UnitCombatAI가 하므로 직접 바꿔 준다. 이미 엄호 대상을 쏘고 있으면 그대로 둔다.
                CharacterActor current = ai.Target;
                if (!ReferenceEquals(current, candidate) && IsCoverTarget(settings, candidate)
                    && (current == null || !IsCoverTarget(settings, current)))
                    ai.TrySwitchHoldTarget(candidate);
                return;
            }
            // 마지막으로 쏘던 수비병이 재장전하느라 성가퀴 뒤에 웅크렸으면(COMBAT-10) 자리를 옮기지 않고 잠깐 겨눈 채 기다린다.
            if (TargetDucked(actor, lastShotTarget))
            {
                if (cover.TargetDucked(now))
                {
                    idleSince = -1f;
                    if (ai.Directive != UnitDirective.Hold) ai.SetDirective(UnitDirective.Hold);
                    return;
                }
            }
            else
            {
                cover.NoDuckedTarget();
                lastShotTarget = null;
            }
            if (idleSince < 0f) idleSince = now;
            if (nearest == null) return;
            // 가장 가까운 적을 사거리 안에 두는, 그 대상이 선 성벽 면의 바깥쪽 자리(SIEGE-15: 옆 성벽·보루도 정면에서 쏜다).
            Vector3 normal = ApproachNormal(brain, nearest);
            float range = actor.Stats.GetValue(StatType.AttackRange) * settings.ArcherApproachRatio;
            Vector3 point = nearest.transform.position + normal * range;
            point.y = world.transform.position.y;
            if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 4f, NavMesh.AllAreas)) return;

            // 아직 사거리 밖이면 다가간다. 가려진 시간은 사거리 안에서만 잰다.
            if (!cover.HasSpot && !CombatPhysics.IsInRange(actor, nearest))
            {
                cover.Approaching();
                Move(ai, hit.position);
                return;
            }
            // 고른 옆 자리는 지키는 시간 동안, 그 뒤에는 아직 쓸모 있을 때만 지킨다.
            if (cover.HasSpot && cover.KeepSpot(now, cover.IsCommitted(now) || CanShootFrom(brain, coverSpot)))
            {
                Move(ai, coverSpot);
                return;
            }
            // 사거리 안에서 가려진 채 충분히 기다렸으면 옆 자리를 한 번 찾는다(성가퀴 솟은 부분 뒤의 수비병 등).
            // 한 프레임에 너무 많은 궁수가 동시에 옆자리 탐색(Raycast 다발)을 하지 않도록 프레임 예산을 확인한다(PERF-siege-ai-scale).
            // 멀리 있는 궁수(AI LOD 2)는 옆자리 탐색을 하지 않고 정면 자리에서 기다린다(SIEGE-15).
            // 원경 궁수가 찾기를 건너뛴 것은 실패한 찾기로 센다. 그래야 가려진 수비병에게서 벗어날 수 있다(SIEGE-34).
            bool farSkip = ai.LodTier == AILodTier.Lod2;
            if (cover.ShouldSearch(now) && (farSkip || SiegeAttackerBrain.ReachabilityCache.TryConsumeArcherSearchToken(
                    Time.frameCount, settings.MaxArcherRepositionSearchesPerFrame)))
            {
                Vector3 spot = default;
                bool found = !farSkip && TryFindFiringPosition(brain, hit.position, normal, out spot);
                cover.SearchResult(now, found);
                // 같은 수비병에게 거듭 실패하면 그 수비병을 잠시 빼고, 다음 판단에서 드러난 다른 수비병을 향한다(SIEGE-34).
                if (blockedTargets.RecordSearch(nearest, found, now))
                {
                    cover.Clear();
                    brain.Think = 0f;
                }
                if (found)
                {
                    coverSpot = spot;
                    Move(ai, spot);
                    return;
                }
            }
            // 쏠 곳도 옮길 곳도 없으면 좌우로 다니지 않고 제자리에서 겨눈 채 기다린다.
            cover.Wait();
            if (ai.Directive != UnitDirective.Hold) ai.SetDirective(UnitDirective.Hold);
        }

        static void GatherCandidates(SiegeAttackerBrain brain)
        {
            CharacterActor actor = brain.Actor;
            List<CharacterActor> spatialCandidates = brain.SpatialCandidates;
            float radius = CombatPhysics.MaximumAttackRange(actor) * SearchRangeMultiplier;
            CombatSpatialIndex.QueryEnemies(actor.Team, brain.transform.position, radius, spatialCandidates);
            if (spatialCandidates.Count > 0) return;
            // 아직 멀리 있다. 다가갈 방향만 정하면 되므로 전체 목록에서 적만 담는다.
            foreach (CharacterActor candidate in CharacterActor.ActiveActors)
                if (actor.IsEnemy(candidate)) spatialCandidates.Add(candidate);
        }

        // 세워졌거나 세우는 중인 사다리 위쪽 끝 둘레, 또는 마치콜레이션 구멍 자리에 선 수비병인지(SIEGE-34).
        static bool IsCoverTarget(SiegeSettings settings, CharacterActor defender)
        {
            if (settings.ArcherCoverPriorityFactor >= 1f) return false;
            Vector3 feet = defender.transform.position;
            IReadOnlyList<SiegeLadder> all = SiegeLadder.Active;
            for (int i = 0; i < all.Count; i++)
            {
                SiegeLadder candidate = all[i];
                if (candidate == null || candidate.State == null || !ArcherCoverRules.IsActiveLadder(candidate.State.Phase)) continue;
                if (ArcherCoverRules.IsNearLadderTop(feet, candidate.TopPoint, settings.ArcherCoverRadius,
                        settings.LadderHeightTolerance + 0.5f)) return true;
            }
            IReadOnlyList<ShotOpening> openings = ShotOpening.Active;
            for (int i = 0; i < openings.Count; i++)
            {
                ShotOpening opening = openings[i];
                if (opening != null && opening.isActiveAndEnabled && opening.Team == defender.Team && opening.IsAtStand(feet))
                    return true;
            }
            return false;
        }

        static void Move(UnitCombatAI ai, Vector3 destination)
        {
            if (ai.Directive != UnitDirective.Move || (ai.MoveDestination - destination).sqrMagnitude > 4f)
                ai.SetDirective(UnitDirective.Move, destination);
        }

        /// <summary>
        /// 정면 자리에서 성벽과 나란히 가까운 쪽부터 비켜선 후보 자리를 시험해, 사거리 안의 적이 하나라도 보이는 첫 자리를 고른다.
        /// </summary>
        static bool TryFindFiringPosition(SiegeAttackerBrain brain, Vector3 front, Vector3 normal, out Vector3 position)
        {
            SiegeSettings settings = brain.Settings;
            float ground = brain.World.transform.position.y;
            position = front;
            Vector3 along = Vector3.Cross(Vector3.up, normal).normalized;
            for (int step = 1; step <= settings.ArcherSideStepCount; step++)
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 candidate = front + along * (side * step * settings.ArcherSideStep);
                    if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas)) continue;
                    // 성벽 위나 성 안쪽으로 비켜서지 않는다. 땅 높이의 바깥 자리만 쓴다.
                    if (Mathf.Abs(hit.position.y - ground) > SiegeAttackerBrain.WallTopMinimumHeight) continue;
                    if (!CanShootFrom(brain, hit.position)) continue;
                    position = hit.position;
                    return true;
                }
            return false;
        }

        /// <summary>마지막으로 쏘던 수비병이 살아 있고, 사거리 안에서 재장전하느라 웅크렸는지(COMBAT-10, SIEGE-15).</summary>
        static bool TargetDucked(CharacterActor actor, CharacterActor target) =>
            target != null && target.isActiveAndEnabled && target.Health != null && !target.Health.IsDead
            && actor.IsEnemy(target) && target.IsCrouched && CombatPhysics.IsInRange(actor, target);

        /// <summary>
        /// 궁수가 설 방향(대상에서 바깥쪽, 월드 단위 벡터). 대상 칸의 바깥으로 열린 면 중 궁수 쪽을 가장 많이 향한 면의 법선,
        /// 없으면 성 중심에서 대상 쪽(궁수 쪽일 때만), 아니면 대상에서 궁수 쪽(SIEGE-15).
        /// </summary>
        static Vector3 ApproachNormal(SiegeAttackerBrain brain, CharacterActor target)
        {
            CastleFootprint castle = brain.Footprint();
            if (castle == null) return brain.OutwardWorld;
            ConstructionWorld world = brain.World;
            Vector2Int outward = brain.Outward;
            Vector3 targetLocal = world.LocalPoint(target.transform.position);
            Vector3 archerLocal = world.LocalPoint(brain.transform.position);
            int faces = castle.OutwardFaceMask(world.Layout, world.Layout.WorldToCell(targetLocal));
            Vector2 direction = ArcherApproachRules.ApproachDirection(faces,
                new Vector2(targetLocal.x, targetLocal.z), new Vector2(archerLocal.x, archerLocal.z),
                castle.Center, castle.HasCastle, new Vector2(outward.x, outward.y));
            Vector3 normal = world.transform.TransformDirection(new Vector3(direction.x, 0f, direction.y));
            normal.y = 0f;
            return normal.sqrMagnitude > 0.0001f ? normal.normalized : brain.OutwardWorld;
        }

        static bool CanShootFrom(SiegeAttackerBrain brain, Vector3 standPoint)
        {
            CharacterActor actor = brain.Actor;
            List<CharacterActor> spatialCandidates = brain.SpatialCandidates;
            TargetCandidateBuffer<CharacterActor> reachableCandidates = brain.ReachableCandidates;
            Vector3 aim = standPoint + Vector3.up * (actor.Profile.Height * 0.5f);
            float maxReach = CombatPhysics.MaximumAttackRange(actor);
            CombatSpatialIndex.QueryEnemies(actor.Team, standPoint, maxReach, spatialCandidates);
            reachableCandidates.Reset(4);
            for (int i = 0; i < spatialCandidates.Count; i++)
            {
                CharacterActor candidate = spatialCandidates[i];
                if (!actor.IsEnemy(candidate) || candidate.Body == null) continue;
                float reach = CombatPhysics.AttackRange(actor, candidate);
                float sqrDist = (candidate.Body.ClosestPoint(aim) - aim).sqrMagnitude;
                if (sqrDist > reach * reach || sqrDist >= reachableCandidates.WorstScore) continue;
                reachableCandidates.TryAdd(candidate, sqrDist);
            }
            for (int i = 0; i < reachableCandidates.Count; i++)
                if (CombatPhysics.HasClearShotFrom(standPoint, actor, reachableCandidates[i])) return true;
            return false;
        }
    }
}
