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
        public void State_NotAllowed_DoesNotGuard()
        {
            var state = new GuardState();
            state.Tick(0.1f, true, true, false, false);
            Assert.IsFalse(state.IsGuarding);
        }
    }
}
