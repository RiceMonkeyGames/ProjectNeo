using System.Collections;
using NUnit.Framework;
using ProjectNeo.Combat;
using ProjectNeo.Controls;
using ProjectNeo.Flow;
using ProjectNeo.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ProjectNeo.Tests
{
    /// <summary>UI-11: 옵션 창의 키 바꾸기가 게임 입력과 키 안내에 바로 반영되고, 전투 중 Esc 메뉴가 시간을 멈춘다.</summary>
    [Category(PlayModeCategories.GameScene)]
    public class OptionsWindowPlayTests
    {
        static int cleanup;
        GameBattleController battle;
        Keyboard keyboard;
        FocusIndependentInputScope scope;

        [SetUp]
        public void SetUp()
        {
            GameSession.Reset();
            KeyBindings.ResetAll();
            scope = new FocusIndependentInputScope();
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.RemoveDevice(keyboard);
            scope.Dispose();
            KeyBindings.ResetAll();
            Scene empty = SceneManager.CreateScene("OptionsWindowCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
            Assert.AreEqual(1f, Time.timeScale, "closing the scene never leaves time stopped");
            Assert.IsFalse(GamePause.OptionsOpen);
            GameSession.Reset();
        }

        IEnumerator OpenGame()
        {
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null; yield return null;
            battle = Object.FindAnyObjectByType<GameBattleController>();
        }

        IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        [UnityTest]
        public IEnumerator Rebinding_FromThePauseMenu_ChangesTheLiveKeyAndTheGuide()
        {
            yield return OpenGame();
            Assert.IsTrue(battle.PauseMenu.Open());
            battle.PauseMenu.OpenOptions();
            OptionsWindow options = battle.PauseMenu.Options;
            Assert.IsTrue(options.IsOpen);
            options.Show(KeyTab.Preparation);
            options.Row(KeyActionId.Equipment).Cap.GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(KeyActionId.Equipment, options.Capturing);
            yield return null;
            yield return Press(Key.N);
            Assert.IsNull(options.Capturing);
            Assert.AreEqual("N", options.Row(KeyActionId.Equipment).Key.text);
            Assert.IsTrue(options.Row(KeyActionId.Equipment).Reset.activeSelf);

            yield return Press(Key.Escape);
            Assert.IsFalse(options.IsOpen, "Esc closes the options window");
            Assert.IsTrue(battle.PauseMenu.IsOpen, "the same Esc does not close the pause menu");
            yield return Press(Key.Escape);
            Assert.IsFalse(battle.PauseMenu.IsOpen);

            var interaction = Object.FindAnyObjectByType<PreparationInteraction>();
            Assert.AreEqual("N", interaction.EquipmentKey);
            StringAssert.Contains("N", PrepHudText.KeyList(Object.FindAnyObjectByType<KeyListHud>().Build()));
            int opened = 0;
            interaction.EquipmentRequested += () => opened++;
            yield return Press(Key.I);
            Assert.AreEqual(0, opened, "the old key no longer works");
            yield return Press(Key.N);
            Assert.AreEqual(1, opened, "the new key works at once");
        }

        [UnityTest]
        public IEnumerator Conflict_AsksBeforeSwapping_AndEscapeCancels()
        {
            yield return OpenGame();
            battle.PauseMenu.Open();
            battle.PauseMenu.OpenOptions();
            OptionsWindow options = battle.PauseMenu.Options;
            options.Show(KeyTab.Battle);
            options.BeginCapture(KeyActionId.Skill1);
            options.Submit("<Keyboard>/x");
            Assert.IsTrue(options.IsConfirming);
            Assert.AreEqual("<Keyboard>/z", KeyBindings.Current.Path(KeyActionId.Skill1));
            yield return null; yield return null;
            yield return Press(Key.Escape);
            Assert.IsFalse(options.IsConfirming);
            Assert.IsTrue(options.IsOpen);
            Assert.IsFalse(KeyBindings.Current.HasCustom);

            options.BeginCapture(KeyActionId.Skill1);
            options.Submit("<Keyboard>/x");
            options.Confirm();
            Assert.AreEqual("<Keyboard>/z", KeyBindings.Current.Path(KeyActionId.Skill2));
            options.RequestResetAll();
            Assert.IsTrue(KeyBindings.Current.HasCustom, "reset-all asks first");
            options.Confirm();
            Assert.IsFalse(KeyBindings.Current.HasCustom);
        }

        [UnityTest]
        public IEnumerator BattleMenu_StopsTime_HidesSave_AndEscapeResumes()
        {
            yield return OpenGame();
            Assert.IsTrue(GameSession.Flow.StartBattle());
            yield return null; yield return null;
            yield return Press(Key.Escape);
            GamePauseMenu menu = battle.PauseMenu;
            Assert.IsTrue(menu.IsOpen);
            Assert.IsTrue(GamePause.IsPaused);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
            Assert.IsNull(GameObject.Find("Button_SaveAndReturn"), "battles are never saved");
            Assert.IsFalse(menu.SaveAndReturnToTitle());

            menu.OpenOptions();
            yield return null;
            yield return Press(Key.Escape);
            Assert.IsTrue(menu.IsOpen);
            Assert.IsTrue(GamePause.IsPaused, "closing the options keeps the battle paused");

            yield return Press(Key.Escape);
            Assert.IsFalse(menu.IsOpen);
            Assert.IsFalse(GamePause.IsPaused);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Movement_FollowsTheReboundKey()
        {
            yield return OpenGame();
            var player = Object.FindAnyObjectByType<ProjectNeo.Characters.PlayerInputController>();
            Assert.IsTrue(KeyBindings.Bind(KeyActionId.MoveForward, "<Keyboard>/n", false));
            Cursor.lockState = CursorLockMode.Locked;
            for (int i = 0; i < 5; i++) yield return null;
            Vector3 start = player.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.N));
            for (int i = 0; i < 30; i++) yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Vector3 moved = player.transform.position - start;
            moved.y = 0f;
            Assert.Greater(moved.magnitude, 0.05f);
        }

        [UnityTest]
        public IEnumerator Title_OpensTheOptions_FromTheSettingsButton()
        {
            yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
            yield return null;
            var title = Object.FindAnyObjectByType<TitleScreen>();
            GameObject.Find("Button_Options").GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(title.Options.IsOpen);
            yield return Press(Key.Escape);
            Assert.IsFalse(title.Options.IsOpen);
        }
    }
}
