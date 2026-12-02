using NUnit.Framework;
using ProjectNeo.Combat;
using UnityEngine;

namespace ProjectNeo.Tests
{
    /// <summary>방향 근접 공격의 방향 고르기·피해·모양 규칙(COMBAT-23).</summary>
    public sealed class MeleeDirectionRulesTests
    {
        [TestCase(10f, 0f, MeleeDirection.Right)]
        [TestCase(-10f, 0f, MeleeDirection.Left)]
        [TestCase(0f, 10f, MeleeDirection.Overhead)]
        [TestCase(0f, -10f, MeleeDirection.Thrust)]
        [TestCase(8f, -6f, MeleeDirection.Right)]
        [TestCase(-3f, 9f, MeleeDirection.Overhead)]
        public void Pick_UsesTheLargerAxis(float x, float y, MeleeDirection expected)
        {
            var previous = (MeleeDirection)(((int)expected + 1) % 4);
            Assert.That(MeleeDirectionRules.Pick(x, y, 6f, previous), Is.EqualTo(expected));
        }

        [Test]
        public void Pick_BelowThreshold_KeepsPreviousDirection()
        {
            Assert.That(MeleeDirectionRules.Pick(3f, -2f, 6f, MeleeDirection.Overhead), Is.EqualTo(MeleeDirection.Overhead));
            Assert.That(MeleeDirectionRules.Pick(0f, 0f, 6f, MeleeDirection.Thrust), Is.EqualTo(MeleeDirection.Thrust));
            Assert.That(MeleeDirectionRules.Pick(float.NaN, 20f, 6f, MeleeDirection.Left), Is.EqualTo(MeleeDirection.Left));
        }

        [Test]
        public void Tracker_FirstSwingIsRight_AndRepeatsLastWithoutMovement()
        {
            var tracker = new MeleeAimTracker();
            Assert.That(tracker.Commit(6f), Is.EqualTo(MeleeDirection.Right));
            tracker.Add(0f, 20f, 0.016f, 0.15f);
            Assert.That(tracker.Commit(6f), Is.EqualTo(MeleeDirection.Overhead));
            Assert.That(tracker.Commit(6f), Is.EqualTo(MeleeDirection.Overhead), "움직임이 없으면 마지막 방향을 되풀이한다.");
            tracker.Reset();
            Assert.That(tracker.Commit(6f), Is.EqualTo(MeleeDirection.Right), "새 전투의 첫 공격은 오른쪽이다.");
        }

        [Test]
        public void Tracker_OldMovementFades()
        {
            var tracker = new MeleeAimTracker();
            tracker.Add(-20f, 0f, 0.016f, 0.15f);
            Assert.That(tracker.Preview(6f), Is.EqualTo(MeleeDirection.Left));
            // 1초가 지나면 예전 움직임은 거의 남지 않아 마지막 방향(오른쪽)을 쓴다.
            for (int i = 0; i < 60; i++) tracker.Add(0f, 0f, 1f / 60f, 0.15f);
            Assert.That(tracker.Preview(6f), Is.EqualTo(MeleeDirection.Right));
            // 최근 움직임이 오래된 움직임보다 앞선다.
            tracker.Add(-20f, 0f, 0.016f, 0.15f);
            for (int i = 0; i < 30; i++) tracker.Add(0f, 0f, 1f / 60f, 0.15f);
            tracker.Add(0f, -15f, 0.016f, 0.15f);
            Assert.That(tracker.Preview(6f), Is.EqualTo(MeleeDirection.Thrust));
        }

