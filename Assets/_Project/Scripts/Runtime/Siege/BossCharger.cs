using System.Collections.Generic;
using ProjectNeo.Combat;
using ProjectNeo.Stages;
using ProjectNeo.Stats;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Siege
{
    /// <summary>
    /// 돌격형 보스(CONTENT-02, Troll Brute). 땅 위의 플레이어·영웅이 정한 거리 안에 있고 NavMesh 직선 길이 비어 있으면
    /// 웅크려 예고한 뒤 그 방향으로 일직선 돌진한다. 부딪힌 아군은 피해를 받고 밀려난 뒤 잠깐 움직이지 못한다.
    /// 장애물·NavMesh 가장자리에 닿거나 정한 거리를 다 가면 멈춘다. 값은 <see cref="BossDefinition"/>에 있다.
    /// 공성 판단보다 늦게 돌아 예고·돌진 동안 판단의 이동을 덮는다.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public sealed class BossCharger : MonoBehaviour
    {
        enum Phase { Ready, Windup, Dashing }
        const float WindupSquash = 0.8f;
        const float MinimumStep = 0.001f;

        readonly HashSet<CharacterActor> struck = new HashSet<CharacterActor>();
        readonly Collider[] overlap = new Collider[32];
        BossUnit boss;
        CharacterActor actor;
        NavMeshAgent agent;
        SiegeAttacker brain;
        Transform visual;
        Vector3 visualScale;
        Phase phase;
        float timer, cooldown, travelled;
        Vector3 direction;

        /// <summary>예고나 돌진 중인지.</summary>
        public bool IsCharging => phase != Phase.Ready;
        public bool IsWindingUp => phase == Phase.Windup;
        public bool IsDashing => phase == Phase.Dashing;
        /// <summary>시작한 돌진 수(예고 포함).</summary>
        public int ChargeCount { get; private set; }
        /// <summary>돌진에 맞은 대상 수(전체).</summary>
        public int HitCount { get; private set; }
        /// <summary>다음 돌진까지 남은 시간(초).</summary>
        public float CooldownRemaining => cooldown;

        void Awake()
        {
            boss = GetComponent<BossUnit>();
            actor = GetComponent<CharacterActor>();
            agent = GetComponent<NavMeshAgent>();
            brain = GetComponent<SiegeAttacker>();
            visual = transform.Find("Visual");
        }

        void OnDisable() => EndCharge(0f);

        void Update()
        {
            BossDefinition definition = boss != null ? boss.Definition : null;
            if (definition == null || actor == null || actor.Health == null || actor.Health.IsDead)
            {
                EndCharge(0f);
                return;
            }
            float delta = Time.deltaTime;
            switch (phase)
            {
                case Phase.Ready:
                    cooldown = Mathf.Max(0f, cooldown - delta);
                    if (cooldown > 0f || actor.IsOnLadder || (brain != null && brain.IsMidAction)) return;
                    CharacterActor target = FindTarget(definition);
                    if (target != null) BeginWindup(definition, target);
                    break;
                case Phase.Windup:
                    Hold();
                    timer -= delta;
                    if (timer <= 0f) BeginDash();
                    break;
                case Phase.Dashing:
                    Hold();
                    Dash(definition, delta);
                    break;
            }
        }

        // 가장 가까운, 돌진 조건을 만족하는 플레이어·영웅.
        CharacterActor FindTarget(BossDefinition definition)
        {
            if (!OnGround(actor)) return null;
            CharacterActor best = null;
            float bestDistance = float.MaxValue;
            foreach (CharacterActor other in CharacterActor.ActiveActors)
            {
                if (other == null || other == actor || other.Team == actor.Team || other.Character == null) continue;
                if (other.Health == null || other.Health.IsDead || other.IsOnLadder) continue;
                Vector3 offset = other.transform.position - transform.position;
                offset.y = 0f;
                float distance = offset.magnitude;
                if (distance >= bestDistance) continue;
                if (!BossRules.CanCharge(definition, distance, OnGround(other), PathClear(other.transform.position))) continue;
                best = other;
                bestDistance = distance;
            }
            return best;
        }

        static bool OnGround(CharacterActor unit) => !BossFooting.IsOnWallTop(unit.transform.position);

        bool PathClear(Vector3 destination) =>
            agent != null && agent.enabled && agent.isOnNavMesh && !agent.Raycast(destination, out _);

        void BeginWindup(BossDefinition definition, CharacterActor target)
        {
            direction = target.transform.position - transform.position;
            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(direction);
            phase = Phase.Windup;
            timer = definition.ChargeWindupSeconds;
            ChargeCount++;
            actor.IsMovementLocked = true;
            // 임시 예고: 겉모습을 낮게 눌러 웅크린 것처럼 보인다(아트는 ART-15).
            if (visual != null)
            {
                visualScale = visual.localScale;
                visual.localScale = new Vector3(visualScale.x, visualScale.y * WindupSquash, visualScale.z);
            }
            Hold();
        }

        void BeginDash()
        {
            RestoreVisual();
            phase = Phase.Dashing;
            travelled = 0f;
            struck.Clear();
        }

        // 공성 판단이 길을 따라 움직이지 않게 세운다. 돌진은 agent.Move로 직접 옮긴다.
        void Hold()
        {
            actor.IsMovementLocked = true;
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            agent.speed = 0f;
            agent.velocity = Vector3.zero;
        }

        void Dash(BossDefinition definition, float delta)
        {
            float step = Mathf.Min(definition.ChargeSpeed * delta, definition.ChargeDistance - travelled);
            bool blocked = step <= MinimumStep;
            if (!blocked)
            {
                float allowed = ClearDistance(step);
                if (allowed < step) blocked = true;
                Vector3 destination = transform.position + direction * allowed;
                if (agent != null && agent.enabled && agent.isOnNavMesh)
                {
                    if (agent.Raycast(destination, out NavMeshHit edge)) { destination = edge.position; blocked = true; }
                    Vector3 before = transform.position;
                    agent.Move(destination - before);
                    travelled += Vector3.Distance(before, transform.position);
                }
                else
                {
                    transform.position = destination;
                    travelled += allowed;
                }
            }
            StrikeAround(definition);
            if (blocked || travelled >= definition.ChargeDistance - MinimumStep) EndCharge(definition.ChargeCooldown);
        }

        // 성벽·성문 같은 물리 장애물까지 갈 수 있는 거리. 유닛 몸통은 장애물로 보지 않는다(부딪혀 밀쳐 낸다).
        float ClearDistance(float step)
        {
            float radius = actor.Profile != null ? actor.Profile.Radius : 0.4f;
            float allowed = step;
            foreach (RaycastHit hit in Physics.SphereCastAll(actor.AimPoint, radius, direction, step, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.gameObject.scene != gameObject.scene || hit.collider.GetComponentInParent<CharacterActor>() != null) continue;
                allowed = Mathf.Min(allowed, Mathf.Max(0f, hit.distance - 0.02f));
            }
            return allowed;
        }

        void StrikeAround(BossDefinition definition)
        {
            int count = Physics.OverlapSphereNonAlloc(actor.AimPoint, definition.ChargeHitRadius, overlap, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                CharacterActor other = overlap[i] != null ? overlap[i].GetComponentInParent<CharacterActor>() : null;
                if (other == null || other == actor || other.Team == actor.Team || !struck.Add(other)) continue;
                if (other.Health == null || other.Health.IsDead) continue;
                Strike(definition, other);
            }
        }

        void Strike(BossDefinition definition, CharacterActor target)
        {
            HitCount++;
            float minimum = actor.Profile != null ? actor.Profile.MinimumDamage : 0f;
            float defense = target.Stats != null ? target.Stats.GetValue(StatType.Defense) : 0f;
            float damage = DamageRules.Calculate(BossRules.ChargeDamage(definition, actor.Stats.GetValue(StatType.Attack)), defense, minimum);
            // 돌진은 근접 휘두르기가 아니므로 방패로 막을 수는 있어도 패리하지 못한다. 막아도 밀려나는 것은 같다.
            target.ReceiveDamage(damage, actor, melee: false);
            if (target.Health != null && !target.Health.IsDead)
                ImpactMotion.On(target).Apply(direction, definition.ChargeKnockback, definition.ChargeKnockbackSeconds,
                    definition.ChargeImmobilizeSeconds);
        }

        void EndCharge(float nextCooldown)
        {
            if (phase == Phase.Ready) return;
            RestoreVisual();
            phase = Phase.Ready;
            cooldown = nextCooldown;
            struck.Clear();
            if (actor != null) actor.IsMovementLocked = false;
            if (agent != null && agent.enabled && agent.isOnNavMesh && actor != null && actor.Stats != null)
                agent.speed = actor.Stats.GetValue(StatType.MoveSpeed);
        }

        void RestoreVisual()
        {
            if (phase == Phase.Windup && visual != null) visual.localScale = visualScale;
        }
    }
}
