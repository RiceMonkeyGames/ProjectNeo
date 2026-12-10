using System.Collections;
using NUnit.Framework;
using ProjectNeo.Combat;
using ProjectNeo.Flow;
using ProjectNeo.Run;
using ProjectNeo.Siege;
using ProjectNeo.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>PREP-06 Game 씬 준비 시간: 시계 표시, T 누르고 있기로 기다리기, 시간 소진, 다음 준비의 새 예산.</summary>
    [Category(PlayModeCategories.GameScene)]
    public class GamePrepTimePlayTests
    {
        static int cleanup;
        float capture;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 30f;
            GameSession.Reset();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("GamePrepTimeCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
            GameSession.Reset(); Time.captureDeltaTime = capture;
        }

        static void Kill(CharacterActor actor) => actor.ReceiveDamage(actor.Health.Current + 1f);
        // UI-12 모래시계 모양: 숫자와 칸 게이지도 남은 시간을 따른다(Game 씬에 Sidebar Layout을 적용했을 때).
        static void AssertHourglass(PrepClockHud clockHud, RunState state)
        {
            if (clockHud.NumberText.Length == 0) return;
            Assert.AreEqual(PrepHudText.ClockNumber(state.Clock.Remaining, state.Clock.Budget), clockHud.NumberText);
            int count = clockHud.SegmentCount;
            Assert.Greater(count, 0);
            float filled = 0f;
            for (int i = 0; i < count; i++) filled += clockHud.SegmentFill(i);
            Assert.AreEqual(state.Clock.Remaining / state.Clock.Budget, filled / count, 0.001f, "칸을 모두 더한 채움이 남은 시간 비율과 같다.");
        }

        static Rect Bounds(RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        static IEnumerator StepUnscaled(float seconds)
        {
            float elapsed = 0f;
            for (int i = 0; i < 300 && elapsed < seconds; i++)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
        }

        [UnityTest]
        public IEnumerator 준비_시계가_위에_보이고_T를_1초_누르면_한_번_기다리며_다_쓰면_막히고_다음_준비에_다시_찬다()
        {
            using var inputScope = new FocusIndependentInputScope();
            var originalKeyboard = Keyboard.current;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
                var interaction = Object.FindAnyObjectByType<PreparationInteraction>();
                var battle = Object.FindAnyObjectByType<GameBattleController>();
                var hud = Object.FindAnyObjectByType<GameFlowHud>();
                var clockHud = Object.FindAnyObjectByType<PrepClockHud>();
                Assert.IsNotNull(clockHud, "Game 씬에 준비 시계 표시가 있어야 한다(ProjectNeo/Setup/Configure Preparation Time).");
                for (int i = 0; i < 600 && !battle.CanStart; i++) yield return null;
                Assert.IsTrue(battle.CanStart);
                Cursor.lockState = CursorLockMode.Locked;
                yield return null; yield return null;

                RunState state = battle.RunLink.State;
                Assert.IsNotNull(state.PrepTime, "RunStart.asset에 준비 시간 에셋이 연결되어 있어야 한다.");
                float budget = state.PrepTime.BudgetHours, wait = state.PrepTime.WaitHours;
                Assert.Greater(budget, 0f);
                Assert.AreEqual(budget, state.Clock.Remaining, 0.0001f, "첫 준비는 예산이 가득 차 있다.");
                Assert.IsTrue(clockHud.IsShowing);
                StringAssert.Contains($"{budget:0.#}시간 남음", clockHud.Text);
                StringAssert.Contains($"{interaction.WaitKey} 길게 누르기 - ", hud.InteractionHint);
                // 시설 창(가운데)이 열려도 위 가운데 시계 줄이 가려지지 않는다.
                Canvas.ForceUpdateCanvases();
                // UI-06: 시계 줄은 위 자원 바 가운데에 있고, 자원 바는 시설 창보다 위에 그린다. 준비 중에는 단계 상자 대신 보인다.
                RectTransform clockRect = clockHud.Area, phaseBox = (RectTransform)hud.transform.Find("Panel");
                var bar = Object.FindAnyObjectByType<PrepTopBarHud>();
                Assert.IsNotNull(bar, "Game 씬에 준비 자원 바가 있어야 한다(ProjectNeo/Setup/Preparation HUD (UI-06)).");
                Assert.IsTrue(bar.IsShowing);
                Assert.AreEqual(bar.Area, clockRect.parent, "시계 줄은 자원 바 안에 있다.");
                Assert.AreEqual(hud.transform.childCount - 1, bar.Area.GetSiblingIndex(), "자원 바는 시설 창보다 위에 그린다.");
                Assert.IsFalse(phaseBox.gameObject.activeSelf, "준비 중에는 단계 상자 대신 자원 바가 보인다.");
                Assert.AreEqual(1f, clockHud.FillRatio, 0.0001f, "첫 준비는 시간 게이지가 가득 차 있다.");
                foreach (string popup in new[] { "FacilityPanel", "EquipmentPanel", "OrganizationPanel" })
                {
                    Rect area = Bounds((RectTransform)hud.transform.Find(popup));
                    Assert.IsFalse(Bounds(clockRect).Overlaps(area), $"{popup}: clock={Bounds(clockRect)} popup={area}");
                }
                // 부대 편성 창이 열려도 장비 창처럼 시계는 남는다(UI-07).
                GameObject organization = hud.transform.Find("OrganizationPanel").gameObject;
                organization.SetActive(true);
                yield return null;
                Assert.IsTrue(clockHud.IsShowing, "부대 편성 창이 열려도 시계를 숨기지 않는다.");
                organization.SetActive(false);
                yield return null;
                Assert.IsTrue(clockHud.IsShowing);

                // 1초 누르면 한 번만 기다린다. 계속 누르고 있어도 다시 떼었다 눌러야 한다.
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.T));
                yield return StepUnscaled(0.3f);
                Assert.Greater(interaction.WaitProgress, 0f);
                Assert.AreEqual(budget, state.Clock.Remaining, 0.0001f, "다 누르기 전에는 시간이 가지 않는다.");
                yield return StepUnscaled(1.0f);
                Assert.AreEqual(budget - wait, state.Clock.Remaining, 0.0001f);
                yield return StepUnscaled(1.2f);
                Assert.AreEqual(budget - wait, state.Clock.Remaining, 0.0001f, "누르고 있는 채로는 다시 기다리지 않는다.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null; yield return null;
                Assert.AreEqual(0f, interaction.WaitProgress);
                Assert.AreEqual(GamePhase.Preparation, GameSession.Flow.Phase, "기다리기는 전투를 시작하지 않는다.");
                AssertHourglass(clockHud, state);

                // 시간을 다 쓰면 기다리기가 막히고 안내가 사라지며 시계에 표시된다. 전투 시작은 그대로 된다.
                while (interaction.TryWait()) { }
                Assert.IsTrue(state.Clock.IsExhausted);
                Assert.IsFalse(interaction.CanWait);
                yield return null;
                StringAssert.DoesNotContain("기다리기", hud.InteractionHint);
                StringAssert.Contains("시간 없음", clockHud.Text);
                Assert.IsTrue(interaction.CanStartBattle, "시간을 다 써도 B로 전투를 시작할 수 있다.");

                Assert.IsTrue(battle.TryStartBattle());
                yield return null;
                Assert.IsFalse(clockHud.IsShowing, "전투 중에는 준비 시계를 보이지 않는다.");
                Assert.IsFalse(state.TryWait());
                foreach (SiegeAttacker enemy in battle.Enemies) Kill(enemy.Actor);
                for (int i = 0; i < 10 && GameSession.Flow.Phase == GamePhase.Battle; i++) yield return null;
                Assert.AreEqual(GamePhase.Reward, GameSession.Flow.Phase);
                Assert.IsTrue(GameSession.Flow.ContinueToNextStage());
                yield return null; yield return null;

                Assert.AreEqual(budget, state.Clock.Remaining, 0.0001f, "다음 준비는 예산을 새로 채운다.");
                Assert.AreEqual(1, state.ClockPreparation);
                Assert.IsTrue(clockHud.IsShowing);
                StringAssert.DoesNotContain("시간 없음", clockHud.Text);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                if (originalKeyboard != null && originalKeyboard.added) originalKeyboard.MakeCurrent();
            }
        }
    }
}
