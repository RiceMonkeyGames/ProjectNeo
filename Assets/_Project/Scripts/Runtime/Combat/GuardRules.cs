using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>방패 방어·패리 규칙(COMBAT-21·22).</summary>
    public static class GuardRules
    {
        /// <summary>공격한 쪽이 정면 방어 각도(전체 각도) 안에 있는지. 높이 차이는 보지 않는다.</summary>
        public static bool Covers(Vector3 forward, Vector3 toAttacker, float arcDegrees)
        {
            forward.y = 0f;
            toAttacker.y = 0f;
            if (forward.sqrMagnitude < 1e-6f || toAttacker.sqrMagnitude < 1e-6f) return false;
            return Vector3.Angle(forward, toAttacker) <= arcDegrees * 0.5f;
        }

        public static float Reduce(float damage, float reduction) => damage * (1f - Mathf.Clamp01(reduction));

        /// <summary>
        /// 막는 중 받은 공격의 결과(COMBAT-21·22). 방패를 든 직후 패리 시간 안의 근접 공격은 패리한다.
        /// 보스는 경직되지 않으므로 패리 시간 안의 보스 공격은 깨지지 않고 막히기만 한다.
        /// </summary>
        /// <param name="covers">방어 중이고 공격한 쪽이 방어 각도 안에 있는지.</param>
        /// <param name="melee">근접 공격인지. 화살·스킬은 패리하지 못한다.</param>
        /// <param name="inParryWindow">방패를 든 지 패리 시간 안인지.</param>
        /// <param name="breaksGuard">공격 경직이 방어 강인도에 닿는지.</param>
        public static GuardOutcome Resolve(bool covers, bool melee, bool inParryWindow, bool attackerIsBoss, bool breaksGuard)
        {
            if (!covers) return GuardOutcome.NotBlocked;
            if (melee && inParryWindow) return attackerIsBoss ? GuardOutcome.Blocked : GuardOutcome.Parried;
            return breaksGuard ? GuardOutcome.Broken : GuardOutcome.Blocked;
        }

        /// <summary>결과에 따라 남는 피해. 패리는 0, 막거나 깨졌으면 줄이고, 못 막았으면 그대로다.</summary>
        public static float DamageAfter(GuardOutcome outcome, float damage, float reduction) => outcome switch
        {
            GuardOutcome.Parried => 0f,
            GuardOutcome.Blocked or GuardOutcome.Broken => Reduce(damage, reduction),
            _ => damage,
        };
    }
}
