using System;

namespace ProjectNeo.Combat
{
    /// <summary>방향 근접 공격의 피해·모양 규칙(COMBAT-23). 수치는 <see cref="PlayerMeleeSettings"/>와 <see cref="MeleeSwingProfile"/>에 있다.</summary>
    public static class MeleeSwingRules
    {
        /// <summary>
        /// 준비 시간에 따른 피해 배율. <paramref name="readySeconds"/> 이상 들고 있었으면 1, 바로 놓으면 <paramref name="quickRatio"/>이고
        /// 그 사이는 고르게 오른다.
        /// </summary>
        public static float ChargeMultiplier(float heldSeconds, float readySeconds, float quickRatio)
        {
            float quick = Clamp01(quickRatio);
            if (readySeconds <= 0f || float.IsNaN(heldSeconds)) return 1f;
            return quick + (1f - quick) * Clamp01(heldSeconds / readySeconds);
        }

        /// <summary>
        /// 대상 쪽으로 다가가며 친 피해 배율. <paramref name="closingSpeed"/>(m/s, 대상 쪽 성분)가 <paramref name="fullSpeed"/>에 이르면
        /// 1 + <paramref name="maxBonus"/>이고, 멈춰 있거나 물러나면 1이다.
        /// </summary>
        public static float ApproachMultiplier(float closingSpeed, float fullSpeed, float maxBonus)
        {
            if (fullSpeed <= 0f || maxBonus <= 0f || float.IsNaN(closingSpeed)) return 1f;
            return 1f + maxBonus * Clamp01(closingSpeed / fullSpeed);
        }

        /// <summary>이 방향의 피해 비율(공격력 대비). 찌르기는 찌르기 값, 나머지는 휘두르기 값이다.</summary>
        public static float DamageRatio(MeleeDirection direction, float swingDamage, float thrustDamage) =>
            Math.Max(0f, MeleeDirectionRules.IsThrust(direction) ? thrustDamage : swingDamage);

        /// <summary>이 방향의 공격 속도 배율. 1보다 크면 빨리 휘두른다.</summary>
        public static float SpeedRatio(MeleeDirection direction, float swingSpeed, float thrustSpeed) =>
            Math.Max(0.1f, MeleeDirectionRules.IsThrust(direction) ? thrustSpeed : swingSpeed);

        /// <summary>
        /// 대상이 공격 모양 안에 있는지. 평면 방향(앞 기준 <paramref name="forwardX"/>, <paramref name="forwardZ"/>)과 대상 쪽 방향의 각이
        /// <paramref name="halfAngle"/> 이하이면 안이다. 대상이 몸 위치와 같으면 안으로 본다.
        /// </summary>
        /// <summary>
        /// 준비 자세(<paramref name="poseSeconds"/>)에서 놓았을 때 동작 재생 속도. 닿는 순간(<paramref name="contactSeconds"/>)이
        /// 실제 타격 시점(<paramref name="impactDelay"/> / <paramref name="swingSpeed"/>)과 맞도록 고른다(0.25~4배).
        /// </summary>
        public static float ReleasePlaybackSpeed(float contactSeconds, float poseSeconds, float impactDelay, float swingSpeed)
        {
            float remaining = Math.Max(0f, contactSeconds - poseSeconds);
            float delay = Math.Max(0f, impactDelay) / Math.Max(0.01f, swingSpeed);
            if (delay < 0.001f) return 4f;
            return Math.Clamp(remaining / delay, 0.25f, 4f);
        }

        public static bool InShape(float forwardX, float forwardZ, float toTargetX, float toTargetZ, float halfAngle)
        {
            double forward = Math.Sqrt(forwardX * forwardX + forwardZ * forwardZ);
            double target = Math.Sqrt(toTargetX * toTargetX + toTargetZ * toTargetZ);
            if (target < 1e-4) return true;
            if (forward < 1e-6) return false;
            double cos = (forwardX * toTargetX + forwardZ * toTargetZ) / (forward * target);
            double angle = Math.Acos(Math.Max(-1.0, Math.Min(1.0, cos))) * 180.0 / Math.PI;
            return angle <= halfAngle + 1e-4;
        }

        static float Clamp01(float value) => float.IsNaN(value) ? 0f : Math.Max(0f, Math.Min(1f, value));
    }
}
