using System.Collections.Generic;
using NUnit.Framework;
using ProjectNeo.Characters;
using ProjectNeo.Economy;
using ProjectNeo.Facilities;
using ProjectNeo.Flow;
using ProjectNeo.Run;
using ProjectNeo.Squads;
using ProjectNeo.Stats;
using ProjectNeo.UI;
using ProjectNeo.Walls;
using UnityEngine;

namespace ProjectNeo.Tests
{
    /// <summary>PREP-07 정찰: 3시간을 써서 숨긴 적을 모두 공개하고, 이번 준비에서 정찰한 것은 런 저장에 남는다.</summary>
    public class ScoutingTests
    {
        readonly List<Object> created = new List<Object>();
        HeroDefinition playerHero;
        MaterialDefinition hide;
        SquadConfig squadConfig;
        EquipmentUpgradeSettings upgrades;
        PrepTimeSettings time;

        T Track<T>(T obj) where T : Object { created.Add(obj); return obj; }

        [SetUp]
        public void SetUp()
        {
            hide = Track(MaterialDefinition.Create("hide"));
            playerHero = Track(HeroDefinition.Create("player", true, 3, new StatValue(StatType.Attack, 20f)));
            squadConfig = Track(SquadConfig.Create(4, 10));
            upgrades = Track(EquipmentUpgradeSettings.Create(0.1f, 0.5f, 3, 3, 3));
            time = Track(PrepTimeSettings.Create(budgetHours: 4f, waitHours: 1f, scoutHours: 3f));
        }

        [TearDown]
        public void TearDown() { foreach (Object obj in created) Object.DestroyImmediate(obj); created.Clear(); }

        RunState NewRun(PrepTimeSettings settings)
        {
            RunConfig config = Track(RunConfig.Create(squadConfig, playerHero, 1000,
                new[] { new MaterialAmount(hide, 50) }, new FacilityDefinition[0]))
                .WithEconomy(Track(EconomyConfig.Create(0.5f))).WithEquipmentUpgrades(upgrades).WithPrepTime(settings);
            RunState run = RunState.CreateNew(config);
            run.BeginPreparationClockIfNeeded();
            return run;
        }

        [Test]
        public void 숨긴_적이_없으면_정찰할_수_없고_시간도_쓰지_않는다()
        {
            RunState run = NewRun(time);
            Assert.AreEqual(ScoutCheck.NothingHidden, run.CheckScout(false));
            Assert.IsFalse(run.TryScout(false));
            Assert.AreEqual(4f, run.Clock.Remaining, 0.0001f);
            Assert.IsFalse(run.ScoutedThisPreparation);
        }

        [Test]
        public void 정찰은_정찰_시간을_쓰고_이번_준비를_정찰한_것으로_남긴다()
        {
            RunState run = NewRun(time);
            Assert.AreEqual(3f, run.ScoutHours, 0.0001f);
            Assert.AreEqual(ScoutCheck.Ok, run.CheckScout(true));
            Assert.IsTrue(run.TryScout(true));
            Assert.AreEqual(1f, run.Clock.Remaining, 0.0001f);
            Assert.IsTrue(run.ScoutedThisPreparation);
            Assert.AreEqual(0, run.ScoutedPreparation);
        }

        [Test]
        public void 남은_시간이_정찰_시간보다_적으면_거절하고_아무것도_바꾸지_않는다()
        {
            RunState run = NewRun(time);
            Assert.IsTrue(run.TryWait());
            Assert.IsTrue(run.TryWait());
            Assert.AreEqual(ScoutCheck.NotEnoughTime, run.CheckScout(true));
            Assert.IsFalse(run.TryScout(true));
            Assert.AreEqual(2f, run.Clock.Remaining, 0.0001f);
            Assert.IsFalse(run.ScoutedThisPreparation);
        }

