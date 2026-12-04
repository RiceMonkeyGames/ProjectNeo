using System;
using ProjectNeo.Combat;
using ProjectNeo.Core;
using ProjectNeo.Stages;
using UnityEngine;

namespace ProjectNeo.Siege
{
    /// <summary>
    /// 근접 보스의 방향 전투(COMBAT-24). <see cref="BossDefinition.DirectionalCombat"/>이 켜진 보스에 실행 중에 붙는다.
    /// <list type="bullet">
    /// <item>공격: 플레이어를 칠 때 방향을 하나 고르고 그 쪽으로 몸을 기울인 준비 자세를 <see cref="BossDefinition.DuelReadySeconds"/>초 보인 뒤
    /// 그 방향으로 친다. 플레이어 방패는 막는 방향이 맞아야 막는다. 병사·영웅·성문은 예전처럼 바로 친다.</item>
    /// <item>막기: 가까운 플레이어가 공격을 준비하면 <see cref="BossDefinition.DuelReadSeconds"/>초 뒤 그 방향을 읽고
    /// <see cref="BossDefinition.DuelGuardChance"/> 확률로 막는다. 막은 방향으로 들어온 공격은 피해가 줄고,
    /// 준비를 거두고 다른 방향으로 다시 치면(페인트) 막지 못한다.</item>
    /// </list>
    /// 준비·막기 자세는 ART-15 전까지 겉모습(Visual)을 기울이는 임시 표시다.
    /// </summary>
    public sealed class BossDuelStance : MonoBehaviour, IAttackGate, IDamageGuard
    {
        /// <summary>공격 방향을 물어 오지 않으면 준비를 거두는 시간(초). 대상이 멀어지거나 바뀐 경우다.</summary>
        const float ReadyIdleSeconds = 0.3f;
        /// <summary>플레이어의 준비 방향을 읽는 거리(m).</summary>
        const float ReadRange = 6f;
        /// <summary>플레이어가 준비를 풀고 휘두르기도 끝난 뒤 막기를 유지하는 시간(초).</summary>
        const float GuardLingerSeconds = 1f;
        const float ReadyTiltDegrees = 22f, GuardTiltDegrees = 10f;

        /// <summary>방향·막기 확률에 쓰는 난수. 테스트가 바꿔 넣는다.</summary>
        public static IRandomSource Random { get; set; } = new SeededRandom(Environment.TickCount);

        BossUnit boss;
        CharacterActor actor;
        Transform visual;
        Quaternion visualRest = Quaternion.identity;
        bool posed;
        float readyElapsed, lastAsked;
        CharacterActor readOpponent, guardOpponent;
        MeleeDirection? seenReady;
        float seenSeconds, linger;
        bool rolled;

        BossDefinition Definition => boss != null ? boss.Definition : null;
        bool Active => Definition != null && Definition.DirectionalCombat && actor != null && actor.Health != null && !actor.Health.IsDead;

        /// <summary>플레이어를 칠 준비 자세를 보이는 중인지.</summary>
        public bool IsReadying { get; private set; }
        /// <summary>준비한(또는 마지막으로 친) 공격 방향(보스 기준).</summary>
        public MeleeDirection ReadyDirection { get; private set; }
        /// <summary>준비 자세를 보인 시간(초).</summary>
        public float ReadyElapsed => readyElapsed;
        /// <summary>플레이어의 공격 방향을 읽어 막고 있는지.</summary>
        public bool IsGuarding { get; private set; }
        /// <summary>막는 방향(보스 기준).</summary>
        public MeleeDirection GuardSide { get; private set; }
        /// <summary>막아서 피해를 줄인 횟수(테스트·표시용).</summary>
        public int BlockedHits { get; private set; }

        void Awake()
        {
            boss = GetComponent<BossUnit>();
            actor = GetComponent<CharacterActor>();
            visual = transform.Find("Visual");
            if (visual != null) visualRest = visual.localRotation;
        }

        void OnEnable()
        {
            if (actor == null) return;
            actor.AttackGate = this;
            actor.Guard = this;
            actor.Died += OnDied;
        }

        void OnDisable()
        {
            if (actor == null) return;
            if (ReferenceEquals(actor.AttackGate, this)) actor.AttackGate = null;
            if (ReferenceEquals(actor.Guard, this)) actor.Guard = null;
            actor.Died -= OnDied;
            StopReady();
            StopGuard();
            ApplyPose();
        }

        void OnDied()
        {
            // 쓰러지는 표시가 겉모습을 돌리므로 그 뒤로는 건드리지 않는다.
            IsReadying = false;
            IsGuarding = false;
            posed = false;
        }

