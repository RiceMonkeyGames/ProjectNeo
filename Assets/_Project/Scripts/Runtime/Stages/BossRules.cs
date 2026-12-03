using System;
using System.Collections.Generic;
using ProjectNeo.Stats;

namespace ProjectNeo.Stages
{
    /// <summary>보스(SIEGE-09)의 수치 규칙. 씬을 모르는 순수 규칙이다.</summary>
    public static class BossRules
    {
        /// <summary>
        /// 바탕 적의 기본 능력치를 보스 목표값으로 바꾸는 수정값. 목표값이 0인 능력치는 건드리지 않는다.
        /// 덧셈(Flat)으로 맞추므로 승천의 비율 수정값(FLOW-03)은 보스 값 위에 곱해진다.
        /// </summary>
        public static List<StatModifier> StatModifiers(BossDefinition boss, Func<StatType, float> baseValue)
        {
            if (boss == null) throw new ArgumentNullException(nameof(boss));
            if (baseValue == null) throw new ArgumentNullException(nameof(baseValue));
            var list = new List<StatModifier>();
            AddTarget(list, StatType.MaxHealth, boss.MaxHealth, baseValue);
            AddTarget(list, StatType.Attack, boss.Attack, baseValue);
            AddTarget(list, StatType.Defense, boss.Defense, baseValue);
            AddTarget(list, StatType.AttackRange, boss.AttackRange, baseValue);
            AddTarget(list, StatType.AimSpread, boss.AimSpread, baseValue);
            if (!Approximately(boss.MoveSpeedMultiplier, 1f))
                list.Add(StatModifier.Percent(StatType.MoveSpeed, boss.MoveSpeedMultiplier - 1f));
            return list;
        }

        static void AddTarget(List<StatModifier> list, StatType stat, float target, Func<StatType, float> baseValue)
        {
            if (target <= 0f) return;
            float delta = target - baseValue(stat);
            if (!Approximately(delta, 0f)) list.Add(StatModifier.Flat(stat, delta));
        }

        /// <summary>지휘형 강화가 주변 적에게 붙이는 수정값. 강화가 없으면 빈 목록.</summary>
        public static List<StatModifier> AuraModifiers(BossDefinition boss)
        {
            var list = new List<StatModifier>();
            if (boss == null || !boss.HasAura) return list;
            if (!Approximately(boss.AuraAttackPercent, 0f)) list.Add(StatModifier.Percent(StatType.Attack, boss.AuraAttackPercent));
            if (!Approximately(boss.AuraDefenseFlat, 0f)) list.Add(StatModifier.Flat(StatType.Defense, boss.AuraDefenseFlat));
            return list;
        }

        /// <summary>지휘형이 죽은 뒤 같은 웨이브의 남은 적에게 붙이는 약화. 지휘형이 아니거나 값이 0이면 빈 목록.</summary>
        public static List<StatModifier> DeathPenaltyModifiers(BossDefinition boss)
        {
            var list = new List<StatModifier>();
            if (boss == null || boss.Role != BossRole.Commander || boss.DeathAttackPenalty <= 0f) return list;
            list.Add(StatModifier.Percent(StatType.Attack, -boss.DeathAttackPenalty));
            return list;
        }

        /// <summary>강화 반경 안인지. 경계(같은 거리)도 안으로 본다.</summary>
        public static bool InAura(BossDefinition boss, float distanceSquared) =>
            boss != null && boss.HasAura && distanceSquared >= 0f && distanceSquared <= boss.AuraRadius * boss.AuraRadius;

        /// <summary>
        /// 결투형이 대상을 고를 때 쓰는 제곱 거리 배율. 플레이어·영웅이면 1/선호²(더 가깝게 본다), 아니면 1.
        /// 결투형이 아니면 언제나 1이다.
        /// </summary>
        public static float TargetDistanceScale(BossDefinition boss, bool isHero)
        {
            if (boss == null || !boss.PrefersHeroes || !isHero) return 1f;
            float preference = Math.Max(1f, boss.HeroPreference);
            return 1f / (preference * preference);
        }

