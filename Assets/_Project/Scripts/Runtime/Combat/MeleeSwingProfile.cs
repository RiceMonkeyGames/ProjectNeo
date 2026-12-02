using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 근접 무기의 휘두르기·찌르기 값(COMBAT-23, 배너로드식, 모두 임시값). 피해는 공격력에 곱하는 비율이고
    /// 속도는 동작 속도 배율이다. 위·왼쪽·오른쪽은 휘두르기 값을, 찌르기는 찌르기 값을 쓴다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectNeo/Melee Swing Profile")]
    public sealed class MeleeSwingProfile : ScriptableObject
    {
        [Tooltip("휘두르기(위·왼쪽·오른쪽) 피해 비율(공격력 대비).")]
        [SerializeField, Min(0f)] float swingDamage = 1f;
        [Tooltip("휘두르기 동작 속도 배율.")]
        [SerializeField, Min(0.1f)] float swingSpeed = 1f;
        [Tooltip("찌르기 피해 비율(공격력 대비). 검은 휘두르기보다 조금 약하다.")]
        [SerializeField, Min(0f)] float thrustDamage = 0.85f;
        [Tooltip("찌르기 동작 속도 배율. 검은 휘두르기보다 조금 빠르다.")]
        [SerializeField, Min(0.1f)] float thrustSpeed = 1.2f;

        public float SwingDamage => swingDamage;
        public float SwingSpeed => swingSpeed;
        public float ThrustDamage => thrustDamage;
        public float ThrustSpeed => thrustSpeed;

        public static MeleeSwingProfile Create(float swingDamage = 1f, float swingSpeed = 1f, float thrustDamage = 0.85f, float thrustSpeed = 1.2f)
        {
            var value = CreateInstance<MeleeSwingProfile>();
            value.swingDamage = Mathf.Max(0f, swingDamage);
            value.swingSpeed = Mathf.Max(0.1f, swingSpeed);
            value.thrustDamage = Mathf.Max(0f, thrustDamage);
            value.thrustSpeed = Mathf.Max(0.1f, thrustSpeed);
            return value;
        }
    }
}
