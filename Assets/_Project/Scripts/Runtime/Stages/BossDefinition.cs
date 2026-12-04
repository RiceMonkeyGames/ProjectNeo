using System.Collections.Generic;
using UnityEngine;

namespace ProjectNeo.Stages
{
    /// <summary>
    /// 스테이지 보스 하나(SIEGE-09, Q-68/Q-74). M2의 임시 보스는 기존 적 프리팹을 바탕으로 능력치·크기·역할만 바꾼다.
    /// 능력치는 바탕 적의 값을 덮어쓰는 목표값이다(0이면 바탕 값을 그대로 둔다). 실제 보스는 M4(CONTENT-02)에서 바꾼다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectNeo/Stages/Boss")]
    public sealed class BossDefinition : ScriptableObject
    {
        [Tooltip("처치 기록·보상에 쓰는 ID. 적 프리팹 이름과 겹치지 않게 boss_로 시작한다.")]
        [SerializeField] string id = "boss";
        [SerializeField] string displayName = "보스";
        [SerializeField] BossRole role = BossRole.Siege;
        [Tooltip("바탕이 되는 일반 적 종류(CONTENT-04). 그 적의 프리팹(SiegeAttacker가 있고 비활성)을 바탕으로 만든다.")]
        [SerializeField] EnemyDefinition baseEnemy;
        [Tooltip("겉모습(Visual 자식) 크기 배율. 충돌·길찾기 크기는 바꾸지 않는다.")]
        [SerializeField, Min(0.1f)] float visualScale = 1.5f;

        [Header("능력치 (0 = 바탕 값 유지)")]
        [SerializeField, Min(0f)] float maxHealth;
        [SerializeField, Min(0f)] float attack;
        [SerializeField, Min(0f)] float defense;
        [SerializeField, Min(0f)] float attackRange;
        [Tooltip("원거리 탄퍼짐 각도(도, COMBAT-09). 0이면 바탕 값을 그대로 둔다.")]
        [SerializeField, Min(0f)] float aimSpread;
        [Tooltip("이동 속도 배율. 1이면 그대로.")]
        [SerializeField, Min(0.1f)] float moveSpeedMultiplier = 1f;

        [Tooltip("공격 경직(COMBAT-21). 방패 방어의 강인도 이상이면 방어를 깬다. 0이면 바탕 값을 그대로 둔다.")]
        [SerializeField, Min(0f)] float staggerPower;

        [Header("역할")]
        [Tooltip("성문·성벽·공성 무기에 주는 피해 배율(공성형).")]
        [SerializeField, Min(0f)] float structureDamageMultiplier = 1f;
        [Tooltip("결투형이 플레이어·영웅을 고를 때의 거리 배율. 3이면 3배 먼 영웅도 가까운 병사보다 먼저 고른다.")]
        [SerializeField, Min(1f)] float heroPreference = 3f;
        [Tooltip("지휘형 강화 반경(m).")]
        [SerializeField, Min(0f)] float auraRadius;
        [Tooltip("지휘형 강화: 주변 적 공격력 비율(0.2 = +20%).")]
        [SerializeField] float auraAttackPercent;
        [Tooltip("지휘형 강화: 주변 적 방어력 더하기.")]
        [SerializeField] float auraDefenseFlat;
        [Tooltip("지휘형이 죽으면 같은 웨이브의 남은 적 공격력 비율(0.2 = -20%). 남은 전투 동안 유지된다.")]
        [SerializeField, Min(0f)] float deathAttackPenalty;

