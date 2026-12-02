using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 놓는 순간 정해진 방향 근접 공격 한 번(COMBAT-23). <see cref="CharacterActor.TrySwing"/>가 판정 때까지 들고 있는다.
    /// </summary>
    public readonly struct MeleeSwing
    {
        public readonly MeleeDirection Direction;
        /// <summary>쓸 공격 동작 번호(동작 레이어의 Attack 상태).</summary>
        public readonly int ClipIndex;
        /// <summary>공격력에 곱하는 피해 배율(방향 비율 × 준비 배율). 다가가는 보너스는 판정 때 대상마다 더한다.</summary>
        public readonly float DamageMultiplier;
        /// <summary>동작 속도 배율.</summary>
        public readonly float Speed;
        /// <summary>공격 모양의 반각(도).</summary>
        public readonly float HalfAngle;
        /// <summary>사거리 배율.</summary>
        public readonly float ReachMultiplier;
        public readonly float ApproachFullSpeed;
        public readonly float ApproachMaxBonus;
        /// <summary>놓는 순간 공격자의 수평 속도(m/s).</summary>
        public readonly Vector3 Velocity;
        /// <summary>벽·성가퀴에 먼저 닿으면 튕겨 움찔하는 시간(초). 0이면 벽을 보지 않는다.</summary>
        public readonly float BounceRecoilSeconds;

        public MeleeSwing(MeleeDirection direction, int clipIndex, float damageMultiplier, float speed, float halfAngle,
            float reachMultiplier, float approachFullSpeed, float approachMaxBonus, Vector3 velocity, float bounceRecoilSeconds = 0f)
        {
            BounceRecoilSeconds = Mathf.Max(0f, bounceRecoilSeconds);
            Direction = direction;
            ClipIndex = clipIndex;
            DamageMultiplier = Mathf.Max(0f, damageMultiplier);
            Speed = Mathf.Max(0.1f, speed);
            HalfAngle = Mathf.Clamp(halfAngle, 1f, 180f);
            ReachMultiplier = Mathf.Max(0.1f, reachMultiplier);
            ApproachFullSpeed = approachFullSpeed;
            ApproachMaxBonus = approachMaxBonus;
            Velocity = velocity;
        }
    }
}