        /// <summary>
        /// 플레이어(방패를 든 대상)를 치기 전에 준비 자세를 보인다. 준비 시간이 지나야 공격을 허락하고, 그 공격에 방향을 붙인다.
        /// </summary>
        public bool Allows(CharacterActor target)
        {
            if (!Active || target == null || target.Guard == null) return true;
            lastAsked = Time.time;
            if (!IsReadying)
            {
                ReadyDirection = DirectionalCombatRules.RandomDirection(Random);
                IsReadying = true;
                readyElapsed = 0f;
                ApplyPose();
                return Definition.DuelReadySeconds <= 0f && Release();
            }
            return readyElapsed >= Definition.DuelReadySeconds && Release();
        }

        bool Release()
        {
            IsReadying = false;
            actor.DirectedAttack = ReadyDirection;
            ApplyPose();
            return true;
        }

        public float FilterDamage(float damage, CharacterActor attacker, bool melee)
        {
            if (!Active || !IsGuarding || !melee || attacker == null || damage <= 0f) return damage;
            if (!ReferenceEquals(attacker, guardOpponent) || !attacker.ResolvingSwing) return damage;
            if (!DirectionalCombatRules.Blocks(GuardSide, attacker.CurrentSwing.Direction)) return damage;
            BlockedHits++;
            return DirectionalCombatRules.GuardedDamage(damage, Definition.DuelGuardReduction);
        }

        void Update()
        {
            if (!Active) return;
            float dt = Time.deltaTime;
            if (IsReadying)
            {
                readyElapsed += dt;
                if (Time.time - lastAsked > ReadyIdleSeconds) StopReady();
            }
            ReadOpponent(dt);
            ApplyPose();
        }

        /// <summary>
        /// 가까운 플레이어의 준비 방향을 읽는다. 같은 준비를 읽은 시간이 지나면 한 번만 막을지 정하고,
        /// 막기로 했으면 그 공격이 들어올 쪽을 막는다. 새 준비(페인트)를 읽을 때까지는 앞서 정한 막기를 유지한다.
        /// </summary>
        void ReadOpponent(float dt)
        {
            CharacterActor opponent = FindReadyingOpponent();
            MeleeDirection? ready = opponent != null ? opponent.ReadiedSwing : null;
            if (ready.HasValue)
            {
                if (!ReferenceEquals(opponent, readOpponent) || seenReady != ready)
                {
                    readOpponent = opponent;
                    seenReady = ready;
                    seenSeconds = 0f;
                    rolled = false;
                }
                seenSeconds += dt;
                if (!rolled && seenSeconds >= Definition.DuelReadSeconds)
                {
                    rolled = true;
                    IsGuarding = DirectionalCombatRules.RollsGuard(Random, Definition.DuelGuardChance);
                    GuardSide = DirectionalCombatRules.GuardAgainst(ready.Value);
                    guardOpponent = IsGuarding ? opponent : null;
                }
                linger = GuardLingerSeconds;
                return;
            }
            readOpponent = null;
            seenReady = null;
            if (!IsGuarding) return;
            // 휘두르는 동안은 막기를 유지하고, 끝난 뒤 잠깐 더 버틴다.
            if (guardOpponent != null && guardOpponent.IsSwinging) { linger = GuardLingerSeconds; return; }
            linger -= dt;
            if (linger <= 0f || guardOpponent == null || guardOpponent.Health == null || guardOpponent.Health.IsDead) StopGuard();
        }

        CharacterActor FindReadyingOpponent()
        {
            CharacterActor best = null;
            float bestDistance = ReadRange * ReadRange;
            Vector3 position = transform.position;
            foreach (CharacterActor other in CharacterActor.ActiveActors)
            {
                if (!other.ReadiedSwing.HasValue || !actor.IsEnemy(other)) continue;
                Vector3 offset = other.transform.position - position;
                offset.y = 0f;
                float distance = offset.sqrMagnitude;
                if (distance > bestDistance) continue;
                best = other;
                bestDistance = distance;
            }
            return best;
        }

        void StopReady()
        {
            IsReadying = false;
            readyElapsed = 0f;
        }

        void StopGuard()
        {
            IsGuarding = false;
            guardOpponent = null;
        }

        // 임시 표시: 준비는 칠 쪽으로 크게(좌우 = 옆으로, 내려찍기 = 뒤로, 찌르기 = 비틀기), 막기는 막는 쪽으로 작게 기울인다.
        void ApplyPose()
        {
            if (visual == null) return;
            Quaternion tilt;
            if (IsReadying) tilt = Tilt(ReadyDirection, ReadyTiltDegrees);
            else if (IsGuarding) tilt = Tilt(GuardSide, GuardTiltDegrees);
            else
            {
                if (posed) visual.localRotation = visualRest;
                posed = false;
                return;
            }
            visual.localRotation = visualRest * tilt;
            posed = true;
        }

        static Quaternion Tilt(MeleeDirection direction, float degrees) => direction switch
        {
            MeleeDirection.Right => Quaternion.Euler(0f, 0f, -degrees),
            MeleeDirection.Left => Quaternion.Euler(0f, 0f, degrees),
            MeleeDirection.Overhead => Quaternion.Euler(-degrees, 0f, 0f),
            _ => Quaternion.Euler(0f, degrees * 1.5f, 0f),
        };
    }
}
