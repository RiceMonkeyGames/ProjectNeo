using System.Collections.Generic;
using NUnit.Framework;
using ProjectNeo.Core;
using ProjectNeo.Run;
using ProjectNeo.Squads;
using ProjectNeo.Stages;
using ProjectNeo.Stats;
using UnityEngine;

namespace ProjectNeo.Tests
{
    /// <summary>CONTENT-02의 순수 규칙: 두 후보 보스 고르기, 돌격형·소환형·제압형 수치 규칙.</summary>
    public class AlternateBossRulesTests
    {
        sealed class FixedRandom : IRandomSource
        {
            readonly int value;
            public FixedRandom(int value) { this.value = value; }
            public int NextInt(int maxExclusive) => value % maxExclusive;
            public float NextFloat() => 0f;
        }

        readonly List<Object> created = new List<Object>();
        GameObject basePrefab;
        EnemyDefinition baseEnemy;

        T Track<T>(T value) where T : Object { created.Add(value); return value; }

        [SetUp]
        public void SetUp()
        {
            basePrefab = Track(new GameObject("enemy_ladder"));
            basePrefab.SetActive(false);
            baseEnemy = Track(EnemyDefinition.Create("enemy_ladder", "Ladder", EnemyRole.GroundLadder, basePrefab));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object value in created) if (value != null) Object.DestroyImmediate(value);
            created.Clear();
        }

        BossDefinition Boss(string id, BossRole role) =>
            Track(BossDefinition.Create(id, id, role, baseEnemy, 1.5f, 500f, 26f, 5f));

        StageDefinition StageWithCandidates(BossDefinition primary, BossDefinition alternate)
        {
            var groups = new[] { new StageWaveGroup { enemy = baseEnemy, count = 2 } };
            return Track(StageDefinition.Create("Stage",
                new StageWave { startSeconds = 0f, groups = groups },
                new StageWave { startSeconds = 30f, groups = groups, boss = primary, alternateBoss = alternate }));
        }

        static BossDefinition LastBoss(EncounterPlan plan)
        {
            EncounterWave last = plan.Waves[plan.Waves.Count - 1];
            return last.Groups[last.Groups.Count - 1].Boss;
        }

        [Test]
        public void PicksAlternate_IsHalfAndHalf()
        {
            Assert.IsFalse(BossRules.PicksAlternate(new FixedRandom(0)));
            Assert.IsTrue(BossRules.PicksAlternate(new FixedRandom(1)));
        }

        [Test]
        public void EncounterPlan_UsesPickedCandidate_OrPrimaryWhenNoAlternate()
        {
            BossDefinition duelist = Boss("boss_duelist", BossRole.Duelist), troll = Boss("boss_troll", BossRole.Charger);
            StageDefinition stage = StageWithCandidates(duelist, troll);
            Assert.AreSame(duelist, LastBoss(EncounterPlan.FromStage(stage, Vector2.zero)));
            Assert.AreSame(troll, LastBoss(EncounterPlan.FromStage(stage, Vector2.zero, alternateBoss: true)));
            Assert.AreSame(duelist, LastBoss(EncounterPlan.FromStage(StageWithCandidates(duelist, null), Vector2.zero, true)),
                "a stage with one boss ignores the pick");
        }

