using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectNeo.Characters;
using ProjectNeo.Flow;
using ProjectNeo.Squads;
using ProjectNeo.UI;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using ProjectNeo.Run;

namespace ProjectNeo.Tests
{
    /// <summary>저장된 Title·Game 씬으로 타이틀 → 게임 → 타이틀 흐름을 확인한다. 실제 버튼 클릭은 직접 확인 대상이다.</summary>
    [Category(PlayModeCategories.GameScene)]
    public class GameFlowPlayTests
    {
        static int cleanupCount;

        string saveDirectory;
        float capture;

        // 타이틀에서 시작하는 테스트가 실제 저장 폴더를 읽거나 쓰지 않게 임시 폴더를 쓴다(META-01).
        [SetUp]
        public void SetUp()
        {
            capture = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 30f;
            GameSession.Reset();
            saveDirectory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ProjectNeoFlowPlayTests_" + System.Guid.NewGuid().ToString("N"));
            GameSession.UseSaveStore(new ProjectNeo.Meta.MetaSaveStore(saveDirectory));
        }

        // 씬을 통째로 바꾸는 테스트이므로 끝나면 빈 씬만 남겨 다른 테스트에 카메라·UI가 남지 않게 한다.
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("GameFlowTestCleanup" + cleanupCount++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene != empty) yield return SceneManager.UnloadSceneAsync(scene);
            }
            GameSession.Reset();
            GameSession.UseSaveStore(null);
            Time.captureDeltaTime = capture;
            if (System.IO.Directory.Exists(saveDirectory)) System.IO.Directory.Delete(saveDirectory, true);
        }

        // 누르기 판정(PreparationInteraction)은 실제 시간(Time.unscaledDeltaTime)으로 센다. 프레임 수로 끊으면 Editor가 빠르게 돌 때
        // 정한 시간을 다 채우지 못하므로, 실제 시간으로 채우고 멈춘 Editor만 실제 시계 마감으로 막는다(QA-battle-hold-test).
        static IEnumerator StepUnscaled(float seconds)
        {
            float elapsed = 0f;
            double deadline = Time.realtimeSinceStartupAsDouble + seconds + 5d;
            while (elapsed < seconds && Time.realtimeSinceStartupAsDouble < deadline)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
        }

        /// <summary>조건이 될 때까지 실제 시간으로 최대 <paramref name="seconds"/>초 기다린다.</summary>
        static IEnumerator WaitUnscaled(System.Func<bool> done, float seconds)
        {
            float elapsed = 0f;
            double deadline = Time.realtimeSinceStartupAsDouble + seconds + 5d;
            while (!done() && elapsed < seconds && Time.realtimeSinceStartupAsDouble < deadline)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
        }

        [UnityTest]
        public IEnumerator 타이틀에서_고른_슬롯의_메타를_불러와_시작하고_빈_슬롯_삭제는_확인을_요구하지_않는다()
        {
            var saved = new ProjectNeo.Meta.MetaProgress { commanderLevel = 5, unlockPoints = 40 };
            GameSession.SaveStore.Save(1, saved);
            yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
            yield return null;
            var title = Object.FindAnyObjectByType<TitleScreen>();
            Transform panel = title.transform.Find("SlotPanel");
            Assert.IsNotNull(panel.Find("Button_Slot 3"), "Title 씬에 저장 슬롯 버튼 3개가 있어야 한다.");
            StringAssert.Contains("Lv 5", title.SlotText(1));
            int last = GameSession.SaveStore.GetLastSlot();
            Assert.AreEqual(last, title.SelectedSlot, "마지막에 쓴 슬롯이 골라져 있다.");
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(i == last, title.IsSlotHighlighted(i), "고른 슬롯 카드에만 금색 테두리가 켜진다(UI-10).");
            title.SelectSlot(2);
            Assert.IsTrue(title.IsSlotHighlighted(2));
            Assert.IsFalse(title.IsSlotHighlighted(last == 2 ? 0 : last));

            title.SelectSlot(0);
            title.DeleteSelectedSlot();
            Assert.AreEqual(ProjectNeo.Meta.MetaLoadStatus.Empty, GameSession.SaveStore.Inspect(0).Status, "빈 슬롯은 지울 것이 없다.");
            Assert.AreEqual(ProjectNeo.Meta.MetaLoadStatus.Loaded, GameSession.SaveStore.Inspect(1).Status, "다른 슬롯은 그대로다.");

            title.SelectSlot(1);

            title.StartGame();
            Assert.IsTrue(title.IsExpeditionOpen, "새 게임은 출정 준비 화면을 연다(UI-05).");
            title.Ascension.StartSelected();
            yield return WaitForActiveScene("Game");

            Assert.AreEqual(1, GameSession.ActiveSlot);
            Assert.AreEqual(5, GameSession.Meta.commanderLevel);
            GameSession.Meta.unlockPoints += 3;
            Assert.IsTrue(GameSession.SaveMeta());
            Assert.AreEqual(43, GameSession.SaveStore.Inspect(1).Progress.unlockPoints);
            Assert.AreEqual(1, GameSession.SaveStore.GetLastSlot());
        }

        [UnityTest]
        public IEnumerator Title_StartsOnMainMenu_StartOpensSlotWindow_BackReturns()
        {
            yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
            yield return null;
            var title = Object.FindAnyObjectByType<TitleScreen>();
            GameObject main = title.transform.Find("Panel").gameObject;
            GameObject slots = title.transform.Find("SlotPanel").gameObject;
            Assert.IsTrue(main.activeSelf, "타이틀은 메인 화면부터 보인다(UI-05).");
            Assert.IsFalse(slots.activeSelf);
            Assert.IsFalse(title.IsSlotMenuOpen);
            Assert.IsNotNull(main.transform.Find("Button_Start"));
            Assert.IsNotNull(main.transform.Find("Button_Quit"));
            Assert.IsNull(main.transform.Find("Button_Unlocks"), "해금은 슬롯을 고른 뒤 슬롯 창에서 연다.");

            main.transform.Find("Button_Start").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.IsTrue(title.IsSlotMenuOpen);
            Assert.IsFalse(main.activeSelf);
            foreach (string name in new[] { "Button_Slot 1", "Button_Continue", "Button_New Game", "Button_Delete slot", "Button_Back" })
                Assert.IsNotNull(slots.transform.Find(name), name);
            Assert.IsNull(slots.transform.Find("Button_Unlocks"), "해금은 슬롯 창이 아니라 출정 준비 화면에 있다.");

            title.SelectSlot(0);
            slots.transform.Find("Button_New Game").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.IsTrue(title.IsExpeditionOpen, "새 게임은 출정 준비 화면을 연다.");
            Assert.AreEqual("Title", SceneManager.GetActiveScene().name, "출정 전에는 게임에 들어가지 않는다.");
            Assert.IsFalse(slots.activeSelf, "출정 준비는 팝업이 아니라 다음 단계라 슬롯 창을 숨긴다.");
            Assert.IsFalse(main.activeSelf);
            Transform window = title.transform.Find("AscensionOverlay/Window");
            // UI-06 시안 C: 난이도 카드(단계 / 해금 단계 줄)와 해금 카드(고른 슬롯의 보유 포인트).
            StringAssert.StartsWith("승천 ", title.Ascension.LevelText);
            StringAssert.DoesNotContain("<", title.Ascension.LevelText, "좌우 화살표는 버튼이라 단계 글에 넣지 않는다.");
            Assert.IsNotEmpty(title.Ascension.UnlockedText);
            StringAssert.Contains($">{GameSession.SaveStore.Inspect(0).Progress.unlockPoints}<", title.ExpeditionPointsText);
            Assert.IsNotNull(window.Find("Button_Unlocks"));
            window.Find("Button_Unlocks").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.IsTrue(title.Unlocks.IsOpen);
            Assert.Greater(title.transform.Find("UnlockOverlay").GetSiblingIndex(), title.transform.Find("AscensionOverlay").GetSiblingIndex(),
                "해금 창은 출정 준비 화면 위에 그려진다.");
            window.Find("Button_Cancel").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.IsFalse(title.IsExpeditionOpen);
            Assert.IsFalse(title.Unlocks.IsOpen, "뒤로 가면 열린 해금 창도 닫힌다.");
            Assert.IsTrue(title.IsSlotMenuOpen, "출정 준비의 뒤로는 슬롯 창으로 돌아간다.");
            slots.transform.Find("Button_Back").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.IsFalse(title.IsSlotMenuOpen);
            Assert.IsTrue(main.activeSelf);
        }

        [UnityTest]
        public IEnumerator 타이틀에서_저장된_슬롯을_초기화하면_한_번에_지워진다()
        {
            GameSession.SaveStore.Save(2, new ProjectNeo.Meta.MetaProgress { commanderLevel = 3 });
            yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
            yield return null;
            var title = Object.FindAnyObjectByType<TitleScreen>();

            var deleteLabel = title.transform.Find("SlotPanel/Button_Delete slot").GetComponentInChildren<TMPro.TMP_Text>();
            string defaultCaption = deleteLabel.text;
            Assert.AreEqual("초기화", defaultCaption);
            title.SelectSlot(2);
            title.DeleteSelectedSlot();
            Assert.AreEqual(ProjectNeo.Meta.MetaLoadStatus.Empty, GameSession.SaveStore.Inspect(2).Status, "한 번 누르면 바로 초기화된다(UI-10).");
            Assert.AreEqual(defaultCaption, title.DeleteText);
            StringAssert.Contains("비어 있음", title.SlotText(2));
        }

        static IEnumerator WaitForActiveScene(string name)
        {
            for (int frame = 0; frame < 300 && SceneManager.GetActiveScene().name != name; frame++) yield return null;
            Assert.AreEqual(name, SceneManager.GetActiveScene().name);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AuthoredTitleAndPreparationUi_UsesKoreanAndHangulFont()
        {
            Assert.IsTrue(TMPro.TMP_Settings.fallbackFontAssets.Exists(f => f != null && f.name == "NotoSansKR SDF"),
                "UI-04: the Noto Sans KR font must be a global TMP fallback.");
            int koreanLabels = 0;
            foreach (string sceneName in new[] { "Title", "Game" })
            {
                yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
                yield return null;
                Scene scene = SceneManager.GetActiveScene();
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (var label in root.GetComponentsInChildren<TMPro.TMP_Text>(true))
                    {
                        Assert.IsNotNull(label.font, sceneName + "/" + label.name + " needs a project font.");
                        Assert.IsFalse(label.font.name.Contains("Malgun"), "UI must not use an OS font.");
                        if (!System.Text.RegularExpressions.Regex.IsMatch(label.text, "[\\uAC00-\\uD7A3]")) continue;
                        koreanLabels++;
                        Assert.IsTrue(label.font.HasCharacters(label.text, out uint[] missing, true, true),
                            sceneName + "/" + label.name + " cannot draw " + (missing == null ? 0 : missing.Length) + " characters: " + label.text);
                    }
                    foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        Assert.IsNotNull(component, sceneName + " has a missing script.");
                        Assert.AreNotEqual("RuntimeSystemFont", component.GetType().Name);
                    }
                }
                if (sceneName == "Game")
                {
                    var hud = Object.FindAnyObjectByType<GameFlowHud>();
                    StringAssert.Contains("준비 - 스테이지 1", hud.PhaseText);
                    // UI-06: 부대 키는 아래 안내 줄 대신 H 전체 키 목록에 있다.
                    var keyList = Object.FindAnyObjectByType<KeyListHud>();
                    Assert.IsNotNull(keyList, "Game 씬에 전체 키 목록이 있어야 한다(ProjectNeo/Setup/Preparation HUD (UI-06)).");
                    StringAssert.Contains("부대 선택", PrepHudText.KeyList(keyList.Build()));
                }
            }
            Assert.Greater(koreanLabels, 10, "Title and Game captions are authored in Korean (UI-04).");
        }

        [UnityTest]
        public IEnumerator BattleHold_CancelsOnReleaseAndStartsOnceAtCurrentWallPose()
        {
            using var inputScope = new FocusIndependentInputScope();
            var originalKeyboard = Keyboard.current;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
                var interaction = Object.FindAnyObjectByType<PreparationInteraction>();
                var battle = Object.FindAnyObjectByType<GameBattleController>();
                var world = Object.FindAnyObjectByType<ConstructionWorld>();
                var player = Object.FindAnyObjectByType<PlayerInputController>();
                var camera = Object.FindAnyObjectByType<FirstPersonCamera>();
                var hud = Object.FindAnyObjectByType<GameFlowHud>();
                for (int i = 0; i < 600 && !battle.CanStart; i++) yield return null;
                Assert.IsTrue(battle.CanStart);
                // Start on a wall, far from the former gate interaction.
                var wall = world.Structures.First(p => p.Placement.Definition.Kind == BuildPieceKind.Wall && p.Placement.Level == 0);
                var motor = player.GetComponent<CharacterController>();
                motor.enabled = false;
                player.transform.position = wall.transform.position + Vector3.up * (wall.Placement.Definition.Height + 0.05f);
                motor.enabled = true;
                camera.Look(new Vector2(35f, -12f));
                for (int i = 0; i < 5; i++) yield return null;
                Cursor.lockState = CursorLockMode.Locked;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.B));
                yield return StepUnscaled(0.25f);
                Assert.AreEqual(GamePhase.Preparation, GameSession.Flow.Phase);
                Assert.Greater(interaction.BattleStartProgress, 0f);
                Assert.Less(interaction.BattleStartProgress, 1f);
                Assert.IsTrue(hud.InteractionHint.Contains("%"));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null; yield return null;
                Assert.AreEqual(0f, interaction.BattleStartProgress);
                yield return StepUnscaled(1.1f);
                Assert.AreEqual(GamePhase.Preparation, GameSession.Flow.Phase);

                Vector3 position = player.transform.position;
                Quaternion rotation = camera.transform.rotation;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.B));
                yield return WaitUnscaled(() => GameSession.Flow.Phase != GamePhase.Preparation, 3f);
                Assert.AreEqual(GamePhase.Battle, GameSession.Flow.Phase);
                Assert.Less(Vector3.Distance(position, player.transform.position), 0.02f);
                Assert.Less(Quaternion.Angle(rotation, camera.transform.rotation), 0.01f);
                Assert.AreEqual(1, battle.BattleNumber);
                Assert.IsTrue(battle.Enemies.All(enemy => enemy.gameObject.activeSelf));
                yield return StepUnscaled(1.1f);
                Assert.AreEqual(1, battle.BattleNumber);
                GameSession.Flow.FinishBattle(BattleOutcome.Victory);
                yield return StepUnscaled(1.1f);
                Assert.AreEqual(GamePhase.Reward, GameSession.Flow.Phase);
                Assert.AreEqual(0f, interaction.BattleStartProgress);
                GameSession.Flow.ContinueToNextStage();
                yield return StepUnscaled(1.1f);
                Assert.AreEqual(GamePhase.Preparation, GameSession.Flow.Phase, "Held B must not restart the next stage.");
                Assert.AreEqual(1, battle.BattleNumber);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                if (originalKeyboard != null && originalKeyboard.added) originalKeyboard.MakeCurrent();
            }
        }

        [UnityTest]
        public IEnumerator BattleHold_BlocksConstructionFacilitiesEquipmentAndRequiresFreshPress()
        {
            using var inputScope = new FocusIndependentInputScope();
            var originalKeyboard = Keyboard.current;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
                var interaction = Object.FindAnyObjectByType<PreparationInteraction>();
                var battle = Object.FindAnyObjectByType<GameBattleController>();
                var view = Object.FindAnyObjectByType<GamePhaseView>();
                var facilities = Object.FindAnyObjectByType<GameFacilities>();
                var equipment = Object.FindAnyObjectByType<GameEquipment>();
                for (int i = 0; i < 600 && !battle.CanStart; i++) yield return null;
                Assert.IsTrue(battle.CanStart);
                for (int modal = 0; modal < 3; modal++)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.B));
                    yield return StepUnscaled(0.2f);
                    Assert.Greater(interaction.BattleStartProgress, 0f);
                    bool opened = modal == 0 ? view.EnterConstruction()
                        : modal == 1 ? facilities.Open(ProjectNeo.Facilities.FacilityType.Shop) : equipment.Open();
                    Assert.IsTrue(opened);
                    yield return StepUnscaled(1.1f);
                    Assert.AreEqual(GamePhase.Preparation, GameSession.Flow.Phase);
                    Assert.AreEqual(0f, interaction.BattleStartProgress);
                    Assert.IsFalse(interaction.CanStartBattle);
                    if (modal == 0) view.ExitConstruction();
                    else if (modal == 1) facilities.Close();
                    else equipment.Close();
                    yield return StepUnscaled(1.1f);
                    Assert.AreEqual(GamePhase.Preparation, GameSession.Flow.Phase, "Closing a modal while B is held must not arm it.");
                    Assert.AreEqual(0f, interaction.BattleStartProgress);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    yield return null; yield return null;
                }
                // Simultaneous equipment/start input gives the modal priority.
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.I, Key.B));
                yield return null; yield return null;
                Assert.IsTrue(equipment.IsOpen);
                yield return StepUnscaled(1.1f);
                Assert.AreEqual(GamePhase.Preparation, GameSession.Flow.Phase);
                Assert.AreEqual(0, battle.BattleNumber);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                if (originalKeyboard != null && originalKeyboard.added) originalKeyboard.MakeCurrent();
            }
        }

        [UnityTest]
        public IEnumerator 타이틀에서_새_게임을_누르면_게임_씬의_준비_단계로_간다()
        {
            yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
            Assert.AreEqual(GamePhase.Title, GameSession.Flow.Phase);
            var title = Object.FindAnyObjectByType<TitleScreen>();
            Assert.IsNotNull(title);

            title.StartGame();
            if (title.IsExpeditionOpen) title.Ascension.StartSelected();
            yield return WaitForActiveScene("Game");

            Assert.AreEqual(1, SceneManager.sceneCount, "타이틀 씬은 내려가야 한다.");
            Assert.AreEqual(GamePhase.Preparation, GameSession.Flow.Phase);
            Assert.AreEqual(1, GameSession.Flow.Run.StageNumber);
            Assert.IsNotNull(Object.FindAnyObjectByType<GameFlowHud>());
        }

        [UnityTest]
        public IEnumerator 게임_씬_안에서_단계가_바뀌고_패배_후_타이틀_씬으로_돌아온다()
        {
            yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
            var title = Object.FindAnyObjectByType<TitleScreen>();
            title.StartGame();
            if (title.IsExpeditionOpen) title.Ascension.StartSelected();
            yield return WaitForActiveScene("Game");
            var hud = Object.FindAnyObjectByType<GameFlowHud>();
            GameFlow flow = GameSession.Flow;

            hud.StartBattle();
            Assert.AreEqual(GamePhase.Battle, flow.Phase);
            hud.Win();
            Assert.AreEqual(GamePhase.Reward, flow.Phase);
            hud.NextStage();
            Assert.AreEqual(GamePhase.Preparation, flow.Phase);
            Assert.AreEqual(2, flow.Run.StageNumber);
            Assert.AreEqual("Game", SceneManager.GetActiveScene().name, "단계 전환은 씬을 바꾸지 않는다.");

            hud.StartBattle();
            hud.Lose();
            Assert.AreEqual(GamePhase.RunResult, flow.Phase);
            hud.ReturnToTitle();
            yield return WaitForActiveScene("Title");

            Assert.AreEqual(GamePhase.Title, flow.Phase);
            Assert.IsNull(flow.Run);
            yield return null;
            var back = Object.FindAnyObjectByType<TitleScreen>();
            Assert.IsNotNull(back);
            Assert.IsTrue(back.IsExpeditionOpen && !back.IsSlotMenuOpen, "런이 끝나고 돌아오면 같은 슬롯의 출정 준비 화면이 바로 열린다(UI-05).");
            Assert.IsFalse(flow.ReturnedFromRunEnd, "표시는 한 번만 쓴다.");
        }

        [UnityTest]
        public IEnumerator 준비는_1인칭이고_건설소에서만_건설_시점으로_전환하며_유닛과_지시는_유지된다()
        {
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null;
            var view = Object.FindAnyObjectByType<GamePhaseView>();
            var placement = Object.FindAnyObjectByType<PlacementController>(FindObjectsInactive.Include);
            var player = Object.FindAnyObjectByType<PlayerInputController>(FindObjectsInactive.Include);
            var command = Object.FindAnyObjectByType<SquadCommandInput>(FindObjectsInactive.Include);
            var buildCamera = Object.FindAnyObjectByType<ConstructionCameraController>(FindObjectsInactive.Include);
            var firstPerson = Object.FindAnyObjectByType<FirstPersonCamera>(FindObjectsInactive.Include);
            var center = Object.FindAnyObjectByType<SquadCommandCenter>();
            GameFlow flow = GameSession.Flow;

            Assert.IsTrue(view.IsExplorationView);
            Assert.IsFalse(view.IsBuildView || placement.enabled || buildCamera.gameObject.activeInHierarchy);
            Assert.IsTrue(player.enabled && firstPerson.gameObject.activeInHierarchy);
            Assert.IsTrue(command.enabled, "준비 중 1인칭 탐색에서도 부대를 배치한다(PREP-05).");
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None).Length);
            int alive = center.AliveCount(0);
            Assert.Greater(alive, 0);
            center.Commander.Select(0);
            center.Commander.Issue(new SquadOrder(SquadOrderKind.Attack));
            Vector3 position = player.transform.position;
            Assert.IsTrue(view.EnterConstruction());
            Assert.IsTrue(view.IsBuildView && placement.enabled && buildCamera.gameObject.activeInHierarchy);
            Assert.IsFalse(player.enabled || command.enabled, "건설 화면에서는 1인칭 조작과 지휘 키를 멈춘다.");
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
            Assert.IsFalse(view.EnterConstruction(), "중복 진입을 무시한다.");
            view.ExitConstruction();
            Assert.IsTrue(view.IsExplorationView && player.enabled);
            Assert.AreEqual(position, player.transform.position);
            Assert.AreEqual(CursorLockMode.Locked, Cursor.lockState);

            flow.StartBattle();
            Assert.IsTrue(view.IsBattleView);
            Assert.IsTrue(player.enabled && command.enabled && firstPerson.gameObject.activeInHierarchy);
            Assert.IsFalse(placement.enabled || buildCamera.gameObject.activeInHierarchy);
            Assert.AreEqual(CursorLockMode.Locked, Cursor.lockState);
            Assert.AreEqual(SquadOrderKind.Attack, center.Commander.OrderOf(0).Kind, "단계가 바뀌어도 지시는 남는다.");
            Assert.IsFalse(view.EnterConstruction(), "전투 중 건설 진입을 막는다.");
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length);

            flow.FinishBattle(BattleOutcome.Victory);
            Assert.IsFalse(view.IsBuildView || view.IsBattleView);
            Assert.IsFalse(placement.enabled || player.enabled || command.enabled);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);

            flow.ContinueToNextStage();
            Assert.IsTrue(view.IsExplorationView && player.enabled && firstPerson.gameObject.activeInHierarchy);
            Assert.IsFalse(placement.enabled || buildCamera.gameObject.activeInHierarchy);
            Assert.IsTrue(command.enabled, "다음 준비 탐색에서도 부대를 배치한다(PREP-05).");
            Assert.AreEqual(alive, center.AliveCount(0), "다음 스테이지 준비에서도 같은 유닛이 남아 있다.");
        }

        [UnityTest]
        public IEnumerator 기본_성은_북쪽_성벽으로_닫혀_있고_성_안의_시설_NPC까지_걸어갈_수_있다()
        {
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null;
            LogAssert.NoUnexpectedReceived();
            var world = Object.FindAnyObjectByType<ConstructionWorld>();
            // 분지 맵(SIEGE-40): 5m 칸 42×12 북쪽 성벽 띠, 성벽은 맨 안쪽 줄(z 0), 성은 격자 남쪽 너머 분지다.
            Assert.AreEqual(210f, world.Grid.Width * world.Grid.CellSize);
            Assert.AreEqual(60f, world.Grid.Depth * world.Grid.CellSize);
            Assert.IsTrue(world.Grid.CastleBehindSouthEdge);
            var facilities = world.transform.Find("Geometry/CourtyardLayout");
            Assert.IsNotNull(facilities);
            foreach (string name in new[] { "Tavern", "Shop", "Training", "Smithy", "Construction", "HeroHall" })
                Assert.IsNotNull(facilities.Find(name), "시설 " + name);
            Assert.AreEqual(1, world.Structures.Count(piece => piece.Placement.Definition.Kind == BuildPieceKind.Gate));
            PlacedStructure gate = world.Structures.Single(piece => piece.Placement.Definition.Kind == BuildPieceKind.Gate);
            Assert.IsTrue(gate.Placement.IsFixed);
            Assert.IsTrue(world.Layout.Placements.All(piece => piece.Cell.y == 0), "기본 성은 성벽 한 줄이다.");
            var center = Object.FindAnyObjectByType<SquadCommandCenter>();
            Vector3 inside = center.Squads[0].Members[0].transform.position;
            Vector3 outside = gate.transform.position + world.transform.forward * 12f;
            Assert.IsTrue(NavMesh.SamplePosition(inside, out NavMeshHit from, 1f, NavMesh.AllAreas), "성 안 시작 자리 " + inside);
            Assert.IsTrue(NavMesh.SamplePosition(outside, out NavMeshHit field, 1f, NavMesh.AllAreas), "성 밖 들판이 있어야 한다.");
            var path = new NavMeshPath();
            NavMesh.CalculatePath(from.position, field.position, NavMesh.AllAreas, path);
            Assert.AreNotEqual(NavMeshPathStatus.PathComplete, path.status, "성문과 성벽이 온전하면 걸어서 밖으로 나갈 수 없다.");
            // 성 안에서 성벽 위로 오르는 길은 아직 없다(QA-basin-stacked-tests에서 확인, 별도 작업).

            var player = Object.FindAnyObjectByType<PlayerInputController>(FindObjectsInactive.Include);
            Assert.Less(world.LocalPoint(player.transform.position).z, 0f, "플레이어는 성벽 뒤 성 안에서 시작한다.");
            // 시설마다 입구 앞 NPC가 있고(SIEGE-36), 성 안에서 그 NPC 앞까지 걸어갈 수 있다(조형물·건물이 길을 막지 않는다).
            foreach (string name in new[] { "Tavern", "Shop", "Training", "Smithy", "Construction", "HeroHall" })
            {
                var station = facilities.Find(name).GetComponent<PreparationStation>();
                Assert.IsNotNull(station, name);
                Assert.IsNotNull(station.Npc, name + " NPC");
                Vector3 front = station.Npc.transform.position + station.Npc.transform.forward * 1.5f;
                Assert.IsTrue(NavMesh.SamplePosition(front, out NavMeshHit door, 1f, NavMesh.AllAreas), name + " NPC 앞 " + front);
                NavMesh.CalculatePath(from.position, door.position, NavMesh.AllAreas, path);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, name + " NPC 앞까지 갈 수 있어야 한다.");
            }
        }

        [UnityTest]
        public IEnumerator 넓은_맵의_건설_시점은_이동과_확대축소_후_초기화할_수_있다()
        {
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null;
            Assert.IsTrue(Object.FindAnyObjectByType<GamePhaseView>().EnterConstruction());
            var camera = Object.FindAnyObjectByType<ConstructionCameraController>();
            var world = Object.FindAnyObjectByType<ConstructionWorld>();
            Vector2 focus = camera.Focus;
            float zoom = camera.ZoomSize;
            // 분지 맵 판은 210×60m다(SIEGE-40). 판 안에 머무는 만큼 옮긴다.
            camera.Pan(new Vector2(30f, 10f));
            Assert.AreEqual(focus + new Vector2(30f, 10f), camera.Focus);
            camera.Zoom(2f);
            Assert.Less(camera.ZoomSize, zoom);
            camera.Zoom(1000f);
            Assert.AreEqual(camera.Settings.MinZoom, camera.ZoomSize);
            camera.Zoom(-1000f);
            Assert.AreEqual(camera.Settings.MaxZoom, camera.ZoomSize);
            camera.Pan(new Vector2(10000f, -10000f));
            Assert.AreEqual(new Vector2(world.Grid.Width * world.Grid.CellSize, 0f), camera.Focus);
            camera.ResetNavigation();
            Assert.AreEqual(focus, camera.Focus);
            Assert.AreEqual(zoom, camera.ZoomSize);
            Assert.AreEqual(zoom, camera.GetComponent<Camera>().orthographicSize);
        }

        [UnityTest]
        public IEnumerator ConstructionGrid_RenderedLinesKeepPixelThicknessAcrossZoomAndAngles()
        {
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null;
            Assert.IsTrue(Object.FindAnyObjectByType<GamePhaseView>().EnterConstruction());
            var orbit = Object.FindAnyObjectByType<ConstructionCameraController>();
            var camera = orbit.GetComponent<Camera>();
            var grid = Object.FindAnyObjectByType<BuildGridView>();
            var world = Object.FindAnyObjectByType<ConstructionWorld>();
            yield return null;
            Mesh mesh = grid.GetComponent<MeshFilter>().sharedMesh;
            RenderTexture originalTarget = camera.targetTexture;
            RenderTexture target = null;
            try
            {
                foreach (Vector2Int resolution in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080) })
                {
                    target = new RenderTexture(resolution.x, resolution.y, 24);
                    target.Create();
                    camera.targetTexture = target;
                    foreach (float zoom in new[] { 20f, 55f, 180f })
                    {
                        orbit.ResetNavigation();
                        orbit.Zoom(Mathf.Log(zoom / orbit.ZoomSize) / Mathf.Log(0.85f));
                        foreach (float yaw in new[] { 0f, 22.5f, 45f, 90f, 135f })
                        {
                            camera.transform.rotation = Quaternion.Euler(30f, yaw, 0f);
                            camera.Render();
                            Vector3[] points = mesh.vertices;
                            Assert.AreEqual((world.Grid.Width + world.Grid.Depth + 2) * 4, points.Length);
                            Assert.AreSame(mesh, grid.GetComponent<MeshFilter>().sharedMesh, "Reuse mesh while zooming.");
                            foreach (int index in new[] { 0, (world.Grid.Width + 1) * 4 })
                            {
                                Vector2 p0 = camera.WorldToScreenPoint(grid.transform.TransformPoint(points[index]));
                                Vector2 along = (Vector2)camera.WorldToScreenPoint(grid.transform.TransformPoint(points[index + (index == 0 ? 1 : 3)])) - p0;
                                Vector2 across = (Vector2)camera.WorldToScreenPoint(grid.transform.TransformPoint(points[index + (index == 0 ? 3 : 1)])) - p0;
                                float pixels = Mathf.Abs(along.x * across.y - along.y * across.x) / along.magnitude;
                                Assert.GreaterOrEqual(pixels, orbit.MinimumGridLinePixels - 0.01f,
                                    $"{resolution}, zoom={zoom}, yaw={yaw}, line={index}");
                            }
                            Assert.AreEqual(0f, (points[0].x + points[3].x) * 0.5f, 0.0001f, "Line remains centered on cell boundary.");
                            Assert.AreEqual(world.Grid.CellSize, (points[4].x + points[7].x) * 0.5f, 0.0001f);
                        }
                    }
                    camera.targetTexture = originalTarget;
                    target.Release(); Object.Destroy(target); target = null;
                }
            }
            finally
            {
                camera.targetTexture = originalTarget;
                if (target != null) { target.Release(); Object.Destroy(target); }
                orbit.ResetNavigation();
            }
        }

        [UnityTest]
        public IEnumerator ConstructionWheelInput_UsesNormalizedStepsAndRestoresCamera()
        {
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null;
            Assert.IsTrue(Object.FindAnyObjectByType<GamePhaseView>().EnterConstruction());
            var camera = Object.FindAnyObjectByType<ConstructionCameraController>();
            float startZoom = camera.ZoomSize;
            Vector2 startFocus = camera.Focus;
            using var inputScope = new FocusIndependentInputScope();
            var originalScrollBehavior = InputSystem.settings.scrollDeltaBehavior;
            Mouse originalMouse = Mouse.current;
            Keyboard originalKeyboard = Keyboard.current;
            var mouse = InputSystem.AddDevice<Mouse>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            Vector2 position = new Vector2(Screen.width - 5f, Screen.height * 0.5f);
            try
            {
                InputSystem.settings.scrollDeltaBehavior = InputSettings.ScrollDeltaBehavior.UniformAcrossAllPlatforms;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
                yield return null;
                yield return null;
                Assert.IsFalse(UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(),
                    "Wheel test must point outside construction UI.");

                InputSystem.QueueStateEvent(mouse, new MouseState { position = position, scroll = Vector2.up });
                yield return null;
                Assert.AreEqual(startZoom * 0.85f, camera.ZoomSize, 0.001f,
                    "One normalized wheel tick must zoom by the configured 15%, not 1/120 of a tick.");
                InputSystem.QueueStateEvent(mouse, new MouseState { position = position, scroll = Vector2.down });
                yield return null;
                Assert.AreEqual(startZoom, camera.ZoomSize, 0.001f, "Reverse tick restores the previous zoom.");

                InputSystem.QueueStateEvent(mouse, new MouseState { position = position, scroll = Vector2.up * 0.5f });
                yield return null;
                Assert.Less(camera.ZoomSize, startZoom * 0.95f, "Fractional wheel deltas remain meaningful.");
                Assert.Greater(camera.ZoomSize, startZoom * 0.85f);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = position, scroll = Vector2.up * 1000f });
                yield return null;
                Assert.AreEqual(camera.Settings.MinZoom, camera.ZoomSize);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = position, scroll = Vector2.down * 1000f });
                yield return null;
                Assert.AreEqual(camera.Settings.MaxZoom, camera.ZoomSize);

                camera.Pan(new Vector2(10f, 10f));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Home));
                yield return null;
                Assert.AreEqual(startZoom, camera.ZoomSize);
                Assert.AreEqual(startFocus, camera.Focus);

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                InputSystem.settings.scrollDeltaBehavior = InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = position, scroll = Vector2.up * 120f });
                yield return null;
                Assert.AreEqual(startZoom * 0.85f, camera.ZoomSize, 0.001f,
                    "Unnormalized Windows wheel ticks must retain their existing sensitivity.");
