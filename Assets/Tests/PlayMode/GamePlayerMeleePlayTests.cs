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
    /// <summary>Game 씬의 플레이어 방향 근접 공격(COMBAT-23): 누르기·놓기, 방향, 방패로 거두기, 활 교체.</summary>
    [Category(PlayModeCategories.GameScene)]
    public class GamePlayerMeleePlayTests
    {
        static int cleanup;
        GameBattleController battle;
        CharacterActor player;
        PlayerMelee melee;
        CharacterModelAnimator model;
        ItemDefinition shield;
        float capture;
        bool sceneLoaded;

        [UnityOneTimeSetUp]
        public IEnumerator OneTimeSetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 30f;
            shield = ItemDefinition.CreateEquipment("melee_test_shield", EquipmentSlot.Offhand, new Cost(1));
            yield return LoadFreshGame();
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 30f;
            if (!sceneLoaded) yield return LoadFreshGame();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (sceneLoaded && battle != null && player != null && melee != null)
            {
                melee.Cancel();
                if (battle.Guard != null)
                {
                    battle.Guard.enabled = false;
                    battle.Guard.Tick(2f, false, false);
                }
                if (player.Character.BowInHand && GameSession.Flow.Phase == GamePhase.Battle)
                    battle.Bow.TrySwap();
                ItemInstance worn = player.Character.EquippedIn(EquipmentSlot.Offhand);
                if (worn != null) player.Character.TryUnequip(worn, new Inventory());
            }
            yield return null;
        }

        [UnityOneTimeTearDown]
        public IEnumerator OneTimeTearDown()
        {
            yield return UnloadAllScenes();
            if (shield != null) { Object.Destroy(shield); shield = null; }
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
            melee = battle.Melee;
            model = player.GetComponentInChildren<CharacterModelAnimator>(true);
            sceneLoaded = true;
        }

        static IEnumerator UnloadAllScenes()
        {
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("GamePlayerMeleeCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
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
            // 테스트가 입력을 직접 흘리므로 부품의 Update는 끈다.
            melee.enabled = false;
        }

        IEnumerator WaitCooldown()
        {
            for (int i = 0; i < 120 && (player.IsAttacking || player.CooldownRemaining > 0f); i++) yield return null;
        }

        [UnityTest]
        public IEnumerator HoldAndRelease_SwingsInTheChosenDirection()
        {
            Assert.IsNotNull(melee, "RunStart에 근접 수치가 연결돼 있어야 한다.");
            Assert.IsNotNull(battle.MeleeHud);
            yield return StartBattle();
            yield return WaitCooldown();

            // 위로 움직인 뒤 누르면 내려찍기를 준비한다.
            melee.Tick(0.016f, new Vector2(0f, 30f), true, true);
            Assert.IsTrue(melee.IsReady);
            Assert.AreEqual(MeleeDirection.Overhead, melee.ReadyDirection);
            Assert.IsTrue(model.MeleeReady, "모델이 준비 자세로 멈춘다.");
            Assert.IsFalse(player.IsAttacking, "누르고 있는 동안은 휘두르지 않는다.");

            // 준비하는 동안의 마우스 움직임은 이번 방향을 바꾸지 않는다.
            melee.Tick(0.3f, new Vector2(-40f, 0f), false, true);
            Assert.AreEqual(MeleeDirection.Overhead, melee.ReadyDirection);

            melee.Tick(0.016f, Vector2.zero, false, false);
            Assert.IsFalse(melee.IsReady);
            Assert.IsTrue(player.IsSwinging);
            Assert.AreEqual(MeleeDirection.Overhead, player.CurrentSwing.Direction);
            Assert.That(player.CurrentSwing.DamageMultiplier, Is.EqualTo(1f).Within(1e-4f), "오래 들고 있으면 온 힘이다(검 휘두르기 1배).");

            // 앞 공격 간격 중에 눌렀다 떼도 간격이 끝나면 휘두른다. 방향은 준비 중에 움직인 왼쪽이다.
            for (int i = 0; i < 60 && player.IsAttacking; i++) yield return null;
            Assert.Greater(player.CooldownRemaining, 0f);
            melee.Tick(0.016f, Vector2.zero, true, false);
            Assert.IsTrue(melee.IsReady);
            Assert.AreEqual(MeleeDirection.Left, melee.ReadyDirection);
            for (int i = 0; i < 120 && melee.IsReady; i++)
            {
                melee.Tick(Time.deltaTime, Vector2.zero, false, false);
                yield return null;
            }
            Assert.IsFalse(melee.IsReady);
            Assert.AreEqual(MeleeDirection.Left, player.CurrentSwing.Direction);
        }

        [UnityTest]
        public IEnumerator RaisingGuard_DropsTheReadiedAttack()
        {
            yield return StartBattle();
            yield return WaitCooldown();
            var inventory = new Inventory();
            Assert.IsTrue(player.Character.TryEquip(inventory.Add(shield), inventory));
            PlayerGuard guard = battle.Guard;
            guard.enabled = false;

            melee.Tick(0.016f, new Vector2(0f, -30f), true, true);
            Assert.AreEqual(MeleeDirection.Thrust, melee.ReadyDirection);
            guard.Tick(0.016f, true, true);
            Assert.IsTrue(guard.IsGuarding);
            melee.Tick(0.016f, Vector2.zero, false, true);
            Assert.IsFalse(melee.IsReady, "방패를 들면 준비한 공격을 거둔다.");
            Assert.IsFalse(model.MeleeReady);
            melee.Tick(0.016f, Vector2.zero, false, false);
            Assert.IsFalse(player.IsAttacking, "거둔 공격은 놓아도 나가지 않는다.");
            guard.Tick(0.016f, false, false);
        }

        [UnityTest]
        public IEnumerator BowInHand_HandsLeftClickToTheBow()
        {
            yield return StartBattle();
            PlayerInputController input = player.GetComponent<PlayerInputController>();
            Assert.IsTrue(input.MeleeHandled(), "근접 무기를 든 동안은 근접 부품이 좌클릭을 맡는다.");
            Assert.IsTrue(battle.Bow.TrySwap());
            Assert.IsFalse(input.MeleeHandled(), "활을 들면 활이 맡는다.");
            Assert.IsFalse(melee.ShowsDirection, "활을 든 동안은 방향 표시를 숨긴다.");
            Assert.IsTrue(battle.Bow.TrySwap());
        }

        /// <summary>수동 확인용 화면 캡처(Screenshots/COMBAT-23-ready.png). 자동 실행에서는 빠진다.</summary>
        [UnityTest, Explicit("Visual capture for manual review")]
        public IEnumerator Capture_ReadyPoseAndIndicator()
        {
            yield return StartBattle();
            yield return WaitCooldown();
            Cursor.lockState = CursorLockMode.Locked;
            melee.Tick(0.016f, new Vector2(0f, -30f), true, true);
            for (int i = 0; i < 20; i++)
            {
                melee.Tick(Time.deltaTime, Vector2.zero, false, true);
                yield return null;
            }
            yield return Shot("Screenshots/COMBAT-23-ready.png");
            melee.Cancel();
            // 방향마다 준비 자세와 휘두르는 순간(Screenshots/COMBAT-23-<방향>-ready/swing.png).
            var looks = new[] { new Vector2(30f, 0f), new Vector2(-30f, 0f), new Vector2(0f, 30f), new Vector2(0f, -30f) };
            foreach (Vector2 look in looks)
            {
                yield return WaitCooldown();
                melee.Tick(0.016f, look, true, true);
                for (int i = 0; i < 15; i++) { melee.Tick(Time.deltaTime, Vector2.zero, false, true); yield return null; }
                MeleeDirection direction = melee.ReadyDirection;
                yield return Shot("Screenshots/COMBAT-23-" + direction + "-ready.png");
                melee.Tick(0.016f, Vector2.zero, false, false);
                for (int i = 0; i < 5; i++) yield return null;
                yield return Shot("Screenshots/COMBAT-23-" + direction + "-swing.png");
            }
            Cursor.lockState = CursorLockMode.None;
        }

        static IEnumerator Shot(string path)
        {
            yield return new WaitForEndOfFrame();
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path)));
            System.IO.File.WriteAllBytes(path, shot.EncodeToPNG());
            Object.Destroy(shot);
        }
    }
}
