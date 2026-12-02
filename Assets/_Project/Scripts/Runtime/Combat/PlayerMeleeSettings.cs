using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>플레이어 방향 근접 공격 수치(COMBAT-23, 배너로드식, 모두 임시값).</summary>
    [CreateAssetMenu(menuName = "ProjectNeo/Player Melee Settings")]
    public sealed class PlayerMeleeSettings : ScriptableObject
    {
        [Header("방향 고르기")]
        [Tooltip("방향을 바꾸는 데 필요한 마우스 움직임(화면 픽셀). 이보다 작으면 마지막 방향을 그대로 쓴다.")]
        [SerializeField, Min(0f)] float directionThreshold = 6f;
        [Tooltip("마우스 움직임을 기억하는 시간(초). 오래된 움직임은 이만큼에 걸쳐 흐려진다.")]
        [SerializeField, Min(0.01f)] float motionMemorySeconds = 0.15f;

        [Header("준비와 피해")]
        [Tooltip("이 시간 이상 들고 있다가 놓으면 온 힘으로 친다(초).")]
        [SerializeField, Min(0f)] float readySeconds = 0.3f;
        [Tooltip("누르자마자 놓았을 때의 피해 배율.")]
        [SerializeField, Range(0f, 1f)] float quickReleaseDamage = 0.8f;
        [Tooltip("대상 쪽으로 이 속도(m/s)로 다가가며 치면 보너스가 가득 찬다.")]
        [SerializeField, Min(0.1f)] float approachFullSpeed = 6f;
        [Tooltip("다가가며 친 피해 보너스 최대값(0.3 = +30%).")]
        [SerializeField, Min(0f)] float approachMaxBonus = 0.3f;
        [Tooltip("근접 무기에 휘두르기·찌르기 값이 없을 때 쓰는 값.")]
        [SerializeField] MeleeSwingProfile defaultSwing;

        [Header("공격 모양")]
        [Tooltip("왼쪽·오른쪽 휘두르기의 반각(도).")]
        [SerializeField, Range(1f, 180f)] float sideHalfAngle = 70f;
        [SerializeField, Min(0.1f)] float sideReach = 1f;
        [Tooltip("내려찍기의 반각(도).")]
        [SerializeField, Range(1f, 180f)] float overheadHalfAngle = 35f;
        [SerializeField, Min(0.1f)] float overheadReach = 1.05f;
        [Tooltip("찌르기의 반각(도). 좁고 길다.")]
        [SerializeField, Range(1f, 180f)] float thrustHalfAngle = 15f;
        [SerializeField, Min(0.1f)] float thrustReach = 1.3f;

        [Header("벽에 튕김")]
        [Tooltip("휘두르기가 벽·성가퀴에 먼저 닿으면 이 시간(초) 동안 움찔하고 다시 공격하지 못한다.")]
        [SerializeField, Min(0f)] float bounceRecoilSeconds = 0.5f;

        [Header("동작(방향별 Attack 상태 번호)")]
        [Tooltip("오른쪽에서 왼쪽으로 가로 베기(Attack1H01).")]
        [SerializeField, Min(0)] int rightClip = 0;
        [Tooltip("왼쪽 위에서 오른쪽으로 베기(Attack1H04).")]
        [SerializeField, Min(0)] int leftClip = 3;
        [Tooltip("머리 위에서 내려찍기(Attack1H03).")]
        [SerializeField, Min(0)] int overheadClip = 2;
        [Tooltip("찌르기(Synty HeavyStab01, Create Player Melee가 덧붙인다).")]
        [SerializeField, Min(0)] int thrustClip = 5;

        [Header("준비 자세(동작 안에서 칼을 가장 뒤로 뺀 순간, 초)")]
        [SerializeField, Min(0f)] float rightReadyPose = 0.13f;
        [SerializeField, Min(0f)] float leftReadyPose = 0.26f;
        [SerializeField, Min(0f)] float overheadReadyPose = 0.15f;
        [SerializeField, Min(0f)] float thrustReadyPose = 0.8f;

        public float DirectionThreshold => directionThreshold;
        public float MotionMemorySeconds => motionMemorySeconds;
        public float ReadySeconds => readySeconds;
        public float QuickReleaseDamage => quickReleaseDamage;
        public float ApproachFullSpeed => approachFullSpeed;
        public float ApproachMaxBonus => approachMaxBonus;
        public MeleeSwingProfile DefaultSwing => defaultSwing;
        public float BounceRecoilSeconds => bounceRecoilSeconds;

        public float HalfAngle(MeleeDirection direction) => direction switch
        {
            MeleeDirection.Overhead => overheadHalfAngle,
            MeleeDirection.Thrust => thrustHalfAngle,
            _ => sideHalfAngle,
        };

        public float Reach(MeleeDirection direction) => direction switch
        {
            MeleeDirection.Overhead => overheadReach,
            MeleeDirection.Thrust => thrustReach,
            _ => sideReach,
        };

        public int Clip(MeleeDirection direction) => direction switch
        {
            MeleeDirection.Left => leftClip,
            MeleeDirection.Overhead => overheadClip,
            MeleeDirection.Thrust => thrustClip,
            _ => rightClip,
        };

        /// <summary>준비하는 동안 멈춰 둘 동작 안의 시각(초).</summary>
        public float ReadyPose(MeleeDirection direction) => direction switch
        {
            MeleeDirection.Left => leftReadyPose,
            MeleeDirection.Overhead => overheadReadyPose,
            MeleeDirection.Thrust => thrustReadyPose,
            _ => rightReadyPose,
        };

        /// <summary>
        /// 놓는 순간의 한 번 공격을 만든다. <paramref name="weapon"/>이 없으면 기본 휘두르기 값을, 그것도 없으면 1배를 쓴다.
        /// </summary>
        public MeleeSwing BuildSwing(MeleeDirection direction, MeleeSwingProfile weapon, float heldSeconds, Vector3 velocity)
        {
            MeleeSwingProfile values = weapon != null ? weapon : defaultSwing;
            float ratio = values != null ? MeleeSwingRules.DamageRatio(direction, values.SwingDamage, values.ThrustDamage) : 1f;
            float speed = values != null ? MeleeSwingRules.SpeedRatio(direction, values.SwingSpeed, values.ThrustSpeed) : 1f;
            float charge = MeleeSwingRules.ChargeMultiplier(heldSeconds, readySeconds, quickReleaseDamage);
            return new MeleeSwing(direction, Clip(direction), ratio * charge, speed, HalfAngle(direction), Reach(direction),
                approachFullSpeed, approachMaxBonus, velocity, bounceRecoilSeconds);
        }

        public static PlayerMeleeSettings Create(MeleeSwingProfile defaultSwing = null, float directionThreshold = 6f,
            float readySeconds = 0.3f, float quickReleaseDamage = 0.8f, float approachMaxBonus = 0.3f, float bounceRecoilSeconds = 0.5f)
        {
            var value = CreateInstance<PlayerMeleeSettings>();
            value.defaultSwing = defaultSwing;
            value.directionThreshold = Mathf.Max(0f, directionThreshold);
            value.readySeconds = Mathf.Max(0f, readySeconds);
            value.quickReleaseDamage = Mathf.Clamp01(quickReleaseDamage);
            value.approachMaxBonus = Mathf.Max(0f, approachMaxBonus);
            value.bounceRecoilSeconds = Mathf.Max(0f, bounceRecoilSeconds);
            return value;
        }
    }
}
