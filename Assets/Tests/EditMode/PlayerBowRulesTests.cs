using System.Collections.Generic;
using NUnit.Framework;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Economy;
using ProjectNeo.Run;
using ProjectNeo.Squads;
using ProjectNeo.Stats;
using ProjectNeo.UI;
using UnityEngine;

namespace ProjectNeo.Tests
{
    /// <summary>플레이어 활 규칙(COMBAT-20): 당기기, 화살 수, 보급, 활 칸, 교체, 기본 활 지급.</summary>
    public class PlayerBowRulesTests
    {
        readonly List<Object> created = new List<Object>();
        Inventory inventory;
        Character player;

        [SetUp]
        public void SetUp()
        {
            inventory = new Inventory();
            player = new Character(Hero()) { HasBowSlot = true };
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object obj in created) if (obj != null) Object.DestroyImmediate(obj);
            created.Clear();
        }

        T Track<T>(T obj) where T : Object
        {
            created.Add(obj);
            return obj;
        }

        HeroDefinition Hero() => Track(HeroDefinition.Create("player", true, 3,
            new StatValue(StatType.MaxHealth, 100f), new StatValue(StatType.Attack, 10f)));

        ItemDefinition Bow(float attack = 0f) =>
            Track(ItemDefinition.CreateEquipment("bow", EquipmentSlot.Bow, new Cost(0), StatModifier.Flat(StatType.Attack, attack)));

        ItemInstance Equip(ItemDefinition definition)
        {
            ItemInstance item = inventory.Add(definition);
            Assert.IsTrue(player.TryEquip(item, inventory));
            return item;
        }

        [Test]
        public void Draw_LongerIsFasterAndMoreAccurate()
        {
            Assert.AreEqual(0f, BowDrawRules.Ratio(0f, 1f));
            Assert.AreEqual(0.5f, BowDrawRules.Ratio(0.5f, 1f));
            Assert.AreEqual(1f, BowDrawRules.Ratio(3f, 1f));
            Assert.Less(BowDrawRules.SpeedRatio(0.2f, 0.5f), BowDrawRules.SpeedRatio(0.8f, 0.5f));
            Assert.Greater(BowDrawRules.Spread(0.2f, 5f, 0.4f), BowDrawRules.Spread(0.8f, 5f, 0.4f));
            Assert.AreEqual(1f, BowDrawRules.SpeedRatio(1f, 0.5f));
        }

        [Test]
        public void Quiver_SpendsDownToZero_AndRefillsToCapacity()
        {
            var quiver = new ArrowQuiver(2);
            Assert.IsTrue(quiver.TrySpend());
            Assert.IsTrue(quiver.TrySpend());
            Assert.IsFalse(quiver.TrySpend());
            Assert.AreEqual(0, quiver.Count);
            quiver.Refill();
            Assert.IsTrue(quiver.IsFull);
        }

