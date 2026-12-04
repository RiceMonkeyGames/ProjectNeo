using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>플레이어 방패 방어 수치(COMBAT-21, 모두 임시값).</summary>
    [CreateAssetMenu(menuName = "ProjectNeo/Player Guard Settings")]
    public sealed class PlayerGuardSettings : ScriptableObject
    {
        [Tooltip("막은 공격의 피해 감소율.")]
        [SerializeField, Range(0f, 1f)] float damageReduction = 0.7f;
        [Tooltip("정면 방어 각도(도, 전체).")]
        [SerializeField, Range(0f, 360f)] float arcDegrees = 120f;
        [Tooltip("막은 공격의 경직이 이 값 이상이면 방어가 깨진다.")]
        [SerializeField, Min(0f)] float poise = 30f;
        [Tooltip("깨진 뒤 다시 막지 못하는 시간(초).")]
        [SerializeField, Min(0f)] float breakSeconds = 1f;

        [Header("패리(COMBAT-22)")]
        [Tooltip("방패를 든 뒤 근접 공격을 패리하는 시간(초).")]
        [SerializeField, Min(0f)] float parryWindowSeconds = 0.2f;
        [Tooltip("패리당한 공격자가 경직되는 시간(초). 보스는 경직되지 않는다.")]
        [SerializeField, Min(0f)] float parryStaggerSeconds = 1f;

        [Header("방향 막기(COMBAT-24)")]
        [Tooltip("막는 방향을 바꾸는 데 필요한 마우스 움직임(화면 픽셀).")]
        [SerializeField, Min(0f)] float directionThreshold = 6f;
        [Tooltip("마우스 움직임을 기억하는 시간(초).")]
        [SerializeField, Min(0.01f)] float motionMemorySeconds = 0.15f;

        [Header("왼손 방패 외형")]
        [Tooltip("보조무기를 장착하면 왼손에 드는 방패. 없으면 보이지 않는다.")]
        [SerializeField] GameObject shieldModel;
        [Tooltip("왼손 뼈 기준 위치(모델 비율 m).")]
        [SerializeField] Vector3 shieldPosition = new Vector3(0.09f, 0.0145f, -0.0065f);
        [SerializeField] Vector3 shieldEuler = new Vector3(299.7f, 140.2f, 45.3f);

        public GameObject ShieldModel => shieldModel;
        public Vector3 ShieldPosition => shieldPosition;
        public Vector3 ShieldEuler => shieldEuler;
        public float DamageReduction => damageReduction;
        public float ArcDegrees => arcDegrees;
        public float Poise => poise;
        public float BreakSeconds => breakSeconds;
        public float ParryWindowSeconds => parryWindowSeconds;
        public float ParryStaggerSeconds => parryStaggerSeconds;
        public float DirectionThreshold => directionThreshold;
        public float MotionMemorySeconds => motionMemorySeconds;

        public static PlayerGuardSettings Create(float damageReduction = 0.7f, float arcDegrees = 120f, float poise = 30f,
            float breakSeconds = 1f, float parryWindowSeconds = 0.2f, float parryStaggerSeconds = 1f)
        {
            var value = CreateInstance<PlayerGuardSettings>();
            value.damageReduction = Mathf.Clamp01(damageReduction);
            value.arcDegrees = Mathf.Clamp(arcDegrees, 0f, 360f);
            value.poise = Mathf.Max(0f, poise);
            value.breakSeconds = Mathf.Max(0f, breakSeconds);
            value.parryWindowSeconds = Mathf.Max(0f, parryWindowSeconds);
            value.parryStaggerSeconds = Mathf.Max(0f, parryStaggerSeconds);
            return value;
        }
    }
}
