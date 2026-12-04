using System;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 방향 공격과 방향 막기 규칙(COMBAT-24). 공격 방향은 공격자 자신 기준(오른쪽 = 공격자의 오른쪽에서 들어오는 공격),
    /// 막는 방향은 막는 쪽 기준이다. 마주 보므로 공격자의 오른쪽은 막는 쪽의 왼쪽이 된다. 씬을 모르는 순수 규칙이다.
    /// </summary>
    public static class DirectionalCombatRules
    {
        /// <summary>마주 본 쪽에서 본 방향. 왼쪽·오른쪽만 바뀌고 내려찍기·찌르기는 그대로다.</summary>
        public static MeleeDirection Mirror(MeleeDirection direction) => direction switch
        {
            MeleeDirection.Right => MeleeDirection.Left,
            MeleeDirection.Left => MeleeDirection.Right,
            _ => direction,
        };

        /// <summary>막는 쪽의 <paramref name="guardSide"/> 막기가 공격자의 <paramref name="attack"/> 공격을 막는지.</summary>
        public static bool Blocks(MeleeDirection guardSide, MeleeDirection attack) => guardSide == Mirror(attack);

        /// <summary>공격 방향을 읽은 쪽이 막아야 할 방향.</summary>
        public static MeleeDirection GuardAgainst(MeleeDirection attack) => Mirror(attack);

        /// <summary>방어 호를 그릴 각도(도, 위 = 0, 시계 방향). 위 = 내려찍기, 오른쪽, 아래 = 찌르기, 왼쪽.</summary>
        public static float GuardArcAngle(MeleeDirection guardSide) => guardSide switch
        {
            MeleeDirection.Right => 90f,
            MeleeDirection.Thrust => 180f,
            MeleeDirection.Left => 270f,
            _ => 0f,
        };

        /// <summary>네 방향 중 하나를 고르게 고른다.</summary>
        public static MeleeDirection RandomDirection(Core.IRandomSource random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            return (MeleeDirection)random.NextInt(4);
        }

        /// <summary><paramref name="chance"/>(0~1) 확률로 막기로 한다. 0이면 언제나 아니고 1이면 언제나 막는다.</summary>
        public static bool RollsGuard(Core.IRandomSource random, float chance)
        {
            if (chance <= 0f) return false;
            if (chance >= 1f) return true;
            if (random == null) throw new ArgumentNullException(nameof(random));
            return random.NextFloat() < chance;
        }

        /// <summary>막은 공격의 남는 피해. 감소율은 0~1로 자른다.</summary>
        public static float GuardedDamage(float damage, float reduction) =>
            Math.Max(0f, damage) * (1f - Math.Min(1f, Math.Max(0f, reduction)));
    }
}
