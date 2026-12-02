using System.Collections;
using NUnit.Framework;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Flow;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    public sealed class PlayerAnimationPlayTests
    {
        static int cleanup;
        float capture;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            capture = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            GameSession.Reset();
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("PlayerAnimationCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty)
                    yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
            GameSession.Reset();
            Time.captureDeltaTime = capture;
        }

        [UnityTest]
        public IEnumerator Melee_JumpFallLand_ReturnsToLocomotion() => CheckJump(false);

        [UnityTest]
        public IEnumerator Bow_JumpFallLand_DoesNotLeaveArcheryLegsInAir() => CheckJump(true);

        IEnumerator CheckJump(bool bow)
        {
            var input = Object.FindAnyObjectByType<PlayerInputController>();
            var view = input.GetComponentInChildren<CharacterModelAnimator>();
            var animator = view.GetComponentInChildren<Animator>();
            Assert.That(view.Profile.PlayerLocomotion, Is.True);
            Assert.That(animator.applyRootMotion, Is.False);
            if (bow)
            {
                var battle = Object.FindAnyObjectByType<GameBattleController>();
                for (int i = 0; i < 300 && !battle.CanStart; i++) yield return null;
                Assert.That(battle.TryStartBattle(), Is.True);
                yield return null;
                Assert.That(battle.Bow.TrySwap(), Is.True);
                Assert.That(view.Profile.PlayerLocomotion, Is.True);
            }
            for (int i = 0; i < 120 && !input.IsGrounded; i++) yield return null;
            Assert.That(input.TryJump(), Is.True);
            bool rise = false, fall = false, land = false;
            for (int i = 0; i < 150; i++)
            {
                yield return null;
                rise |= InState(animator, PlayerAirAnimation.Jump);
                fall |= InState(animator, PlayerAirAnimation.Fall);
                land |= InState(animator, PlayerAirAnimation.Land);
                if (bow && fall) Assert.That(animator.GetLayerWeight(CharacterModelAnimator.BowLegsLayer), Is.LessThan(0.01f));
                if (land && !input.IsJumping && InState(animator, CharacterModelAnimator.LocomotionState)) break;
            }
            Assert.That(rise && fall && land, Is.True, "Expected rising, falling and landing motions on the actual Game player.");
            Assert.That(input.IsGrounded, Is.True);
            Assert.That(InState(animator, CharacterModelAnimator.LocomotionState), Is.True);
        }

        static bool InState(Animator animator, string state)
        {
            int hash = Animator.StringToHash(state);
            return animator.GetCurrentAnimatorStateInfo(0).shortNameHash == hash
                || (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).shortNameHash == hash);
        }
    }
}
