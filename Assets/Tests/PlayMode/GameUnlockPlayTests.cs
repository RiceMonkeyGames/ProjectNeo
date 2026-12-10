using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectNeo.Combat;
using ProjectNeo.Flow;
using ProjectNeo.Meta;
using ProjectNeo.Run;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>META-07: Game 씬의 새 런이 열린 시작 보너스를 받고, 시설이 해금 트랙을 읽는다.</summary>
    [Category(PlayModeCategories.GameScene)]
    public class GameUnlockPlayTests
    {
        static int cleanup;
        bool hasDefaultGame;

        IEnumerator LoadGame(params string[] openedEntries)
        {
            if (openedEntries.Length == 0 && hasDefaultGame)
                yield break;
            if (hasDefaultGame) yield return UnloadAllScenes();
            GameSession.Reset();
            GameSession.Meta.openedEntryIds.AddRange(openedEntries);
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            hasDefaultGame = openedEntries.Length == 0;
        }

        [UnityOneTimeTearDown]
        public IEnumerator OneTimeTearDown()
        {
            yield return UnloadAllScenes();
            hasDefaultGame = false;
            GameSession.Reset();
        }

        static IEnumerator UnloadAllScenes()
        {
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("GameUnlockCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
        }

        static int Potions(RunState state) => state.Inventory.Items.Count(item => item.Definition.Id == "item_potion");
        // 새로 뽑은 잡졸은 숨겨진 보관 병사라(UI-07) 꺼진 유닛까지 센다.
        static int StartingRecruits() => Object.FindObjectsByType<UnitCombatAI>(FindObjectsInactive.Include)
            .Count(unit => unit.name.Contains("_Recruit"));

        [UnityTest, Order(1)]
        public IEnumerator NewRun_GetsOpenedStartingBonuses()
        {
            yield return LoadGame("bonus_gold_50", "bonus_potions_2", "bonus_grunts_2");
            RunState state = GameSession.Flow.Run.State;

            Assert.AreEqual(150, state.Wallet.Gold, "RunStart 100 + 시작 골드 +50");
            Assert.AreEqual(2, Potions(state));
            Assert.AreEqual(2, StartingRecruits(), "시작 일반병 +2가 병영에서 나온다");
        }

        [UnityTest, Order(0)]
        public IEnumerator NewRun_WithoutBonuses_GetsOnlyRunStartFunds()
        {
            yield return LoadGame();
            RunState state = GameSession.Flow.Run.State;

            Assert.AreEqual(100, state.Wallet.Gold);
            Assert.AreEqual(0, Potions(state));
            Assert.AreEqual(0, StartingRecruits());
        }

        [UnityTest, Order(0)]
        public IEnumerator Facilities_UseTheRunStartUnlockCatalog()
        {
            yield return LoadGame();
            GameFacilities facilities = Object.FindAnyObjectByType<GameFacilities>();
            UnlockCatalog catalog = facilities.StartConfig.UnlockCatalog;

            Assert.IsNotNull(catalog, "RunStart.asset에 해금 트랙이 연결돼 있어야 한다.");
            Assert.IsEmpty(catalog.Validate());
            Assert.IsFalse(UnlockTracks.IsContentAvailable(GameSession.Meta, catalog, UnlockPayloadKind.Hero, "hero_knight"));
            Assert.IsTrue(UnlockTracks.IsContentAvailable(GameSession.Meta, catalog, UnlockPayloadKind.Hero, "hero_swordsman"));
        }
    }
}