#endif
            }
            finally
            {
                InputSystem.settings.scrollDeltaBehavior = originalScrollBehavior;
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                if (originalMouse != null && originalMouse.added) originalMouse.MakeCurrent();
                if (originalKeyboard != null && originalKeyboard.added) originalKeyboard.MakeCurrent();
            }
        }

        [UnityTest]
        public IEnumerator 건설소를_가까이_바라보고_F로_열고_Esc로_나오며_전투에서는_열리지_않는다()
        {
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null;
            var view = Object.FindAnyObjectByType<GamePhaseView>();
            var interaction = Object.FindAnyObjectByType<PreparationInteraction>();
            var station = Object.FindAnyObjectByType<ConstructionStation>();
            var player = Object.FindAnyObjectByType<PlayerInputController>();
            var camera = Object.FindAnyObjectByType<FirstPersonCamera>();
            camera.ForceFirstPerson = true; // 카메라를 직접 돌려 조준하는 1인칭 검사다. 3인칭은 GameViewPlayTests가 본다.
            var hud = Object.FindAnyObjectByType<GameFlowHud>();
            var motor = player.GetComponent<CharacterController>();
            using var inputScope = new FocusIndependentInputScope();
            Keyboard originalKeyboard = Keyboard.current;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                Cursor.lockState = CursorLockMode.Locked;
                interaction.RefreshTarget();
                Assert.IsNull(interaction.Target, "시작 위치는 건설소에서 멀다.");
                Assert.IsFalse(interaction.TryInteract());
                // SIEGE-36: F는 건물이 아니라 건물 앞 NPC(건설 감독)에게 건다.
                StationNpc npc = station.Npc;
                Assert.IsNotNull(npc, "건설소에는 NPC가 있다.");
                Vector3 near = npc.transform.position + npc.transform.forward * 2.2f;
                near.y = npc.transform.position.y; // 분지 맵의 성 안 땅은 높이 0이 아니다(SIEGE-40).
                motor.enabled = false; player.transform.position = near; motor.enabled = true;
                yield return null;
                Cursor.lockState = CursorLockMode.Locked;
                Vector3 toNpc = npc.transform.position + Vector3.up * 1.2f - camera.transform.position;
                camera.transform.rotation = Quaternion.LookRotation(-toNpc);
                Physics.SyncTransforms();
                interaction.RefreshTarget();
                Assert.IsNull(interaction.Target, "등을 돌리면 상호작용하지 않는다.");
                // NPC는 입구 오른쪽에 서 있으니 건물 가운데보다 왼쪽 벽을 본다(NPC를 스치지 않게).
                Vector3 toBuilding = station.GetComponent<BoxCollider>().bounds.center - npc.transform.right * 3f - camera.transform.position;
                camera.transform.rotation = Quaternion.LookRotation(toBuilding);
                interaction.RefreshTarget();
                Assert.IsNull(interaction.Target, "건물 벽을 바라봐도 열리지 않는다(NPC에게 말을 건다).");
                camera.transform.rotation = Quaternion.LookRotation(toNpc);
                // 다음 프레임에도 카메라가 NPC를 보게 시점 값도 맞춘다(1인칭 카메라는 매 프레임 자기 시점으로 돌린다).
                Vector3 look = camera.transform.eulerAngles;
                camera.SetOrientation(look.y, Mathf.DeltaAngle(0f, look.x));
                interaction.RefreshTarget();
                Assert.AreSame(station, interaction.Target);
                StringAssert.Contains("건설 감독에게 말 걸기", interaction.TargetPrompt);
                // 실제 InputAction 경로를 통과시킨다.
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                yield return null;
                Assert.IsTrue(view.IsBuildView);
                Assert.AreEqual(GamePhase.Preparation, GameSession.Flow.Phase);
                Assert.IsFalse(player.enabled);
                Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
                yield return null; // 안내 글자는 LateUpdate에서 갱신한다.
                Assert.IsTrue(hud.InteractionHint.Contains("돌아가기"));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null;
                Assert.IsTrue(view.IsExplorationView && player.enabled);
                Assert.AreEqual(CursorLockMode.Locked, Cursor.lockState, "건설 종료 Esc가 이동 커서를 다시 풀지 않아야 한다.");
                Assert.AreEqual(near.x, player.transform.position.x, 0.01f);
                Assert.AreEqual(near.z, player.transform.position.z, 0.01f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                Assert.IsTrue(GameSession.Flow.StartBattle());
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                yield return null;
                Assert.IsFalse(view.IsBuildView);
                Assert.IsNull(interaction.Target);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                if (originalKeyboard != null && originalKeyboard.added) originalKeyboard.MakeCurrent();
            }
        }

        [UnityTest]
        public IEnumerator 게임_씬만_열어도_새_런의_준비_단계로_시작한다()
        {
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null;
            Assert.AreEqual(GamePhase.Preparation, GameSession.Flow.Phase);
            Assert.AreEqual(1, GameSession.Flow.Run.StageNumber);
        }
    }
}
