using System.Collections.Generic;
using ProjectNeo.Siege;
using ProjectNeo.Stages;
using ProjectNeo.Walls;
using UnityEngine;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 편성(EncounterPlan)의 웨이브 하나를 씬에 만든다. 언제 내보낼지와 승패는 모르고, 만든 적은 꺼진 채로 돌려준다.
    /// 대형(열 수·간격)은 전투 설정에서 읽는다.
    /// </summary>
    public sealed class BattleEnemySpawner
    {
        public readonly struct Spawned
        {
            public SiegeAttacker Attacker { get; }
            /// <summary>적 종류 ID(EncounterGroup.EnemyId): 보스 ID, 적 종류 ID, 적 종류가 없으면 프리팹 이름.</summary>
            public string EnemyId { get; }
            /// <summary>웨이브 안에서 이 적이 속한 무리 번호(EncounterWave.Groups 순서).</summary>
            public int GroupIndex { get; }
            /// <summary>보스면 붙인 보스 부품(SIEGE-09). 아니면 null.</summary>
            public BossUnit Boss { get; }
            public Spawned(SiegeAttacker attacker, string enemyId, int groupIndex = 0, BossUnit boss = null)
            { Attacker = attacker; EnemyId = enemyId; GroupIndex = groupIndex; Boss = boss; }
        }

        readonly ConstructionWorld world;
        readonly GameBattleSettings settings;
        readonly FallSettings fallSettings;
        readonly SiegeLadder ladderTemplate;
        // 이번 전투의 사다리(SIEGE-37). 사다리 적마다 하나씩 꺼진 채 만들어 그 적에게 넘긴다. 모든 적이 이 목록을 함께 본다.
        readonly List<SiegeLadder> ladders = new List<SiegeLadder>();
        readonly Transform parent;
        readonly Object logContext;
        int spawnedCount;

        /// <param name="ladderTemplate">사다리 적이 들고 나올 사다리의 꺼진 원본. 없으면 사다리 적이 빈손으로 나온다.</param>
        public BattleEnemySpawner(ConstructionWorld world, GameBattleSettings settings, FallSettings fallSettings,
            SiegeLadder ladderTemplate, Transform parent, Object logContext = null)
        {
            this.world = world; this.settings = settings; this.fallSettings = fallSettings;
            this.ladderTemplate = ladderTemplate; this.parent = parent; this.logContext = logContext;
        }

        /// <summary>이번 전투의 사다리. 운반 중·떨어짐·성벽에 걸림을 모두 포함한다.</summary>
        public IReadOnlyList<SiegeLadder> Ladders => ladders;

        /// <summary>새 전투의 이름 번호를 0부터 다시 센다.</summary>
        public void ResetNumbering() => spawnedCount = 0;

        /// <summary>지난 편성의 사다리를 모두 없앤다. 적을 지울 때 함께 부른다.</summary>
        public void ClearLadders()
        {
            foreach (SiegeLadder ladder in ladders)
                if (ladder != null) { ladder.gameObject.SetActive(false); Object.Destroy(ladder.gameObject); }
            ladders.Clear();
        }

        SiegeLadder CreateLadder(string owner)
        {
            if (ladderTemplate == null) return null;
            if (ladderTemplate.gameObject.activeSelf)
            { Debug.LogError("Battle ladder template must be inactive: " + ladderTemplate.name, logContext); return null; }
            SiegeLadder ladder = Object.Instantiate(ladderTemplate, ladderTemplate.transform.parent);
            ladder.name = "Ladder_" + owner;
            ladders.Add(ladder);
            return ladder;
        }

        /// <summary>
        /// 웨이브의 무리들을 각자의 스폰 칸에 줄지어 만든다. 같은 칸을 쓰는 무리는 바깥쪽으로 줄을 이어 선다.
        /// </summary>
        public List<Spawned> SpawnWave(EncounterWave wave)
        {
            var result = new List<Spawned>();
            Vector3 outward = world.transform.TransformDirection(new Vector3(settings.Outward.x, 0f, settings.Outward.y)).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, outward);
            var rows = new Dictionary<Vector2, int>();
            for (int groupIndex = 0; groupIndex < wave.Groups.Count; groupIndex++)
            {
                EncounterGroup group = wave.Groups[groupIndex];
                if (group.Prefab == null || group.Count <= 0) continue;
                if (group.Prefab.activeSelf)
                { Debug.LogError("Battle enemy prefab must be inactive: " + group.Prefab.name, logContext); continue; }
                rows.TryGetValue(group.Cell, out int row);
                Vector3 origin = world.transform.TransformPoint(new Vector3(group.Cell.x * world.Grid.CellSize,
                    0f, group.Cell.y * world.Grid.CellSize));
                for (int i = 0; i < group.Count; i++)
                {
                    int inRow = Mathf.Min(settings.Columns, group.Count - i / settings.Columns * settings.Columns);
                    Vector3 position = origin + right * ((i % settings.Columns - (inRow - 1) * 0.5f) * settings.Spacing)
                        + outward * ((row + i / settings.Columns) * settings.RowSpacing);
                    SiegeAttacker brain = CreateUnit(group.Prefab, position, Quaternion.LookRotation(-outward),
                        group.IsBoss ? group.Boss.Id : null);
                    if (brain == null) continue;
                    // 보스(SIEGE-09)는 보스 부품을 붙이고 보스 ID로 센다. 정의 연결은 전투가 웨이브를 다 만든 뒤 한다.
                    if (group.IsBoss) result.Add(new Spawned(brain, group.EnemyId, groupIndex, brain.gameObject.AddComponent<BossUnit>()));
                    else result.Add(new Spawned(brain, group.EnemyId, groupIndex));
                }
                rows[group.Cell] = row + (group.Count + settings.Columns - 1) / settings.Columns;
            }
            return result;
        }

        /// <summary>
        /// 적 한 명을 지정한 자리에 꺼진 채 만든다(CONTENT-02 소환형 보스). 켜기와 전투 등록은 부른 쪽이 한다.
        /// 프리팹이 없거나 켜져 있으면 null.
        /// </summary>
        public SiegeAttacker SpawnAt(EnemyDefinition enemy, Vector3 position, Quaternion rotation)
        {
            GameObject prefab = enemy != null ? enemy.Prefab : null;
            if (prefab == null) return null;
            if (prefab.activeSelf) { Debug.LogError("Battle enemy prefab must be inactive: " + prefab.name, logContext); return null; }
            return CreateUnit(prefab, position, rotation, null);
        }

        // 적 프리팹 하나를 만들어 성·사다리에 묶는다. 이름 앞부분은 보스면 보스 ID, 아니면 프리팹 이름이다.
        SiegeAttacker CreateUnit(GameObject prefab, Vector3 position, Quaternion rotation, string bossId)
        {
            GameObject unit = Object.Instantiate(prefab, parent);
            unit.name = (bossId ?? prefab.name) + "_" + spawnedCount++;
            unit.transform.SetPositionAndRotation(position, rotation);
            var brain = unit.GetComponent<SiegeAttacker>();
            if (brain == null) { Debug.LogError("Battle enemy needs a SiegeAttacker", unit); Object.Destroy(unit); return null; }
            // 나는 적은 발판이 무너져도 떨어지지 않으므로 낙하 부품을 붙이지 않는다.
            if (brain.UsesFallController)
            {
                var fall = unit.GetComponent<UnitFallController>();
                if (fall == null) fall = unit.AddComponent<UnitFallController>();
                fall.Configure(world, fallSettings);
            }
            brain.Bind(world, ladders, settings.Outward, settings.Siege);
            // 사다리 적은 저마다 사다리 하나를 들고 나온다(SIEGE-37, 사용자 2026-11-28).
            if (brain is SiegeAttackerBrain siegeBrain && siegeBrain.Role == SiegeAttackerRole.Ladder)
            {
                SiegeLadder carried = CreateLadder(unit.name);
                if (carried != null) siegeBrain.GiveLadder(carried);
            }
            return brain;
        }
    }
}
