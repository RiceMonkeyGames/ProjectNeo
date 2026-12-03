using System.Collections.Generic;
using ProjectNeo.Combat;
using ProjectNeo.Stages;
using ProjectNeo.Stats;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Siege
{
    /// <summary>
    /// 소환형 보스(CONTENT-02, Goblin Shaman King). 전장에 나온 뒤 주기마다 멈춰 서서 주문을 외고(예고),
    /// 주변에 일반 적을 불러낸다. 동시에 살아 있는 소환 수에는 상한이 있다. 보스가 죽으면 불러낸 적도 함께 쓰러진다.
    /// 소환된 적의 등록은 <see cref="BossUnit.SummonHandler"/>(전투)가 맡는다. 값은 <see cref="BossDefinition"/>에 있다.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public sealed class BossSummoner : MonoBehaviour
    {
        static readonly Color TellColor = new Color(0.55f, 0.2f, 0.85f, 1f);
        readonly List<SiegeAttacker> summons = new List<SiegeAttacker>();
        BossUnit boss;
        CharacterActor actor;
        NavMeshAgent agent;
        GameObject marker;
        float timer;
        bool casting;
        bool started;

        public bool IsCasting => casting;
        /// <summary>지금까지 불러낸 적(죽은 적 포함).</summary>
        public IReadOnlyList<SiegeAttacker> Summons => summons;
        /// <summary>마친 소환 수.</summary>
        public int CastCount { get; private set; }
        /// <summary>다음 주문 시작까지 남은 시간(초). 주문 중이면 주문이 끝날 때까지 남은 시간.</summary>
        public float TimerRemaining => timer;

        void Awake()
        {
            boss = GetComponent<BossUnit>();
            actor = GetComponent<CharacterActor>();
            agent = GetComponent<NavMeshAgent>();
        }

        void OnEnable()
        {
            if (actor == null) actor = GetComponent<CharacterActor>();
            if (actor != null) actor.Died += OnBossDied;
        }

        void OnDisable()
        {
            if (actor != null) actor.Died -= OnBossDied;
            StopCasting();
        }

        void Update()
        {
            BossDefinition definition = boss != null ? boss.Definition : null;
            if (definition == null || actor == null || actor.Health == null || actor.Health.IsDead) return;
            // 전장에 처음 나온 뒤 한 주기가 지나야 첫 소환을 한다.
            if (!started) { started = true; timer = definition.SummonInterval; }
            timer -= Time.deltaTime;
            if (casting)
            {
                Hold();
                if (timer <= 0f) FinishCast(definition);
                return;
            }
            if (timer > 0f) return;
            if (actor.IsOnLadder || BossRules.SummonCount(definition, AliveSummons()) <= 0)
            {
                // 지금은 부를 수 없다. 잠시 뒤 다시 본다.
                timer = 1f;
                return;
            }
            BeginCast(definition);
        }

        void BeginCast(BossDefinition definition)
        {
            casting = true;
            timer = definition.SummonCastSeconds;
            marker = BossTellMarker.Disc(name + "_SummonTell", transform.position, definition.SummonRadius, TellColor);
            Hold();
        }

        void FinishCast(BossDefinition definition)
        {
            StopCasting();
            timer = definition.SummonInterval;
            CastCount++;
            int count = BossRules.SummonCount(definition, AliveSummons());
            if (boss.SummonHandler == null) return;
            for (int i = 0; i < count; i++)
            {
                SiegeAttacker unit = boss.SummonHandler(definition.SummonEnemy, SpotAround(definition.SummonRadius, i, count));
                if (unit != null) summons.Add(unit);
            }
        }

        // 보스 둘레에 고르게 놓고 NavMesh 위로 붙인다.
        Vector3 SpotAround(float radius, int index, int count)
        {
            float angle = (index + 0.5f) / Mathf.Max(1, count) * Mathf.PI * 2f;
            Vector3 spot = transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Mathf.Max(1f, radius * 0.6f);
            return NavMesh.SamplePosition(spot, out NavMeshHit hit, radius, NavMesh.AllAreas) ? hit.position : transform.position;
        }

        int AliveSummons()
        {
            int alive = 0;
            foreach (SiegeAttacker unit in summons)
                if (unit != null && unit.isActiveAndEnabled && unit.Actor != null && unit.Actor.Health != null && !unit.Actor.Health.IsDead) alive++;
            return alive;
        }

        void Hold()
        {
            actor.IsMovementLocked = true;
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            agent.speed = 0f;
            agent.velocity = Vector3.zero;
        }

        void StopCasting()
        {
            BossTellMarker.Remove(marker);
            marker = null;
            if (!casting) return;
            casting = false;
            if (actor != null) actor.IsMovementLocked = false;
            if (agent != null && agent.enabled && agent.isOnNavMesh && actor != null && actor.Stats != null)
                agent.speed = actor.Stats.GetValue(StatType.MoveSpeed);
        }

        // 보스가 죽으면 불러낸 적도 쓰러진다. 소환된 적은 보상이 없으므로 처치로 세지 않는다.
        void OnBossDied()
        {
            StopCasting();
            foreach (SiegeAttacker unit in summons)
            {
                Health health = unit != null && unit.Actor != null ? unit.Actor.Health : null;
                if (health != null && !health.IsDead) health.TakeDamage(health.Current + health.Maximum);
            }
        }
    }
}