        [Header("돌격형 (CONTENT-02)")]
        [Tooltip("돌격을 시작하는 대상과의 최소·최대 거리(m).")]
        [SerializeField, Min(0f)] float chargeMinRange = 6f;
        [SerializeField, Min(0f)] float chargeMaxRange = 12f;
        [Tooltip("돌격 전 웅크리는 예고 시간(초).")]
        [SerializeField, Min(0f)] float chargeWindupSeconds = 1f;
        [SerializeField, Min(0.1f)] float chargeSpeed = 14f;
        [Tooltip("한 번 돌격하는 최대 거리(m).")]
        [SerializeField, Min(0f)] float chargeDistance = 12f;
        [Tooltip("돌격에 맞은 대상이 받는 피해 = 공격력 × 이 배율.")]
        [SerializeField, Min(0f)] float chargeDamageMultiplier = 1.5f;
        [SerializeField, Min(0f)] float chargeKnockback = 3f;
        [SerializeField, Min(0f)] float chargeKnockbackSeconds = 0.25f;
        [Tooltip("밀려난 뒤 움직이지 못하는 시간(초).")]
        [SerializeField, Min(0f)] float chargeImmobilizeSeconds = 0.8f;
        [SerializeField, Min(0f)] float chargeCooldown = 10f;
        [Tooltip("돌격 중 부딪힌 것으로 보는 반경(m).")]
        [SerializeField, Min(0.1f)] float chargeHitRadius = 1.2f;

        [Header("소환형 (CONTENT-02)")]
        [Tooltip("불러낼 일반 적 종류.")]
        [SerializeField] EnemyDefinition summonEnemy;
        [Tooltip("소환 주기(초). 전장에 나온 뒤 이 시간이 지나면 첫 소환을 한다.")]
        [SerializeField, Min(0.1f)] float summonInterval = 15f;
        [Tooltip("주문 시전 예고 시간(초).")]
        [SerializeField, Min(0f)] float summonCastSeconds = 1.5f;
        [SerializeField, Min(0)] int summonCount = 3;
        [SerializeField, Min(0f)] float summonRadius = 4f;
        [Tooltip("동시에 살아 있을 수 있는 소환된 적 수.")]
        [SerializeField, Min(0)] int summonMaxAlive = 6;

        [Header("제압형 (CONTENT-02)")]
        [Tooltip("성벽 위 아군을 찾는 거리(m).")]
        [SerializeField, Min(0f)] float freezeRange = 25f;
        [SerializeField, Min(0.1f)] float freezeRadius = 4f;
        [Tooltip("땅에 원을 보이는 예고 시간(초).")]
        [SerializeField, Min(0f)] float freezeTellSeconds = 1.5f;
        [Tooltip("병사·영웅이 굳는 시간(초). 플레이어는 같은 시간 동안 느려진다.")]
        [SerializeField, Min(0f)] float freezeSeconds = 2.5f;
        [SerializeField, Min(0f)] float freezeCooldown = 14f;
        [Tooltip("원 안에 있던 플레이어의 이동 속도 감소 비율(0.5 = -50%).")]
        [SerializeField, Range(0f, 1f)] float freezePlayerSlow = 0.5f;

        [Header("방향 전투 (COMBAT-24, 근접 보스만)")]
        [Tooltip("켜면 플레이어에게 방향 공격을 하고(준비 자세 → 그 방향으로 친다) 플레이어의 준비 방향을 읽어 막는다.")]
        [SerializeField] bool directionalCombat;
        [Tooltip("공격 전에 준비 자세를 보이는 시간(초). 플레이어는 이 동안 보고 막는 방향을 맞춘다.")]
        [SerializeField, Min(0f)] float duelReadySeconds = 0.8f;
        [Tooltip("플레이어가 공격을 준비한 뒤 보스가 그 방향을 읽기까지 걸리는 시간(초).")]
        [SerializeField, Min(0f)] float duelReadSeconds = 0.4f;
        [Tooltip("읽은 방향을 막을 확률(0.5 = 50%).")]
        [SerializeField, Range(0f, 1f)] float duelGuardChance = 0.5f;
        [Tooltip("막은 방향으로 들어온 공격의 피해 감소율(0.8 = -80%).")]
        [SerializeField, Range(0f, 1f)] float duelGuardReduction = 0.8f;

        [Header("처치 보상")]
        [SerializeField, Min(0)] int rewardGold;
        [SerializeField] BossMaterialReward[] rewardMaterials = new BossMaterialReward[0];