        [Test]
        public void RunState_BossPick_IsStableForSeed_AndVariesAcrossSeeds()
        {
            var first = new RunState(SquadConfig.Create(4, 10), 12345);
            var again = new RunState(SquadConfig.Create(4, 10), 12345);
            for (int stage = 1; stage <= 7; stage++)
                Assert.AreEqual(first.UsesAlternateBoss(stage), again.UsesAlternateBoss(stage), "same seed, same pick (Continue)");

            int alternates = 0, picks = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                var run = new RunState(SquadConfig.Create(4, 10), seed);
                for (int stage = 2; stage <= 6; stage += 2, picks++)
                    if (run.UsesAlternateBoss(stage)) alternates++;
            }
            Assert.That(alternates, Is.InRange(picks * 0.35f, picks * 0.65f), "roughly 50:50 over many runs");
        }

        [Test]
        public void Charge_NeedsRangeGroundAndClearPath()
        {
            BossDefinition troll = Boss("boss_troll", BossRole.Charger).WithCharge(6f, 12f, 1f, 14f, 12f, 1.5f, 3f, 0.25f, 0.8f, 10f);
            Assert.IsTrue(BossRules.CanCharge(troll, 6f, true, true), "min range is inside");
            Assert.IsTrue(BossRules.CanCharge(troll, 12f, true, true), "max range is inside");
            Assert.IsFalse(BossRules.CanCharge(troll, 5.9f, true, true), "too close");
            Assert.IsFalse(BossRules.CanCharge(troll, 12.1f, true, true), "too far");
            Assert.IsFalse(BossRules.CanCharge(troll, 8f, false, true), "target or boss off the ground");
            Assert.IsFalse(BossRules.CanCharge(troll, 8f, true, false), "path blocked");
            Assert.IsFalse(BossRules.CanCharge(Boss("boss_duelist", BossRole.Duelist), 8f, true, true), "only chargers charge");
            Assert.AreEqual(39f, BossRules.ChargeDamage(troll, 26f), 0.001f, "1.5x attack");
        }

        [Test]
        public void SummonCount_CapsAtMaxAlive_AndNeedsAnEnemy()
        {
            BossDefinition king = Boss("boss_king", BossRole.Summoner).WithSummon(baseEnemy, 15f, 1.5f, 3, 4f, 6);
            Assert.AreEqual(3, BossRules.SummonCount(king, 0));
            Assert.AreEqual(3, BossRules.SummonCount(king, 3));
            Assert.AreEqual(1, BossRules.SummonCount(king, 5), "at most 6 alive");
            Assert.AreEqual(0, BossRules.SummonCount(king, 6));
            Assert.AreEqual(0, BossRules.SummonCount(Boss("boss_empty", BossRole.Summoner).WithSummon(null, 15f, 1.5f, 3, 4f, 6), 0));
            Assert.AreEqual(0, BossRules.SummonCount(Boss("boss_siege", BossRole.Siege).WithSummon(baseEnemy, 15f, 1.5f, 3, 4f, 6), 0));
        }

        [Test]
        public void FreezeCenter_PicksLargestGroup_FirstOnTie()
        {
            var lone = new Vector3(20f, 3f, 0f);
            var group = new List<Vector3> { lone, new Vector3(0f, 3f, 0f), new Vector3(2f, 3f, 0f), new Vector3(0f, 3f, 3f) };
            Assert.AreEqual(1, BossRules.BestFreezeCenter(group, 4f), "the 3-unit cluster, not the lone unit");
            Assert.AreEqual(0, BossRules.BestFreezeCenter(new List<Vector3> { lone, new Vector3(-20f, 3f, 0f) }, 4f), "tie keeps the first");
            Assert.AreEqual(-1, BossRules.BestFreezeCenter(new List<Vector3>(), 4f));
            Assert.IsTrue(BossRules.InCircle(Vector3.zero, new Vector3(4f, 10f, 0f), 4f), "edge is inside; height ignored");
            Assert.IsFalse(BossRules.InCircle(Vector3.zero, new Vector3(3f, 0f, 3f), 4f));
        }

        [Test]
        public void FreezePlayerSlow_HalvesMoveSpeed_OnlyForControllers()
        {
            BossDefinition medusa = Boss("boss_medusa", BossRole.Controller).WithFreeze(25f, 4f, 1.5f, 2.5f, 14f, 0.5f);
            var stats = new StatSheet();
            stats.SetBase(StatType.MoveSpeed, 6f);
            stats.AddModifiers(BossRules.FreezePlayerModifiers(medusa), this);
            Assert.AreEqual(3f, stats.GetValue(StatType.MoveSpeed), 0.001f);
            Assert.IsEmpty(BossRules.FreezePlayerModifiers(Boss("boss_other", BossRole.Duelist).WithFreeze(25f, 4f, 1.5f, 2.5f, 14f, 0.5f)));
        }
    }
}
