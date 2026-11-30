using System.Collections.Generic;
using NUnit.Framework;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Economy;
using ProjectNeo.Stats;
using UnityEngine;

namespace ProjectNeo.Tests
{
    /// <summary>장착한 무기가 공격 데이터를 정하는 규칙(COMBAT-19).</summary>
    public class WeaponAttackTests
    {
        readonly List<Object> created = new List<Object>();
        Inventory inventory;
        Character hero;
        GameObject arrow;

        [SetUp]
        public void SetUp()
        {
            inventory = new Inventory();
            hero = new Character(Track(HeroDefinition.Create("knight", true, 3, new StatValue(StatType.MaxHealth, 100f))));
            arrow = Track(new GameObject("arrow"));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object obj in created) Object.DestroyImmediate(obj);
            created.Clear();
        }

        T Track<T>(T obj) where T : Object
        {
            created.Add(obj);
            return obj;
        }

        WeaponAttackProfile Melee() => Track(WeaponAttackProfile.Create(AttackKind.Melee));
        WeaponAttackProfile Bow() => Track(WeaponAttackProfile.Create(AttackKind.Projectile, projectilePrefab: arrow));

        ItemInstance Equip(ItemDefinition definition)
        {
            ItemInstance item = inventory.Add(Track(definition));
            Assert.IsTrue(hero.TryEquip(item, inventory));
            return item;
        }

        [Test]
        public void Select_NoCharacterOrNoWeapon_ReturnsNull()
        {
            Assert.IsNull(WeaponAttackRules.Select(null));
            Assert.IsNull(WeaponAttackRules.Select(hero));
        }

        [Test]
        public void Select_WeaponWithoutAttackData_ReturnsNull()
        {
            Equip(ItemDefinition.CreateEquipment("sword", EquipmentSlot.Weapon, new Cost(1)));

            Assert.IsNull(WeaponAttackRules.Select(hero));
        }

        [TestCase(AttackKind.Melee)]
        [TestCase(AttackKind.Projectile)]
        public void Select_WeaponWithAttackData_ReturnsIt(AttackKind kind)
        {
            WeaponAttackProfile attack = kind == AttackKind.Melee ? Melee() : Bow();
            Equip(ItemDefinition.CreateWeapon("weapon", attack, new Cost(1)));

            Assert.AreSame(attack, WeaponAttackRules.Select(hero));
        }

        [Test]
        public void Select_FollowsSwapAndUnequip()
        {
            WeaponAttackProfile melee = Melee();
            WeaponAttackProfile bow = Bow();
            Equip(ItemDefinition.CreateWeapon("sword", melee, new Cost(1)));
            ItemInstance second = Equip(ItemDefinition.CreateWeapon("bow", bow, new Cost(1)));
            Assert.AreSame(bow, WeaponAttackRules.Select(hero));

            Assert.IsTrue(hero.TryUnequip(second, inventory));
            Assert.IsNull(WeaponAttackRules.Select(hero));
        }

        [Test]
        public void Select_IgnoresOtherSlots()
        {
            WeaponAttackProfile melee = Melee();
            Equip(ItemDefinition.CreateEquipment("shield", EquipmentSlot.Offhand, new Cost(1)));
            Equip(ItemDefinition.CreateWeapon("sword", melee, new Cost(1)));

            Assert.AreSame(melee, WeaponAttackRules.Select(hero));
        }

        [Test]
        public void Select_ProjectileWithoutPrefab_IsUnusable()
        {
            Equip(ItemDefinition.CreateWeapon("broken", Track(WeaponAttackProfile.Create(AttackKind.Projectile)), new Cost(1)));

            Assert.IsNull(WeaponAttackRules.Select(hero));
        }

        [Test]
        public void CreateWithAttack_TakesAttackFromWeapon_AndBodyFromUnit_WithoutChangingEither()
        {
            CombatProfile body = Track(CombatProfile.Create(radius: 0.7f, height: 3f, crouchHeightRatio: 0.6f,
                coverRiseLead: 0.9f, coverSearchRadius: 2f, footingClearance: 0.8f));
            WeaponAttackProfile attack = Track(WeaponAttackProfile.Create(AttackKind.Projectile, 0.41f, 33f, 2f, 17f,
                arrow, 21f, 0.11f, 6f, 7f, 1.1f, 0.5f, 1.2f, 0.35f));

            CombatProfile merged = Track(CombatProfile.CreateWithAttack(body, attack));

            Assert.AreEqual(0.7f, merged.Radius);
            Assert.AreEqual(3f, merged.Height);
            Assert.AreEqual(0.6f, merged.CrouchHeightRatio);
            Assert.AreEqual(0.9f, merged.CoverRiseLead);
            Assert.AreEqual(2f, merged.CoverSearchRadius);
            Assert.AreEqual(0.8f, merged.FootingClearance);
            Assert.AreEqual(body.UpperAimRatio, merged.UpperAimRatio);
            Assert.AreEqual(AttackKind.Projectile, merged.AttackKind);
            Assert.AreEqual(0.41f, merged.ImpactDelay);
            Assert.AreEqual(33f, merged.AttackHalfAngle);
            Assert.AreEqual(2f, merged.MinimumDamage);
            Assert.AreEqual(17f, merged.StaggerPower);
            Assert.AreSame(arrow, merged.ProjectilePrefab);
            Assert.AreEqual(21f, merged.ProjectileSpeed);
            Assert.AreEqual(0.11f, merged.ProjectileRadius);
            Assert.AreEqual(6f, merged.ProjectileLifetime);
            Assert.AreEqual(7f, merged.ProjectileGravity);
            Assert.AreEqual(1.1f, merged.UpwardShotMinimumRise);
            Assert.AreEqual(0.5f, merged.UpwardShotDamageRatio);
            Assert.AreEqual(1.2f, merged.HighGroundMinimumDrop);
            Assert.AreEqual(0.35f, merged.HighGroundRangeBonus);
            Assert.AreEqual(AttackKind.Melee, body.AttackKind);
            Assert.AreEqual(0.18f, body.ImpactDelay);
        }
    }
}
