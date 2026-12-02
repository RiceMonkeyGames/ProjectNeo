using NUnit.Framework;
using ProjectNeo.Combat;

namespace ProjectNeo.Tests
{
    public sealed class PlayerAirAnimationTests
    {
        [Test]
        public void Jump_OverridesStaleGroundContact_ThenFallsAndLands()
        {
            var air = new PlayerAirAnimation();
            Assert.That(air.Tick(0.016f, true, true, 5f, false, 0.1f, 0.18f), Is.EqualTo(PlayerAirAnimation.Jump));
            Assert.That(air.Tick(0.016f, false, true, -1f, false, 0.1f, 0.18f), Is.EqualTo(PlayerAirAnimation.Fall));
            Assert.That(air.Tick(0.016f, true, false, -4f, false, 0.1f, 0.18f), Is.EqualTo(PlayerAirAnimation.Land));
            Assert.That(air.Tick(0.2f, true, false, -4f, false, 0.1f, 0.18f), Is.Null);
        }

        [Test]
        public void Stairs_DoNotTriggerFall_ButWalkingOffLedgeDoes()
        {
            var air = new PlayerAirAnimation();
            Assert.That(air.Tick(0.04f, false, false, -4f, false, 0.1f, 0.18f), Is.Null);
            Assert.That(air.Tick(0.016f, true, false, -4f, false, 0.1f, 0.18f), Is.Null);
            Assert.That(air.Tick(0.11f, false, false, -6f, false, 0.1f, 0.18f), Is.EqualTo(PlayerAirAnimation.Fall));
        }

        [Test]
        public void Suspension_CancelsAirHistory_AndAllowsImmediateNewJump()
        {
            var air = new PlayerAirAnimation();
            air.Tick(0.2f, false, true, -3f, false, 0.1f, 0.18f);
            Assert.That(air.Tick(0.1f, false, false, 0f, true, 0.1f, 0.18f), Is.Null);
            Assert.That(air.Tick(0.016f, true, false, 0f, false, 0.1f, 0.18f), Is.Null);
            Assert.That(air.Tick(0.016f, true, true, 5f, false, 0.1f, 0.18f), Is.EqualTo(PlayerAirAnimation.Jump));
        }

        [Test]
        public void JumpDuringLanding_IsNotHeldByLandingRecovery()
        {
            var air = new PlayerAirAnimation();
            air.Tick(0.016f, false, true, -1f, false, 0.1f, 0.18f);
            air.Tick(0.016f, true, false, 0f, false, 0.1f, 0.18f);
            Assert.That(air.Tick(0.016f, true, true, 5f, false, 0.1f, 0.18f), Is.EqualTo(PlayerAirAnimation.Jump));
        }
    }
}