        [Test]
        public void Resupply_CompletesAfterHold()
        {
            var resupply = new ArrowResupply(2f);
            Assert.IsFalse(resupply.Tick(1f, true, true, true));
            Assert.AreEqual(0.5f, resupply.Progress, 0.001f);
            Assert.IsTrue(resupply.Tick(1f, true, false, true));
            Assert.IsFalse(resupply.IsActive);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void Resupply_ReleaseOrLeaving_Cancels(bool allowed, bool held)
        {
            var resupply = new ArrowResupply(2f);
            resupply.Tick(1.9f, true, true, true);
            Assert.IsFalse(resupply.Tick(0.2f, allowed, false, held));
            Assert.AreEqual(0f, resupply.Progress);
        }

        [Test]
        public void Resupply_AfterHit_NeedsNewPress()
        {
            var resupply = new ArrowResupply(2f);
            resupply.Tick(1.9f, true, true, true);
            resupply.Cancel();
            Assert.IsFalse(resupply.Tick(5f, true, false, true), "누르고만 있으면 다시 시작하지 않는다.");
            Assert.IsFalse(resupply.Tick(1f, true, true, true));
            Assert.IsTrue(resupply.Tick(1f, true, false, true));
        }

        [Test]
        public void BowSlot_IsPlayerOnly()
        {
            var hero = new Character(Hero());
            ItemInstance bow = inventory.Add(Bow());
            Assert.IsFalse(hero.TryEquip(bow, inventory));
            Assert.AreEqual(5, hero.Slots.Count);
            Assert.AreEqual(6, player.Slots.Count);
            Assert.IsTrue(player.TryEquip(bow, inventory));
        }

        [Test]
        public void Swap_UsesOnlyTheWeaponInHand()
        {
            Assert.IsFalse(player.SetBowInHand(true), "활이 없으면 들 수 없다.");
            Equip(Track(ItemDefinition.CreateEquipment("sword", EquipmentSlot.Weapon, new Cost(1), StatModifier.Flat(StatType.Attack, 7f))));
            ItemInstance bow = Equip(Bow(3f));
            Assert.AreEqual(17f, player.Stats.GetValue(StatType.Attack));

            Assert.IsTrue(player.SetBowInHand(true));
            Assert.AreEqual(13f, player.Stats.GetValue(StatType.Attack));

            Assert.IsTrue(player.TryUnequip(bow, inventory), "활을 벗으면 근접 무기로 돌아온다.");
            Assert.IsFalse(player.BowInHand);
            Assert.AreEqual(17f, player.Stats.GetValue(StatType.Attack));
        }

        [Test]
        public void Select_FollowsWeaponInHand()
        {
            WeaponAttackProfile sword = Track(WeaponAttackProfile.Create(AttackKind.Melee));
            WeaponAttackProfile shot = Track(WeaponAttackProfile.Create(AttackKind.Projectile, projectilePrefab: Track(new GameObject("arrow"))));
            Equip(Track(ItemDefinition.CreateWeapon("sword", sword, new Cost(1))));
            ItemDefinition bow = Bow();
            var data = new UnityEditor.SerializedObject(bow);
            data.FindProperty("weaponAttack").objectReferenceValue = shot;
            data.ApplyModifiedPropertiesWithoutUndo();
            Equip(bow);

            Assert.AreSame(sword, WeaponAttackRules.Select(player));
            player.SetBowInHand(true);
            Assert.AreSame(shot, WeaponAttackRules.Select(player));
            player.SetBowInHand(false);
            Assert.AreSame(sword, WeaponAttackRules.Select(player));
        }

        [Test]
        public void StartingBow_IsGrantedOnce_EvenAfterSelling()
        {
            var state = new RunState(Track(SquadConfig.Create(5, 5)));
            state.AddHero(Hero(), true);
            ItemDefinition bow = Bow();
            Assert.IsTrue(state.GrantStartingBow(bow));
            ItemInstance worn = state.Player.Character.EquippedIn(EquipmentSlot.Bow);
            Assert.AreSame(bow, worn.Definition);

            Assert.IsTrue(state.Player.Character.TryUnequip(worn, state.Inventory));
            Assert.IsTrue(state.Inventory.Remove(worn));
            Assert.IsFalse(state.GrantStartingBow(bow), "한 런에 한 번만 준다.");
            Assert.IsNull(state.Player.Character.EquippedIn(EquipmentSlot.Bow));
        }

        [Test]
        public void OldKeySave_UsingR_KeepsItsKeys_AndSwapMovesToFreeKey()
        {
            var data = new ProjectNeo.Controls.KeyBindingData();
            data.entries.Add(new ProjectNeo.Controls.KeyBindingEntry
                { action = (int)ProjectNeo.Controls.KeyActionId.Skill1, path = "<Keyboard>/r" });
            var keys = new ProjectNeo.Controls.KeyBindingSet();

            Assert.IsTrue(keys.Load(data));
            Assert.AreEqual("<Keyboard>/r", keys.Path(ProjectNeo.Controls.KeyActionId.Skill1));
            Assert.AreNotEqual("<Keyboard>/r", keys.Path(ProjectNeo.Controls.KeyActionId.SwapWeapon));
            Assert.IsTrue(keys.IsConsistent());
        }

        [Test]
        public void Hud_ShowsCountAndResupply()
        {
            Assert.AreEqual("화살 24/30", PlayerArrowHud.Describe(24, 30, false, "F", 0f));
            StringAssert.Contains("F 길게", PlayerArrowHud.Describe(24, 30, true, "F", 0f));
            StringAssert.Contains("50%", PlayerArrowHud.Describe(24, 30, true, "F", 0.5f));
        }
    }
}