        public string Id => id;
        public string DisplayName => displayName;
        public BossRole Role => role;
        public EnemyDefinition BaseEnemy => baseEnemy;
        /// <summary>바탕 적의 프리팹. 바탕 적이 없으면 null.</summary>
        public GameObject BasePrefab => baseEnemy != null ? baseEnemy.Prefab : null;
        public float VisualScale => visualScale;
        public float MaxHealth => maxHealth;
        public float Attack => attack;
        public float Defense => defense;
        public float AttackRange => attackRange;
        public float AimSpread => aimSpread;
        public float StaggerPower => staggerPower;
        public float MoveSpeedMultiplier => moveSpeedMultiplier;
        public float StructureDamageMultiplier => structureDamageMultiplier;
        public float HeroPreference => heroPreference;
        public float AuraRadius => auraRadius;
        public float AuraAttackPercent => auraAttackPercent;
        public float AuraDefenseFlat => auraDefenseFlat;
        public float DeathAttackPenalty => deathAttackPenalty;
        public int RewardGold => rewardGold;
        public IReadOnlyList<BossMaterialReward> RewardMaterials => rewardMaterials;
        public float ChargeMinRange => chargeMinRange;
        public float ChargeMaxRange => chargeMaxRange;
        public float ChargeWindupSeconds => chargeWindupSeconds;
        public float ChargeSpeed => chargeSpeed;
        public float ChargeDistance => chargeDistance;
        public float ChargeDamageMultiplier => chargeDamageMultiplier;
        public float ChargeKnockback => chargeKnockback;
        public float ChargeKnockbackSeconds => chargeKnockbackSeconds;
        public float ChargeImmobilizeSeconds => chargeImmobilizeSeconds;
        public float ChargeCooldown => chargeCooldown;
        public float ChargeHitRadius => chargeHitRadius;
        public EnemyDefinition SummonEnemy => summonEnemy;
        public float SummonInterval => summonInterval;
        public float SummonCastSeconds => summonCastSeconds;
        public int SummonCount => summonCount;
        public float SummonRadius => summonRadius;
        public int SummonMaxAlive => summonMaxAlive;
        public float FreezeRange => freezeRange;
        public float FreezeRadius => freezeRadius;
        public float FreezeTellSeconds => freezeTellSeconds;
        public float FreezeSeconds => freezeSeconds;
        public float FreezeCooldown => freezeCooldown;
        public float FreezePlayerSlow => freezePlayerSlow;
        /// <summary>플레이어와 방향 공격·방향 막기를 하는지(COMBAT-24).</summary>
        public bool DirectionalCombat => directionalCombat;
        public float DuelReadySeconds => duelReadySeconds;
        public float DuelReadSeconds => duelReadSeconds;
        public float DuelGuardChance => duelGuardChance;
        public float DuelGuardReduction => duelGuardReduction;
        /// <summary>결투형만 플레이어·영웅을 먼저 노린다.</summary>
        public bool PrefersHeroes => role == BossRole.Duelist;
        /// <summary>지휘형이고 반경이 있으면 강화를 건다.</summary>
        public bool HasAura => role == BossRole.Commander && auraRadius > 0f;

        public static BossDefinition Create(string id, string displayName, BossRole role, EnemyDefinition baseEnemy,
            float visualScale, float maxHealth, float attack, float defense, float attackRange = 0f,
            float moveSpeedMultiplier = 1f, float structureDamageMultiplier = 1f, int rewardGold = 0,
            params BossMaterialReward[] rewardMaterials)
        {
            var boss = CreateInstance<BossDefinition>();
            boss.name = id;
            boss.id = id; boss.displayName = displayName; boss.role = role; boss.baseEnemy = baseEnemy;
            boss.visualScale = Mathf.Max(0.1f, visualScale);
            boss.maxHealth = Mathf.Max(0f, maxHealth); boss.attack = Mathf.Max(0f, attack);
            boss.defense = Mathf.Max(0f, defense); boss.attackRange = Mathf.Max(0f, attackRange);
            boss.moveSpeedMultiplier = Mathf.Max(0.1f, moveSpeedMultiplier);
            boss.structureDamageMultiplier = Mathf.Max(0f, structureDamageMultiplier);
            boss.rewardGold = Mathf.Max(0, rewardGold);
            boss.rewardMaterials = rewardMaterials ?? new BossMaterialReward[0];
            return boss;
        }

