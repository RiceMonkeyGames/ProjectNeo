using System.Collections.Generic;
using ProjectNeo.Siege;
using ProjectNeo.Stages;
using ProjectNeo.Walls;
using UnityEngine;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 전투 중 적 퇴각(Q-30) 판정·출구 이동·집계를 담당하는 협력자(<see cref="GameBattleController"/> 소유).
    /// </summary>
    internal sealed class BattleRetreatController
    {
        readonly HashSet<SiegeAttacker> retreated = new HashSet<SiegeAttacker>();
        readonly Dictionary<SiegeAttacker, Vector3> retreatTargets = new Dictionary<SiegeAttacker, Vector3>();

        public bool IsRetreating { get; private set; }
        public int RetreatedCount => retreated.Count;
        public bool HasActiveTargets => retreatTargets.Count > 0;

        public bool Contains(SiegeAttacker enemy) => retreated.Contains(enemy);

        public void ResetRetreatingFlag() => IsRetreating = false;

        public void Clear()
        {
            retreated.Clear();
            retreatTargets.Clear();
            IsRetreating = false;
        }

        // 후퇴 판단 대상: 전장에 나와 살아 있고, 떠났거나 떠나는 중이 아닌 적. 보스는 물러나지 않고 끝까지 싸운다(SIEGE-09).
        public bool CanJudgeRetreat(SiegeAttacker enemy, HashSet<SiegeAttacker> unreleased) =>
            enemy != null && !unreleased.Contains(enemy)
            && enemy.GetComponent<BossUnit>() == null
            && !retreated.Contains(enemy) && !retreatTargets.ContainsKey(enemy)
            && enemy.Actor != null && !enemy.Actor.Health.IsDead;

        public bool ShouldRetreat(IReadOnlyList<SiegeAttacker> enemies, HashSet<SiegeAttacker> unreleased,
            WaveSchedule schedule, GameBattleSettings settings, ConstructionWorld world)
        {
            // 나올 웨이브가 남아 있으면 설정으로 허용한 경우에만 후퇴를 판단한다(Q-52).
            if (schedule != null && !WaveSchedule.RetreatAllowed(schedule.PendingWaves, settings.RetreatWhileWavesPending))
                return false;
            int alive = 0, siegeUnits = 0;
            for (int i = 0; i < enemies.Count; i++)
            {
                SiegeAttacker enemy = enemies[i];
                if (!CanJudgeRetreat(enemy, unreleased)) continue;
                alive++;
                if (enemy.Role != SiegeAttackerRole.Archer) siegeUnits++;
            }
            if (!SiegeOutcomeRules.ShouldRetreat(alive, siegeUnits, false,
                !world.IsRebuilding && !world.RebuildPending)) return false;
            // 오르기·떨어지기 중이거나 자기 방식(걷기·날기)으로 아군에 닿는 적이 있으면 아직 후퇴하지 않는다.
            for (int i = 0; i < enemies.Count; i++)
            {
                SiegeAttacker enemy = enemies[i];
                if (CanJudgeRetreat(enemy, unreleased) && (enemy.IsMidAction || enemy.CanReachAnyEnemy())) return false;
            }
            return true;
        }

        public void BeginRetreat(IReadOnlyList<SiegeAttacker> enemies, HashSet<SiegeAttacker> unreleased,
            ConstructionWorld world, GameBattleSettings settings)
        {
            IsRetreating = true;
            float size = world.Grid.CellSize;
            float width = world.Grid.Width * size;
            float depth = world.Grid.Depth * size;
            for (int i = 0; i < enemies.Count; i++)
            {
                SiegeAttacker enemy = enemies[i];
                if (!CanJudgeRetreat(enemy, unreleased)) continue;
                // 판 바깥 끝, 분지 맵처럼 이미 끝을 지났으면 지금 자리보다 더 바깥(BUG-basin-retreat-outward).
                Vector3 local = SiegeRetreatRules.LocalPoint(world.LocalPoint(enemy.transform.position), settings.Outward,
                    width, depth, settings.RetreatExitMargin, settings.RetreatOutwardDistance);
                Vector3 target = world.transform.TransformPoint(local);
                // 걷는 적은 NavMesh 출구로 걸어가고, 나는 적은 그 위로 날아간다.
                retreatTargets[enemy] = enemy.BeginExit(target, settings.RetreatExitMargin);
            }
        }

        public void UpdateRetreat(GameBattleSettings settings)
        {
            float sqrDistance = settings.RetreatArrivalDistance * settings.RetreatArrivalDistance;
            foreach (KeyValuePair<SiegeAttacker, Vector3> pair in retreatTargets)
            {
                SiegeAttacker enemy = pair.Key;
                if (enemy == null || enemy.Actor.Health.IsDead || retreated.Contains(enemy)) continue;
                if ((enemy.transform.position - pair.Value).sqrMagnitude > sqrDistance) continue;
                retreated.Add(enemy);
                enemy.gameObject.SetActive(false);
            }
        }

        // 퇴각(Q-30)으로 빠진 적 종류별 수. 처치 수와 따로 결과에 적는다(Q-44).
        public Dictionary<string, int> CountRetreats(Dictionary<SiegeAttacker, string> enemyIds)
        {
            var retreats = new Dictionary<string, int>();
            foreach (SiegeAttacker enemy in retreated)
            {
                if (enemy == null || !enemyIds.TryGetValue(enemy, out string id)) continue;
                retreats.TryGetValue(id, out int count);
                retreats[id] = count + 1;
            }
            return retreats;
        }
    }
}
