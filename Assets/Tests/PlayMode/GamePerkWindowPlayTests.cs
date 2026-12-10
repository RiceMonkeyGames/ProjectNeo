using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectNeo.Combat;
using ProjectNeo.Flow;
using ProjectNeo.Meta;
using ProjectNeo.Run;
using ProjectNeo.Stats;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>META-09: Game 씬의 퍽 창. 준비 단계에 열려 트리 3개의 퍽을 두 번 눌러 찍고, 보상 화면에는 여는 버튼이 보인다.</summary>
    [Category(PlayModeCategories.GameScene)]
    public class GamePerkWindowPlayTests
    {
        static int cleanup;
        GameBattleController battle;
        bool sceneLoaded;
        bool sceneDirty;

        [UnityOneTimeSetUp]
        public IEnumerator OneTimeSetUp()
        {
            yield return LoadFreshGame();
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (!sceneLoaded || sceneDirty)
                yield return LoadFreshGame();
        }

        [UnityOneTimeTearDown]
        public IEnumerator OneTimeTearDown()
        {
            yield return UnloadAllScenes();
            GameSession.Reset();
        }

        IEnumerator LoadFreshGame()
        {
            if (sceneLoaded) yield return UnloadAllScenes();
            GameSession.Reset();
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null; yield return null;
            battle = Object.FindAnyObjectByType<GameBattleController>();
            sceneLoaded = true;
            sceneDirty = false;
        }

        static IEnumerator UnloadAllScenes()
        {
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("GamePerkWindowCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
        }

        [UnityTest, Order(0)]
        public IEnumerator Window_OpensInPreparation_AndTakesAPerkWithSelectThenAcquire()
        {
            GamePerkWindow window = battle.PerkWindow;
            Assert.IsNotNull(window, "RunStart.asset에 퍽 트리가 연결돼 있어야 한다.");
            Assert.IsEmpty(window.Trees.Validate());
            Assert.AreEqual(3, window.Trees.Trees.Count);
            RunState state = battle.RunLink.State;
            state.Perks.BonusPoints = 1;
            PerkDefinition first = window.Trees.Trees[0].Perks[0];
            CharacterActor player = Object.FindObjectsByType<CharacterActor>()
                .First(actor => state.Find(battle.RunLink.IdOf(actor)) is RunHero hero && hero.IsPlayer);
            float attack = player.Stats.GetValue(StatType.Attack);

            Assert.IsTrue(window.Open());
            Assert.IsTrue(window.IsOpen);
            Assert.AreEqual(9, window.RowCount, "처음엔 전투 트리 카드 9개(스킬 퍽 4개 포함, COMBAT-06)");
            window.SelectTree(1);
            Assert.AreEqual(5, window.RowCount, "경제 트리 5개");
            window.SelectTree(2);
            Assert.AreEqual(5, window.RowCount, "유닛 강화 트리 5개");
            window.SelectTree(0);
            window.Select(first);
            Assert.AreSame(first, window.SelectedPerk);
            StringAssert.Contains(first.DisplayName, window.DetailText);
            Assert.IsFalse(state.Perks.Allocated.Contains(first), "고르기만 하고 찍지 않는다");
            Assert.AreEqual(UnlockClickResult.Opened, window.Acquire());
            StringAssert.Contains("획득함", window.RowText(first));
            Assert.Greater(player.Stats.GetValue(StatType.Attack), attack, "첫 전투 퍽(공격 +15%)이 바로 붙는다");
            window.Select(window.Trees.Trees[0].Perks[4]);
            Assert.AreEqual(UnlockClickResult.Refused, window.Acquire());
            StringAssert.StartsWith("먼저 ", window.StatusText);

            window.Close();
            Assert.IsFalse(window.IsOpen);
            yield return null;
        }

        [UnityTest, Order(1)]
        public IEnumerator RewardScreen_ShowsTheOpenButton_AndBattleKeepsTheWindowClosed()
        {
            sceneDirty = true;
            GamePerkWindow window = battle.PerkWindow;
            GameFlow flow = GameSession.Flow;
            Assert.IsFalse(window.IsRewardButtonVisible);

            Assert.IsTrue(flow.StartBattle());
            yield return null;
            Assert.IsFalse(window.Open(), "전투 중에는 열리지 않는다(Q-06)");
            Assert.IsTrue(flow.FinishBattle(BattleOutcome.Victory));
            yield return null; yield return null;

            Assert.IsTrue(window.IsRewardButtonVisible);
            Assert.IsTrue(window.Open());
            yield return null;
            Assert.IsTrue(window.IsOpen);
            Assert.IsFalse(window.IsRewardButtonVisible, "창이 열려 있는 동안 여는 버튼은 숨는다");
            window.Close();
            yield return null;
            Assert.IsTrue(window.IsRewardButtonVisible);
        }
    }
}