        [Test]
        public void 전투_중에는_정찰할_수_없고_다음_준비에는_다시_숨겨진다()
        {
            RunState run = NewRun(time);
            Assert.IsTrue(run.TryScout(true));
            run.CreateBattleInput(1);
            Assert.AreEqual(ScoutCheck.BattlePending, run.CheckScout(true));
            Assert.IsTrue(run.ScoutedThisPreparation, "정찰한 준비의 전투 중에도 공개된 채로 둔다.");
            Assert.AreEqual(BattleResultIssue.None,
                run.Apply(new BattleResult(1, BattleOutcome.Victory, BattleEndReason.EnemiesDefeated)));

            Assert.IsFalse(run.ScoutedThisPreparation, "새 준비에서는 정찰하지 않은 상태다.");
            Assert.IsTrue(run.BeginPreparationClockIfNeeded());
            Assert.AreEqual(ScoutCheck.Ok, run.CheckScout(true));
        }

        [Test]
        public void 시간_설정이_없으면_숨긴_적이_있을_때_시간_없이_정찰한다()
        {
            RunState run = NewRun(null);
            Assert.AreEqual(0f, run.ScoutHours);
            Assert.IsTrue(run.TryScout(true));
            Assert.IsTrue(run.ScoutedThisPreparation);
        }

        [Test]
        public void 정찰한_준비는_저장에_남고_예전_저장과_지난_준비의_기록은_정찰하지_않은_것으로_읽힌다()
        {
            RunState run = NewRun(time);
            Assert.IsTrue(run.TryScout(true));
            var content = Track(RunContentCatalog.Create(new ItemDefinition[0], new[] { hide }, new[] { playerHero },
                new SoldierDefinition[0], new FacilityDefinition[0], new BuildPieceDefinition[0], new SiegeWeaponDefinition[0]));
            var options = new RunRestoreOptions { SquadConfig = squadConfig, EquipmentUpgrades = upgrades, PrepTime = time };

            RunSnapshot saved = run.Capture(1, content);
            Assert.IsTrue(saved.prepTime.scouted);
            RunState restored = RunState.Restore(saved, content, options, out string error);
            Assert.IsNotNull(restored, error);
            Assert.IsTrue(restored.ScoutedThisPreparation, "이어하기 뒤에도 정찰한 준비로 남는다.");
            Assert.AreEqual(1f, restored.Clock.Remaining, 0.0001f);
            Assert.AreEqual(ScoutCheck.NotEnoughTime, restored.CheckScout(true));

            RunSnapshot old = run.Capture(1, content);
            old.prepTime.scouted = false;
            RunState fromOld = RunState.Restore(old, content, options, out error);
            Assert.IsNotNull(fromOld, error);
            Assert.IsFalse(fromOld.ScoutedThisPreparation, "기록이 없는 예전 저장은 정찰하지 않은 것으로 읽는다.");

            // 전투가 끝난 뒤(보상 저장) 다음 준비 번호가 되면 지난 준비의 정찰은 이어지지 않는다.
            run.CreateBattleInput(1);
            Assert.AreEqual(BattleResultIssue.None,
                run.Apply(new BattleResult(1, BattleOutcome.Victory, BattleEndReason.EnemiesDefeated)));
            RunState afterBattle = RunState.Restore(run.Capture(2, content), content, options, out error);
            Assert.IsNotNull(afterBattle, error);
            Assert.IsFalse(afterBattle.ScoutedThisPreparation);
        }

        [Test]
        public void 정찰_줄_글은_할_수_있을_때_키와_시간과_진행률을_보이고_모자라면_이유를_보인다()
        {
            Assert.AreEqual("R 길게 누르기 - 정찰 (3시간)", EnemyIntelHud.ScoutLineText(ScoutCheck.Ok, "R", 3f, 0f));
            Assert.AreEqual("R 길게 누르기 - 정찰 (3시간) · 50%", EnemyIntelHud.ScoutLineText(ScoutCheck.Ok, "R", 3f, 0.5f));
            Assert.AreEqual("정찰 (3시간) - 시간이 부족합니다.", EnemyIntelHud.ScoutLineText(ScoutCheck.NotEnoughTime, "R", 3f, 0f));
            Assert.AreEqual(string.Empty, EnemyIntelHud.ScoutLineText(ScoutCheck.NothingHidden, "R", 3f, 0f));
            Assert.AreEqual(string.Empty, EnemyIntelHud.ScoutLineText(ScoutCheck.BattlePending, "R", 3f, 0f));
        }
    }
}
