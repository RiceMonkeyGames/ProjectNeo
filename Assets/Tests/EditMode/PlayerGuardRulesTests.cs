using NUnit.Framework;
using ProjectNeo.Combat;
using UnityEngine;

namespace ProjectNeo.Tests
{
    /// <summary>방패 방어 규칙(COMBAT-21).</summary>
    public class PlayerGuardRulesTests
    {
        [TestCase(0f, true)]
        [TestCase(59f, true)]
        [TestCase(-59f, true)]
        [TestCase(61f, false)]
        [TestCase(180f, false)]
        public void Covers_OnlyInsideTheFrontArc(float angle, bool expected)
        {
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward + Vector3.up * 3f;
            Assert.AreEqual(expected, GuardRules.Covers(Vector3.forward, direction, 120f));
        }

        [Test]
        public void Covers_WithoutDirection_IsFalse() =>
            Assert.IsFalse(GuardRules.Covers(Vector3.forward, Vector3.up, 120f));

        [Test]
        public void Reduce_TakesSeventyPercentOff() => Assert.AreEqual(3f, GuardRules.Reduce(10f, 0.7f), 0.001f);

        [Test]
        public void DefaultPoise_BlocksMeleeAndArrows_AndBreaksAtThirty()
        {
            PlayerGuardSettings settings = PlayerGuardSettings.Create();
            ActionPoise poise = ActionPoise.Interruptible(settings.Poise);
            Assert.IsFalse(ActionInterruptRules.ShouldInterrupt(poise, 10f));
            Assert.IsFalse(ActionInterruptRules.ShouldInterrupt(poise, 25f));
            Assert.IsTrue(ActionInterruptRules.ShouldInterrupt(poise, 30f));
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void State_GuardsWhileHeld()
        {
            var state = new GuardState();
            state.Tick(0.1f, true, true, false, true);
            Assert.IsTrue(state.IsGuarding);
            state.Tick(0.1f, false, true, false, true);
            Assert.IsTrue(state.IsGuarding);
            state.Tick(0.1f, false, false, false, true);
            Assert.IsFalse(state.IsGuarding);
        }

        [Test]
        public void State_PressWithSelection_DoesNotGuard_EvenAfterTheSelectionClears()
        {
            var state = new GuardState();
            state.Tick(0.1f, true, true, true, true);
            state.Tick(0.1f, false, true, false, true);
            Assert.IsFalse(state.IsGuarding, "전열을 끌던 우클릭은 방어로 바뀌지 않는다.");
            state.Tick(0.1f, true, true, false, true);
            Assert.IsTrue(state.IsGuarding);
        }

        [Test]
        public void State_Break_BlocksGuardUntilItEnds()
        {
            var state = new GuardState();
            state.Tick(0.1f, true, true, false, true);
            state.Break(1f);
            Assert.IsFalse(state.IsGuarding);
            state.Tick(0.5f, false, true, false, true);
            Assert.IsFalse(state.IsGuarding);
            state.Tick(0.6f, false, true, false, true);
            Assert.IsTrue(state.IsGuarding);
        }

        [Test]
        public void State_ParryWindow_CountsFromRaising()
        {
            var state = new GuardState();
            Assert.IsFalse(state.InParryWindow(0.2f), "들지 않았으면 패리하지 못한다.");
            state.Tick(0.1f, true, true, false, true);
            Assert.AreEqual(0f, state.RaisedSeconds);
            Assert.IsTrue(state.InParryWindow(0.2f));
            state.Tick(0.15f, false, true, false, true);
            Assert.IsTrue(state.InParryWindow(0.2f));
            state.Tick(0.1f, false, true, false, true);
            Assert.IsFalse(state.InParryWindow(0.2f), "계속 들고 있으면 패리 시간이 지난다.");
            state.Tick(0.1f, false, false, false, true);
            state.Tick(0.1f, true, true, false, true);
            Assert.IsTrue(state.InParryWindow(0.2f), "다시 들면 패리 시간이 새로 시작한다.");
        }

        [Test]
        public void State_ParryWindow_RestartsAfterBreak()
        {
            var state = new GuardState();
            state.Tick(0.1f, true, true, false, true);
            state.Tick(0.5f, false, true, false, true);
            state.Break(1f);
            Assert.IsFalse(state.InParryWindow(0.2f));
            state.Tick(1.1f, false, true, false, true);
            Assert.IsTrue(state.IsGuarding);
            Assert.IsTrue(state.InParryWindow(0.2f), "깨진 뒤 다시 들 때도 새로 든 것으로 센다.");
        }

        [TestCase(false, true, true, false, false, GuardOutcome.NotBlocked)]
        [TestCase(true, true, true, false, false, GuardOutcome.Parried)]
        [TestCase(true, true, true, false, true, GuardOutcome.Parried)]
        [TestCase(true, true, true, true, true, GuardOutcome.Blocked)]
        [TestCase(true, false, true, false, false, GuardOutcome.Blocked)]
        [TestCase(true, false, true, true, true, GuardOutcome.Broken)]
        [TestCase(true, true, false, false, false, GuardOutcome.Blocked)]
        [TestCase(true, true, false, true, true, GuardOutcome.Broken)]
        public void Resolve_ParriesOnlyMeleeInsideTheWindow(bool covers, bool melee, bool window, bool boss, bool breaks, GuardOutcome expected) =>
            Assert.AreEqual(expected, GuardRules.Resolve(covers, melee, window, boss, breaks));

        [TestCase(GuardOutcome.NotBlocked, 10f)]
        [TestCase(GuardOutcome.Blocked, 3f)]
        [TestCase(GuardOutcome.Broken, 3f)]
        [TestCase(GuardOutcome.Parried, 0f)]
        public void DamageAfter_ParryTakesNoDamage(GuardOutcome outcome, float expected) =>
            Assert.AreEqual(expected, GuardRules.DamageAfter(outcome, 10f, 0.7f), 0.001f);

        [Test]
        public void DefaultParryValues()
        {
            PlayerGuardSettings settings = PlayerGuardSettings.Create();
            Assert.AreEqual(0.2f, settings.ParryWindowSeconds, 0.0001f);
            Assert.AreEqual(1f, settings.ParryStaggerSeconds, 0.0001f);
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void State_NotAllowed_DoesNotGuard()
        {
            var state = new GuardState();
            state.Tick(0.1f, true, true, false, false);
            Assert.IsFalse(state.IsGuarding);
        }
    }
}
