using System.Collections;
using NUnit.Framework;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Economy;
using ProjectNeo.Flow;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>Game 씬의 플레이어 활(COMBAT-20): 기본 활, 교체, 쏘기, 화살 수, 보급, 마치콜레이션.</summary>
    [Category(PlayModeCategories.GameScene)]
    public class GamePlayerBowPlayTests
    {
        static int cleanup;
        GameBattleController battle;
        CharacterActor player;
        PlayerBow bow;
        Vector3 startPosition;
        float capture;
        bool sceneLoaded;
        bool sceneDirty;

        [UnityOneTimeSetUp]
        public IEnumerator OneTimeSetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 30f;
            yield return LoadFreshGame();
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 30f;
            if (!sceneLoaded || sceneDirty)
                yield return LoadFreshGame();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (sceneLoaded && !sceneDirty && battle != null && player != null && bow != null)
            {
                if (battle.PauseMenu != null && battle.PauseMenu.IsOpen) battle.PauseMenu.Close();
                ProjectNeo.Controls.GamePause.Resume();
                bow.enabled = false;
                bow.enabled = true;
                if (player.Character.BowInHand && GameSession.Flow.Phase == GamePhase.Battle)
                    bow.TrySwap();
                bow.Quiver.Refill();
                var motor = player.GetComponent<CharacterController>();
                motor.enabled = false;
                player.transform.position = startPosition;
                motor.enabled = true;
                player.Health.Heal(player.Health.Maximum);
                var model = player.GetComponentInChildren<CharacterModelAnimator>(true);
                if (model != null) model.AimPointOverride = null;
            }
            yield return null;
        }

        [UnityOneTimeTearDown]
        public IEnumerator OneTimeTearDown()
        {
            yield return UnloadAllScenes();
            GameSession.Reset(); Time.captureDeltaTime = capture;
        }

        IEnumerator LoadFreshGame()
        {
            if (sceneLoaded) yield return UnloadAllScenes();
            GameSession.Reset();
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null; yield return null;
            battle = Object.FindAnyObjectByType<GameBattleController>();
            player = Object.FindAnyObjectByType<PlayerInputController>().GetComponent<CharacterActor>();
            bow = battle.Bow;
            startPosition = player.transform.position;
            sceneLoaded = true;
            sceneDirty = false;
        }

        static IEnumerator UnloadAllScenes()
        {
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("GamePlayerBowCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
        }

        IEnumerator EnsurePreparation()
        {
            if (GameSession.Flow.Phase != GamePhase.Preparation)
                yield return LoadFreshGame();
        }

        IEnumerator StartBattle()
        {
            if (GameSession.Flow.Phase == GamePhase.Preparation)
            {
                for (int i = 0; i < 300 && !battle.CanStart; i++) yield return null;
                Assert.IsTrue(battle.TryStartBattle());
                yield return null; yield return null;
            }
            else if (GameSession.Flow.Phase != GamePhase.Battle)
            {
                yield return LoadFreshGame();
                for (int i = 0; i < 300 && !battle.CanStart; i++) yield return null;
                Assert.IsTrue(battle.TryStartBattle());
                yield return null; yield return null;
            }
        }

        [UnityTest, Order(0)]
        public IEnumerator NewRun_StartsWithBasicBow_AndCannotSwapInPreparation()
        {
            yield return EnsurePreparation();
            Assert.IsNotNull(bow, "RunStart에 활 수치가 연결돼 있어야 한다.");
            Assert.AreEqual("item_hunting_bow", player.Character.EquippedIn(EquipmentSlot.Bow).Definition.Id);
            Assert.IsFalse(bow.TrySwap());
            Assert.IsFalse(player.Character.BowInHand);
            yield break;
        }

        [UnityTest, Order(1)]
        public IEnumerator Battle_SwapDrawRelease_SpendsOneArrow_ShortDrawSpendsNone()
        {
            yield return StartBattle();
            Assert.IsTrue(bow.TrySwap());
            Assert.AreEqual(AttackKind.Projectile, player.Profile.AttackKind);
            Vector3 aim = player.AimPoint + player.transform.forward * 20f;

            Assert.IsTrue(bow.BeginDraw());
            Assert.IsFalse(bow.Release(aim), "너무 짧게 당기면 쏘지 않는다.");
            Assert.AreEqual(30, bow.Quiver.Count);

            Assert.IsTrue(bow.BeginDraw());
            bow.TickDraw(1f);
            Assert.IsTrue(bow.Release(aim));
            Assert.AreEqual(29, bow.Quiver.Count);

            Assert.IsTrue(bow.TrySwap());
            Assert.AreEqual(AttackKind.Melee, player.Profile.AttackKind);
            Assert.IsFalse(bow.BeginDraw(), "근접 무기를 들면 활을 당기지 않는다.");
        }

        [UnityTest, Order(1)]
        public IEnumerator Pause_CancelsDraw_WithoutShooting()
        {
            yield return StartBattle();
            Assert.IsTrue(bow.TrySwap());
            Cursor.lockState = CursorLockMode.Locked;
            Assert.IsTrue(bow.BeginDraw());
            bow.TickDraw(1f);
            Assert.IsTrue(battle.PauseMenu.Open());
            Assert.IsTrue(ProjectNeo.Controls.GamePause.IsPaused);
            yield return null;
            Assert.IsFalse(bow.IsDrawing);
            Assert.AreEqual(30, bow.Quiver.Count);
            battle.PauseMenu.Close();
        }

        [UnityTest, Order(1)]
        public IEnumerator Resupply_AtCourtyardPoint_RefillsAfterTwoSeconds_HitCancels()
        {
            yield return StartBattle();
            bow.Quiver.TrySpend();
            Vector3 point = Object.FindAnyObjectByType<GameFacilities>().StartConfig.PlayerBow.SupplyPosition;
            var motor = player.GetComponent<CharacterController>();
            motor.enabled = false;
            player.transform.position = point;
            motor.enabled = true;

            Assert.IsFalse(bow.TickResupply(1.5f, true, true));
            player.ReceiveDamage(1f);
            Assert.IsFalse(bow.TickResupply(1.5f, false, true), "맞으면 취소된다.");
            Assert.AreEqual(29, bow.Quiver.Count);
            Assert.IsFalse(bow.TickResupply(1.5f, true, true));
            Assert.IsTrue(bow.TickResupply(0.6f, false, true));
            Assert.AreEqual(30, bow.Quiver.Count);
        }

        [UnityTest, Order(1)]
        public IEnumerator HoldingBow_UsesGateOpening_MeleeDoesNot()
        {
            yield return StartBattle();
            Assert.Greater(ShotOpening.Active.Count, 0, "성문 위에 구멍이 있다.");
            ShotOpening opening = ShotOpening.Active[0];
            Assert.IsFalse(opening.CanBeUsedBy(player));
            Assert.IsTrue(bow.TrySwap());
            Assert.IsTrue(opening.CanBeUsedBy(player));
        }

        [UnityTest, Order(1)]
        public IEnumerator Model_KeepsAimThroughRelease_AndDoesNotRedrawByItself()
        {
            yield return StartBattle();
            var model = player.GetComponentInChildren<CharacterModelAnimator>(true);
            Assert.IsTrue(bow.TrySwap());
            Cursor.lockState = CursorLockMode.Locked;
            Assert.IsTrue(bow.BeginDraw());
            for (int i = 0; i < 90 && model.BowPhase != BowDrawPhase.Holding; i++) yield return null;
            Assert.AreEqual(BowDrawPhase.Holding, model.BowPhase);
            Vector3 aim = player.AimPoint + player.transform.forward * 20f;
            model.AimPointOverride = aim;
            Assert.IsTrue(bow.Release(aim));
            yield return null; yield return null;
            Assert.AreEqual(BowDrawPhase.Releasing, model.BowPhase);
            Assert.IsTrue(model.AimPointOverride.HasValue, "쏘는 동작 동안 쏜 방향을 본다.");

            for (int i = 0; i < 120; i++)
            {
                Assert.AreNotEqual(BowDrawPhase.Drawing, model.BowPhase, "입력 없이 다시 당기지 않는다.");
                yield return null;
            }
            Assert.AreEqual(BowDrawPhase.Lowered, model.BowPhase);
            Assert.IsFalse(model.AimPointOverride.HasValue, "활을 내리면 조준을 지운다.");
        }

        [UnityTest, Order(1)]
        public IEnumerator Model_HoldsBowWhileSwapped_AndMeleeAfter()
        {
            yield return StartBattle();
            var model = player.GetComponentInChildren<CharacterModelAnimator>(true);
            Transform melee = model.Weapon;
            Assert.IsTrue(bow.TrySwap());
            yield return null;
            Assert.IsTrue(model.HoldsBow);
            Assert.AreNotSame(melee, model.Weapon);
            Assert.IsTrue(bow.TrySwap());
            yield return null;
            Assert.IsFalse(model.HoldsBow);
            Assert.AreSame(melee, model.Weapon);
        }
    }
}
