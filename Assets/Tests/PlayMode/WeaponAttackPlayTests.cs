using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Economy;
using ProjectNeo.Stats;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>장착한 무기의 공격 데이터가 CharacterActor에 적용되는지(COMBAT-19).</summary>
    [Category(PlayModeCategories.Fast)]
    public class WeaponAttackPlayTests
    {
        readonly List<Object> created = new List<Object>();
        readonly Inventory inventory = new Inventory();
        CombatProfile body;
        CharacterActor hero;
        WeaponAttackProfile bow;
        ItemInstance bowItem;

        [SetUp]
        public void SetUp()
        {
            var arrow = Track(new GameObject("WeaponAttackTestArrow"));
            arrow.AddComponent<CombatProjectile>();
            body = Track(CombatProfile.Create(0.2f, 70f, 0.7f, 3f));
            bow = Track(WeaponAttackProfile.Create(AttackKind.Projectile, 0.2f, projectilePrefab: arrow));
            bowItem = inventory.Add(Track(ItemDefinition.CreateWeapon("bow", bow, new Cost(1))));
            var definition = Track(HeroDefinition.Create("weapon_hero", true, 3,
                new StatValue(StatType.MaxHealth, 100f), new StatValue(StatType.Attack, 10f),
                new StatValue(StatType.AttackSpeed, 2f), new StatValue(StatType.AttackRange, 15f)));
            hero = Actor(new Vector3(2000f, 0f, 2000f), actor => actor.Configure(definition, body));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (CombatProjectile shot in Object.FindObjectsByType<CombatProjectile>())
                Object.Destroy(shot.gameObject);
            foreach (Object obj in created) if (obj != null) Object.Destroy(obj);
            created.Clear();
        }

        T Track<T>(T obj) where T : Object
        {
            created.Add(obj);
            return obj;
        }

        CharacterActor Actor(Vector3 position, System.Action<CharacterActor> configure)
        {
            var root = Track(new GameObject("WeaponAttackTestActor"));
            root.SetActive(false);
            root.transform.position = position;
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = 2f;
            capsule.center = Vector3.up;
            var actor = root.AddComponent<CharacterActor>();
            configure(actor);
            root.SetActive(true);
            return actor;
        }

        [UnityTest]
        public IEnumerator Profile_FollowsEquippedWeapon_AndReturnsToUnitProfile()
        {
            Assert.AreSame(body, hero.Profile);

            Assert.IsTrue(hero.Character.TryEquip(bowItem, inventory));
            CombatProfile armed = hero.Profile;
            Assert.AreEqual(AttackKind.Projectile, armed.AttackKind);
            Assert.AreEqual(body.Height, armed.Height);
            Assert.AreSame(armed, hero.Profile, "같은 무기면 사본을 다시 만들지 않는다.");

            Assert.IsTrue(hero.Character.TryUnequip(bowItem, inventory));
            Assert.AreSame(body, hero.Profile);
            yield break;
        }

        [UnityTest]
        public IEnumerator WeaponWithoutAttackData_KeepsUnitProfile()
        {
            ItemInstance sword = inventory.Add(Track(ItemDefinition.CreateEquipment("sword", EquipmentSlot.Weapon, new Cost(1))));
            Assert.IsTrue(hero.Character.TryEquip(sword, inventory));

            Assert.AreSame(body, hero.Profile);
            yield break;
        }

        [UnityTest]
        public IEnumerator Configure_WithMergedProfile_KeepsUnitBody()
        {
            Assert.IsTrue(hero.Character.TryEquip(bowItem, inventory));
            hero.Configure(hero.Character.Definition, hero.Profile);

            Assert.AreEqual(AttackKind.Projectile, hero.Profile.AttackKind);
            Assert.IsTrue(hero.Character.TryUnequip(bowItem, inventory));
            Assert.AreSame(body, hero.Profile);
            yield break;
        }

        [UnityTest]
        public IEnumerator StartedAttack_KeepsItsWeaponUntilImpact()
        {
            Assert.IsTrue(hero.Character.TryEquip(bowItem, inventory));
            var soldier = Track(SoldierDefinition.Create("target", new Cost(0), new StatValue(StatType.MaxHealth, 100f)));
            CharacterActor target = Actor(hero.transform.position + Vector3.forward * 8f,
                actor => actor.Configure(soldier, body, CombatTeam.Hostile));
            Physics.SyncTransforms();
            Assert.IsTrue(hero.TryAttack(target));

            Assert.IsTrue(hero.Character.TryUnequip(bowItem, inventory));
            Assert.AreEqual(AttackKind.Projectile, hero.Profile.AttackKind);

            float deadline = Time.time + 3f;
            while (target.Health.Current >= target.Health.Maximum && Time.time < deadline) yield return null;

            Assert.Less(target.Health.Current, target.Health.Maximum, "활로 시작한 공격은 화살로 맞는다.");
            Assert.AreSame(body, hero.Profile, "다음 공격부터 바뀐 무기를 쓴다.");
        }
    }
}