        /// <summary>성문·성벽·공성 무기에 주는 피해. 배율은 0 아래로 내려가지 않는다.</summary>
        public static float StructureDamage(float damage, BossDefinition boss) =>
            boss == null ? damage : damage * Math.Max(0f, boss.StructureDamageMultiplier);

        /// <summary>두 후보가 있는 스테이지가 두 번째 후보를 쓰는지(CONTENT-02). 50:50이다.</summary>
        public static bool PicksAlternate(Core.IRandomSource random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            return random.NextInt(2) == 1;
        }

        /// <summary>웨이브에 나올 보스. 두 번째 후보가 없으면 언제나 첫 후보다.</summary>
        public static BossDefinition Choose(BossDefinition primary, BossDefinition alternate, bool useAlternate) =>
            useAlternate && alternate != null ? alternate : primary;

        /// <summary>
        /// 돌격형이 돌격을 시작할 수 있는지(CONTENT-02): 대상이 최소·최대 거리 사이에 있고, 둘 다 땅에 있고, 길이 막히지 않았다.
        /// </summary>
        public static bool CanCharge(BossDefinition boss, float distance, bool bothOnGround, bool pathClear) =>
            boss != null && boss.Role == BossRole.Charger && bothOnGround && pathClear
            && distance >= boss.ChargeMinRange && distance <= boss.ChargeMaxRange;

        /// <summary>돌격에 맞은 대상이 받는 피해(방어 전).</summary>
        public static float ChargeDamage(BossDefinition boss, float attack) =>
            boss == null ? 0f : Math.Max(0f, attack) * boss.ChargeDamageMultiplier;

        /// <summary>이번에 불러낼 적 수(CONTENT-02). 한 번에 정한 수까지, 동시에 살아 있는 수가 최대를 넘지 않게 줄인다.</summary>
        public static int SummonCount(BossDefinition boss, int aliveSummons)
        {
            if (boss == null || boss.Role != BossRole.Summoner || boss.SummonEnemy == null) return 0;
            int room = boss.SummonMaxAlive - Math.Max(0, aliveSummons);
            return Math.Max(0, Math.Min(boss.SummonCount, room));
        }

        /// <summary>
        /// 제압형이 원을 그릴 자리(CONTENT-02): 후보 위치마다 원 안에 드는 후보 수를 세어 가장 많은 위치의 번호.
        /// 같으면 앞 번호를 쓴다. 후보가 없으면 -1. 높이는 보지 않는다.
        /// </summary>
        public static int BestFreezeCenter(IReadOnlyList<UnityEngine.Vector3> candidates, float radius)
        {
            if (candidates == null || candidates.Count == 0) return -1;
            int best = -1, bestCount = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                int count = 0;
                for (int j = 0; j < candidates.Count; j++)
                    if (InCircle(candidates[i], candidates[j], radius)) count++;
                if (count > bestCount) { best = i; bestCount = count; }
            }
            return best;
        }

        /// <summary>평면 거리로 원 안인지. 경계도 안으로 본다.</summary>
        public static bool InCircle(UnityEngine.Vector3 center, UnityEngine.Vector3 point, float radius)
        {
            float x = point.x - center.x, z = point.z - center.z;
            return x * x + z * z <= radius * radius;
        }

        /// <summary>원 안에 있던 플레이어에게 거는 이동 속도 감소. 감소가 없으면 빈 목록.</summary>
        public static List<StatModifier> FreezePlayerModifiers(BossDefinition boss)
        {
            var list = new List<StatModifier>();
            if (boss == null || boss.Role != BossRole.Controller || boss.FreezePlayerSlow <= 0f) return list;
            list.Add(StatModifier.Percent(StatType.MoveSpeed, -boss.FreezePlayerSlow));
            return list;
        }

        static bool Approximately(float a, float b) => Math.Abs(a - b) < 0.0001f;
    }
}
