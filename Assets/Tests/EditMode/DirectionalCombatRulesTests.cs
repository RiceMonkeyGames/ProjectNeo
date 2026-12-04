using NUnit.Framework;
using ProjectNeo.Combat;
using ProjectNeo.Core;
using ProjectNeo.Stages;
using UnityEditor;
using UnityEngine;

namespace ProjectNeo.Tests
{
    /// <summary>COMBAT-24 방향 공격·방향 막기 규칙과 보스 방향 전투 스위치.</summary>
    public class DirectionalCombatRulesTests
    {
        sealed class FixedRandom : IRandomSource
        {
            readonly int integer; readonly float fraction;
            public FixedRandom(int integer, float fraction) { this.integer = integer; this.fraction = fraction; }
            public int NextInt(int maxExclusive) => integer % maxExclusive;
            public float NextFloat() => fraction;
        }

        [Test]
        public void Mirror_SwapsSidesOnly()
        {
            Assert.AreEqual(MeleeDirection.Left, DirectionalCombatRules.Mirror(MeleeDirection.Right));
            Assert.AreEqual(MeleeDirection.Right, DirectionalCombatRules.Mirror(MeleeDirection.Left));
            Assert.AreEqual(MeleeDirection.Overhead, DirectionalCombatRules.Mirror(MeleeDirection.Overhead));
            Assert.AreEqual(MeleeDirection.Thrust, DirectionalCombatRules.Mirror(MeleeDirection.Thrust));
        }

        [Test]
        public void Blocks_OnlyTheMirroredSide()
        {
            // 공격자의 오른쪽 공격은 막는 쪽의 왼쪽으로 들어온다.
            Assert.IsTrue(DirectionalCombatRules.Blocks(MeleeDirection.Left, MeleeDirection.Right));
            Assert.IsFalse(DirectionalCombatRules.Blocks(MeleeDirection.Right, MeleeDirection.Right));
            Assert.IsTrue(DirectionalCombatRules.Blocks(MeleeDirection.Overhead, MeleeDirection.Overhead));
            Assert.IsFalse(DirectionalCombatRules.Blocks(MeleeDirection.Overhead, MeleeDirection.Thrust));
            Assert.IsTrue(DirectionalCombatRules.Blocks(DirectionalCombatRules.GuardAgainst(MeleeDirection.Left), MeleeDirection.Left));
        }

        [Test]
        public void GuardArcAngle_PointsAtTheGuardedSide()
        {
            Assert.AreEqual(0f, DirectionalCombatRules.GuardArcAngle(MeleeDirection.Overhead));
            Assert.AreEqual(90f, DirectionalCombatRules.GuardArcAngle(MeleeDirection.Right));
            Assert.AreEqual(180f, DirectionalCombatRules.GuardArcAngle(MeleeDirection.Thrust));
            Assert.AreEqual(270f, DirectionalCombatRules.GuardArcAngle(MeleeDirection.Left));
        }

        [Test]
        public void RandomDirection_CoversAllFour()
        {
            for (int i = 0; i < 4; i++)
                Assert.AreEqual((MeleeDirection)i, DirectionalCombatRules.RandomDirection(new FixedRandom(i, 0f)));
        }

        [Test]
        public void RollsGuard_UsesTheChance()
        {
            Assert.IsTrue(DirectionalCombatRules.RollsGuard(new FixedRandom(0, 0.49f), 0.5f));
            Assert.IsFalse(DirectionalCombatRules.RollsGuard(new FixedRandom(0, 0.5f), 0.5f));
            Assert.IsFalse(DirectionalCombatRules.RollsGuard(new FixedRandom(0, 0f), 0f));
            Assert.IsTrue(DirectionalCombatRules.RollsGuard(null, 1f));
        }

        [Test]
        public void GuardedDamage_ReducesAndClamps()
        {
            Assert.AreEqual(2f, DirectionalCombatRules.GuardedDamage(10f, 0.8f), 1e-4f);
            Assert.AreEqual(0f, DirectionalCombatRules.GuardedDamage(10f, 1.5f), 1e-4f);
            Assert.AreEqual(10f, DirectionalCombatRules.GuardedDamage(10f, -1f), 1e-4f);
        }

        [Test]
        public void BossDefinition_DirectionalSwitch_DefaultsOffAndClamps()
        {
            BossDefinition boss = BossDefinition.Create("boss_test_duel", "Test", BossRole.Duelist, null, 1f, 100f, 10f, 1f);
            try
            {
                Assert.IsFalse(boss.DirectionalCombat);
                boss.WithDirectionalCombat(true, -1f, 0.4f, 2f, 0.8f);
                Assert.IsTrue(boss.DirectionalCombat);
                Assert.AreEqual(0f, boss.DuelReadySeconds);
                Assert.AreEqual(0.4f, boss.DuelReadSeconds, 1e-4f);
                Assert.AreEqual(1f, boss.DuelGuardChance);
                Assert.AreEqual(0.8f, boss.DuelGuardReduction, 1e-4f);
            }
            finally { Object.DestroyImmediate(boss); }
        }

        [Test]
        public void ProjectBosses_OnlyTheFourMeleeFightersUseDirectionalCombat()
        {
            string[] on = { "boss_duelist", "boss_war_captain", "boss_warlord", "boss_troll_brute" };
            string[] guids = AssetDatabase.FindAssets("t:BossDefinition", new[] { "Assets/_Project/Data" });
            Assert.GreaterOrEqual(guids.Length, 10);
            foreach (string guid in guids)
            {
                var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                bool expected = System.Array.IndexOf(on, boss.Id) >= 0;
                Assert.AreEqual(expected, boss.DirectionalCombat, boss.Id);
                if (!expected) continue;
                Assert.AreEqual(0.8f, boss.DuelReadySeconds, 1e-4f, boss.Id);
                Assert.AreEqual(0.4f, boss.DuelReadSeconds, 1e-4f, boss.Id);
                Assert.AreEqual(0.5f, boss.DuelGuardChance, 1e-4f, boss.Id);
                Assert.AreEqual(0.8f, boss.DuelGuardReduction, 1e-4f, boss.Id);
            }
        }
    }
}