        [Test]
        public void ChargeMultiplier_RisesFromQuickToFull()
        {
            Assert.That(MeleeSwingRules.ChargeMultiplier(0f, 0.3f, 0.8f), Is.EqualTo(0.8f).Within(1e-5f));
            Assert.That(MeleeSwingRules.ChargeMultiplier(0.15f, 0.3f, 0.8f), Is.EqualTo(0.9f).Within(1e-5f));
            Assert.That(MeleeSwingRules.ChargeMultiplier(0.3f, 0.3f, 0.8f), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(MeleeSwingRules.ChargeMultiplier(5f, 0.3f, 0.8f), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(MeleeSwingRules.ChargeMultiplier(0f, 0f, 0.8f), Is.EqualTo(1f), "준비 시간이 0이면 늘 온 힘이다.");
        }

        [Test]
        public void ApproachMultiplier_OnlyRewardsClosingIn_AndIsCapped()
        {
            Assert.That(MeleeSwingRules.ApproachMultiplier(0f, 6f, 0.3f), Is.EqualTo(1f));
            Assert.That(MeleeSwingRules.ApproachMultiplier(-4f, 6f, 0.3f), Is.EqualTo(1f), "물러나며 쳐도 깎이지는 않는다.");
            Assert.That(MeleeSwingRules.ApproachMultiplier(3f, 6f, 0.3f), Is.EqualTo(1.15f).Within(1e-5f));
            Assert.That(MeleeSwingRules.ApproachMultiplier(20f, 6f, 0.3f), Is.EqualTo(1.3f).Within(1e-5f));
        }

        [Test]
        public void DamageAndSpeed_ThrustUsesThrustValues()
        {
            Assert.That(MeleeSwingRules.DamageRatio(MeleeDirection.Thrust, 1f, 0.85f), Is.EqualTo(0.85f));
            Assert.That(MeleeSwingRules.DamageRatio(MeleeDirection.Overhead, 1f, 0.85f), Is.EqualTo(1f));
            Assert.That(MeleeSwingRules.DamageRatio(MeleeDirection.Left, 1f, 0.85f), Is.EqualTo(1f));
            Assert.That(MeleeSwingRules.SpeedRatio(MeleeDirection.Thrust, 1f, 1.2f), Is.EqualTo(1.2f));
            Assert.That(MeleeSwingRules.SpeedRatio(MeleeDirection.Right, 1f, 1.2f), Is.EqualTo(1f));
        }

        [Test]
        public void InShape_ComparesFlatAngle()
        {
            Assert.IsTrue(MeleeSwingRules.InShape(0f, 1f, 1f, 1f, 70f), "45도는 넓은 휘두르기 안이다.");
            Assert.IsFalse(MeleeSwingRules.InShape(0f, 1f, 1f, 1f, 15f), "45도는 찌르기 밖이다.");
            Assert.IsTrue(MeleeSwingRules.InShape(0f, 1f, 0.1f, 1f, 15f));
            Assert.IsFalse(MeleeSwingRules.InShape(0f, 1f, 0f, -1f, 70f), "뒤는 맞지 않는다.");
            Assert.IsTrue(MeleeSwingRules.InShape(0f, 1f, 0f, 0f, 15f), "몸 위치가 같으면 안으로 본다.");
        }

        [Test]
        public void Settings_BuildSwing_CombinesWeaponChargeAndShape()
        {
            var weapon = MeleeSwingProfile.Create(1.1f, 1f, 0.8f, 1.25f);
            var settings = PlayerMeleeSettings.Create(MeleeSwingProfile.Create(), readySeconds: 0.3f, quickReleaseDamage: 0.8f);
            try
            {
                MeleeSwing thrust = settings.BuildSwing(MeleeDirection.Thrust, weapon, 0.3f, Vector3.forward);
                Assert.That(thrust.DamageMultiplier, Is.EqualTo(0.8f).Within(1e-5f));
                Assert.That(thrust.Speed, Is.EqualTo(1.25f).Within(1e-5f));
                Assert.That(thrust.HalfAngle, Is.EqualTo(settings.HalfAngle(MeleeDirection.Thrust)));
                Assert.That(thrust.ReachMultiplier, Is.GreaterThan(settings.Reach(MeleeDirection.Right)), "찌르기가 더 길다.");
                Assert.That(thrust.ClipIndex, Is.EqualTo(settings.Clip(MeleeDirection.Thrust)));
                Assert.That(thrust.BounceRecoilSeconds, Is.EqualTo(settings.BounceRecoilSeconds));

                MeleeSwing quick = settings.BuildSwing(MeleeDirection.Left, weapon, 0f, Vector3.zero);
                Assert.That(quick.DamageMultiplier, Is.EqualTo(1.1f * 0.8f).Within(1e-5f), "바로 놓으면 덜 아프다.");
                Assert.That(quick.HalfAngle, Is.GreaterThan(thrust.HalfAngle), "옆 휘두르기가 더 넓다.");

                MeleeSwing fallback = settings.BuildSwing(MeleeDirection.Thrust, null, 1f, Vector3.zero);
                Assert.That(fallback.DamageMultiplier, Is.EqualTo(0.85f).Within(1e-5f), "무기 값이 없으면 기본값을 쓴다.");
            }
            finally
            {
                Object.DestroyImmediate(settings.DefaultSwing);
                Object.DestroyImmediate(settings);
                Object.DestroyImmediate(weapon);
            }
        }

        [Test]
        public void ReleasePlaybackSpeed_LandsTheBladeOnTheImpact()
        {
            // 준비 자세에서 닿는 순간까지 0.2초 남았고 타격은 0.1초 뒤 → 2배로 돌린다.
            Assert.That(MeleeSwingRules.ReleasePlaybackSpeed(0.3f, 0.1f, 0.1f, 1f), Is.EqualTo(2f).Within(1e-4f));
            // 빠른 무기(1.25배)는 타격이 더 일찍 오니 더 빨리 돌린다.
            Assert.That(MeleeSwingRules.ReleasePlaybackSpeed(0.3f, 0.1f, 0.1f, 1.25f), Is.EqualTo(2.5f).Within(1e-4f));
            Assert.AreEqual(4f, MeleeSwingRules.ReleasePlaybackSpeed(1f, 0f, 0.1f, 1f), "너무 빠르면 4배에서 멈춘다.");
            Assert.AreEqual(0.25f, MeleeSwingRules.ReleasePlaybackSpeed(0.3f, 0.3f, 0.2f, 1f), "남은 동작이 없어도 멈추지 않는다.");
            Assert.AreEqual(4f, MeleeSwingRules.ReleasePlaybackSpeed(0.3f, 0.1f, 0f, 1f), "타격이 즉시면 가장 빠르게.");
        }
    }
}
