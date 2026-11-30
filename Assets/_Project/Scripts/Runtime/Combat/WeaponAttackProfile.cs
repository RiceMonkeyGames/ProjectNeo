using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 무기 아이템이 정하는 공격 데이터(COMBAT-19). 몸통 크기·엄폐 값은 유닛의 <see cref="CombatProfile"/>에 남고,
    /// 공격 값만 이 데이터로 바뀐다(<see cref="CombatProfile.CreateWithAttack"/>).
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectNeo/Weapon Attack Profile")]
    public sealed class WeaponAttackProfile : ScriptableObject
    {
        [SerializeField] AttackKind attackKind = AttackKind.Melee;
        [SerializeField, Min(0f)] float impactDelay = 0.18f;
        [SerializeField, Range(1f, 180f)] float attackHalfAngle = 55f;
        [SerializeField, Min(0f)] float minimumDamage = 1f;
        [SerializeField, Min(0f)] float staggerPower = 25f;
        // 아래는 투사체 공격에만 쓴다. 뜻은 CombatProfile의 같은 이름 값과 같다.
        [SerializeField] GameObject projectilePrefab;
        [SerializeField, Min(0.01f)] float projectileSpeed = 18f;
        [SerializeField, Min(0.01f)] float projectileRadius = 0.08f;
        [SerializeField, Min(0.01f)] float projectileLifetime = 5f;
        [SerializeField, Min(0f)] float projectileGravity = 9.81f;
        [SerializeField, Min(0f)] float upwardShotMinimumRise = 1.5f;
        [SerializeField, Range(0f, 1f)] float upwardShotDamageRatio = 1f;
        [SerializeField, Min(0f)] float highGroundMinimumDrop = 1.5f;
        [SerializeField, Min(0f)] float highGroundRangeBonus = 0.25f;

        public AttackKind AttackKind => attackKind;
        public float ImpactDelay => impactDelay;
        public float AttackHalfAngle => attackHalfAngle;
        public float MinimumDamage => minimumDamage;
        public float StaggerPower => staggerPower;
        public GameObject ProjectilePrefab => projectilePrefab;
        public float ProjectileSpeed => projectileSpeed;
        public float ProjectileRadius => projectileRadius;
        public float ProjectileLifetime => projectileLifetime;
        public float ProjectileGravity => projectileGravity;
        public float UpwardShotMinimumRise => upwardShotMinimumRise;
        public float UpwardShotDamageRatio => upwardShotDamageRatio;
        public float HighGroundMinimumDrop => highGroundMinimumDrop;
        public float HighGroundRangeBonus => highGroundRangeBonus;

        /// <summary>코드에서 공격 데이터를 만든다(테스트용). 경직 힘이 음수면 공격 종류의 기본값을 쓴다.</summary>
        public static WeaponAttackProfile Create(AttackKind attackKind, float impactDelay = 0.18f,
            float attackHalfAngle = 55f, float minimumDamage = 1f, float staggerPower = -1f,
            GameObject projectilePrefab = null, float projectileSpeed = 18f, float projectileRadius = 0.08f,
            float projectileLifetime = 5f, float projectileGravity = 9.81f,
            float upwardShotMinimumRise = 1.5f, float upwardShotDamageRatio = 1f,
            float highGroundMinimumDrop = 1.5f, float highGroundRangeBonus = 0.25f)
        {
            var attack = CreateInstance<WeaponAttackProfile>();
            attack.attackKind = attackKind;
            attack.impactDelay = Mathf.Max(0f, impactDelay);
            attack.attackHalfAngle = Mathf.Clamp(attackHalfAngle, 1f, 180f);
            attack.minimumDamage = Mathf.Max(0f, minimumDamage);
            attack.staggerPower = staggerPower >= 0f ? staggerPower : (attackKind == AttackKind.Projectile ? 10f : 25f);
            attack.projectilePrefab = projectilePrefab;
            attack.projectileSpeed = Mathf.Max(0.01f, projectileSpeed);
            attack.projectileRadius = Mathf.Max(0.01f, projectileRadius);
            attack.projectileLifetime = Mathf.Max(0.01f, projectileLifetime);
            attack.projectileGravity = Mathf.Max(0f, projectileGravity);
            attack.upwardShotMinimumRise = Mathf.Max(0f, upwardShotMinimumRise);
            attack.upwardShotDamageRatio = Mathf.Clamp01(upwardShotDamageRatio);
            attack.highGroundMinimumDrop = Mathf.Max(0f, highGroundMinimumDrop);
            attack.highGroundRangeBonus = Mathf.Max(0f, highGroundRangeBonus);
            return attack;
        }
    }
}