        /// <summary>지휘형 강화와 죽을 때 약화를 정한다(테스트·설정 도구용).</summary>
        public BossDefinition WithAura(float radius, float attackPercent, float defenseFlat, float deathPenalty)
        {
            auraRadius = Mathf.Max(0f, radius); auraAttackPercent = attackPercent;
            auraDefenseFlat = defenseFlat; deathAttackPenalty = Mathf.Max(0f, deathPenalty);
            return this;
        }

        /// <summary>원거리 탄퍼짐 목표값을 정한다(테스트·설정 도구용, COMBAT-09). 0이면 바탕 값 유지.</summary>
        public BossDefinition WithAimSpread(float degrees)
        {
            aimSpread = Mathf.Max(0f, degrees);
            return this;
        }

        /// <summary>공격 경직을 정한다(테스트·설정 도구용, COMBAT-21). 0이면 바탕 값 유지.</summary>
        public BossDefinition WithStaggerPower(float power)
        {
            staggerPower = Mathf.Max(0f, power);
            return this;
        }

        /// <summary>돌격형 값을 정한다(테스트·설정 도구용, CONTENT-02).</summary>
        public BossDefinition WithCharge(float minRange, float maxRange, float windupSeconds, float speed, float distance,
            float damageMultiplier, float knockback, float knockbackSeconds, float immobilizeSeconds, float cooldown)
        {
            chargeMinRange = Mathf.Max(0f, minRange); chargeMaxRange = Mathf.Max(chargeMinRange, maxRange);
            chargeWindupSeconds = Mathf.Max(0f, windupSeconds); chargeSpeed = Mathf.Max(0.1f, speed);
            chargeDistance = Mathf.Max(0f, distance); chargeDamageMultiplier = Mathf.Max(0f, damageMultiplier);
            chargeKnockback = Mathf.Max(0f, knockback); chargeKnockbackSeconds = Mathf.Max(0f, knockbackSeconds);
            chargeImmobilizeSeconds = Mathf.Max(0f, immobilizeSeconds); chargeCooldown = Mathf.Max(0f, cooldown);
            return this;
        }

        /// <summary>소환형 값을 정한다(테스트·설정 도구용, CONTENT-02).</summary>
        public BossDefinition WithSummon(EnemyDefinition enemy, float interval, float castSeconds, int count, float radius, int maxAlive)
        {
            summonEnemy = enemy; summonInterval = Mathf.Max(0.1f, interval); summonCastSeconds = Mathf.Max(0f, castSeconds);
            summonCount = Mathf.Max(0, count); summonRadius = Mathf.Max(0f, radius); summonMaxAlive = Mathf.Max(0, maxAlive);
            return this;
        }

        /// <summary>제압형 값을 정한다(테스트·설정 도구용, CONTENT-02).</summary>
        public BossDefinition WithFreeze(float range, float radius, float tellSeconds, float seconds, float cooldown, float playerSlow)
        {
            freezeRange = Mathf.Max(0f, range); freezeRadius = Mathf.Max(0.1f, radius);
            freezeTellSeconds = Mathf.Max(0f, tellSeconds); freezeSeconds = Mathf.Max(0f, seconds);
            freezeCooldown = Mathf.Max(0f, cooldown); freezePlayerSlow = Mathf.Clamp01(playerSlow);
            return this;
        }

        /// <summary>방향 전투를 켜고 끈다(테스트·설정 도구용, COMBAT-24).</summary>
        public BossDefinition WithDirectionalCombat(bool enabled, float readySeconds = 0.8f, float readSeconds = 0.4f,
            float guardChance = 0.5f, float guardReduction = 0.8f)
        {
            directionalCombat = enabled;
            duelReadySeconds = Mathf.Max(0f, readySeconds); duelReadSeconds = Mathf.Max(0f, readSeconds);
            duelGuardChance = Mathf.Clamp01(guardChance); duelGuardReduction = Mathf.Clamp01(guardReduction);
            return this;
        }

        /// <summary>결투형의 영웅 선호 배율을 정한다(테스트·설정 도구용).</summary>
        public BossDefinition WithHeroPreference(float preference)
        {
            heroPreference = Mathf.Max(1f, preference);
            return this;
        }
    }
}
