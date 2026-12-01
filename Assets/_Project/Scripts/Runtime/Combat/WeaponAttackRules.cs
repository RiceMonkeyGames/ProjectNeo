using ProjectNeo.Characters;
using ProjectNeo.Economy;

namespace ProjectNeo.Combat
{
    /// <summary>장착한 무기가 공격 데이터를 정하는 규칙(COMBAT-19).</summary>
    public static class WeaponAttackRules
    {
        /// <summary>
        /// 손에 든 무기(무기 칸, 활을 들었으면 활 칸)의 공격 데이터. 캐릭터가 없거나(잡졸), 무기가 없거나, 무기에 공격 데이터가 없거나,
        /// 쓸 수 없는 데이터(발사체 프리팹이 없는 투사체 공격)면 null이고, 유닛의 기본 전투 프로필을 쓴다.
        /// </summary>
        public static WeaponAttackProfile Select(Character character)
        {
            ItemInstance weapon = character?.EquippedIn(character.BowInHand ? EquipmentSlot.Bow : EquipmentSlot.Weapon);
            WeaponAttackProfile attack = weapon?.Definition.WeaponAttack;
            return IsUsable(attack) ? attack : null;
        }

        public static bool IsUsable(WeaponAttackProfile attack) => attack != null
            && (attack.AttackKind != AttackKind.Projectile || attack.ProjectilePrefab != null);
    }
}
