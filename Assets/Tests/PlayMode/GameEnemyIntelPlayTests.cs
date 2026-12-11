using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectNeo.Combat;
using ProjectNeo.Flow;
using ProjectNeo.Siege;
using ProjectNeo.Stages;
using ProjectNeo.UI;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>C-5 Game 씬 적 목록: 준비 단계 미리보기(숨긴 무리 "? × 수"), 전투 중 실시간 남은 수, 등장 시 공개.</summary>
    [Category(PlayModeCategories.GameScene)]
    public class GameEnemyIntelPlayTests
    {
        static int cleanup;
        GameBattleController battle;
        ConstructionWorld world;
        float capture;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 30f;
            GameSession.Reset();
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null;
            battle = Object.FindAnyObjectByType<GameBattleController>();
            world = Object.FindAnyObjectByType<ConstructionWorld>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SingleWaveEncounterFixture.UseSingleWave();
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("GameEnemyIntelCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
            GameSession.Reset(); Time.captureDeltaTime = capture;
        }

        IEnumerator Navigation()
        {
            yield return null;
            for (int i = 0; i < 600 && (world.IsRebuilding || world.RebuildPending); i++) yield return null;
            Assert.IsFalse(world.IsRebuilding || world.RebuildPending);
            yield return null;
        }

        static Rect ScreenRect(Transform target)
        {
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            ((RectTransform)target).GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        static void AssertNoOverlapRects(EnemyIntelHud hud, params RectTransform[] others)
        {
            Rect intelArea = ScreenRect(hud.transform.Find("EnemyIntel"));
            foreach (RectTransform other in others)
            {
                Assert.IsNotNull(other);
                Assert.IsFalse(intelArea.Overlaps(ScreenRect(other)), "적 목록 창이 " + other.name + "와 겹치지 않는다.");
            }
        }

        static void AssertNoOverlap(EnemyIntelHud hud, params string[] names)
        {
            Rect intelArea = ScreenRect(hud.transform.Find("EnemyIntel"));
            foreach (string name in names)
            {
                RectTransform other = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include).FirstOrDefault(r => r.name == name);
                Assert.IsNotNull(other, name);
                Assert.IsFalse(intelArea.Overlaps(ScreenRect(other)), "적 목록 창이 " + name + "와 겹치지 않는다.");
            }
        }

        static void Kill(CharacterActor actor) => actor.ReceiveDamage(actor.Health.Current + 1f);

        GameObject Prefab(SiegeAttackerRole role) => battle.Settings.Enemies
            .First(group => group.unitPrefab != null && group.unitPrefab.GetComponent<SiegeAttacker>().Role == role).unitPrefab;

        [UnityTest]
        public IEnumerator 준비_단계에는_숨긴_무리가_물음표로_보이고_전투_중에는_남은_수가_줄며_나온_무리는_공개된다()
        {
            GameObject ladder = Prefab(SiegeAttackerRole.Ladder), archer = Prefab(SiegeAttackerRole.Archer);
            string ladderName = EnemyIntel.DisplayName(ladder.name), archerName = EnemyIntel.DisplayName(archer.name);
            var plan = new EncounterPlan(new[]
            {
                new EncounterWave(0f, new[] { new EncounterGroup(ladder, 2, battle.Settings.SpawnCell) }),
                new EncounterWave(2f, new[] { new EncounterGroup(archer, 1, battle.Settings.SpawnCell, hidden: true) })
            });
            GameBattleController.EncounterSourceOverride = (settings, stage) => plan;
            Assert.IsTrue(battle.RebuildEncounter());

            Assert.AreEqual($"{ladderName} × 2\n? × 1", battle.Intel.Describe());
            Assert.IsTrue(battle.Intel.AnyHidden);

            var hud = Object.FindAnyObjectByType<EnemyIntelHud>();
            Assert.IsNotNull(hud, "Game 씬에 적 목록 창이 있어야 한다(ProjectNeo/Setup/Add Enemy Intel HUD).");
            yield return null;
            Assert.IsFalse(hud.IsShowing, "준비 단계 창은 키를 누르기 전에는 닫혀 있다.");
            hud.TogglePreview();
            yield return null;
            Assert.IsTrue(hud.IsShowing);
            Assert.AreEqual(EnemyIntelHud.PreviewTitle, hud.Title);
            Assert.AreEqual($"{ladderName} × 2\n? × 1", hud.Body);
            // UI-12 초상화 줄(사이드바 모양을 적용했을 때): 줄마다 이름과 "× 수".
            if (hud.RowCount > 0)
            {
                Assert.AreEqual(2, hud.RowCount);
                Assert.AreEqual(ladderName, hud.RowView(0).NameText);
                Assert.AreEqual(EnemyIntelRowView.Count(2), hud.RowView(0).CountText);
                Assert.AreEqual(EnemyIntelRow.HiddenLabel, hud.RowView(1).NameText);
                Assert.AreEqual(EnemyIntelRowView.Count(1), hud.RowView(1).CountText);
            }
            // UI-06: 준비 미리보기는 오른쪽 위(자원 바 아래), 왼쪽은 분대 카드가 쓴다. UI-12 사이드바에서는 자원 바가 보이지 않는
            // 전체 폭 띠이고 창이 골드 칩 바로 아래(띠 안)에 오므로, 보이는 판(머리판·골드 칩)과 겹치지 않는지 본다.
            bool sidebar = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include).Any(r => r.name == "Sidebar_Header");
            if (sidebar) AssertNoOverlap(hud, "PrepSquadCards", "Sidebar_Header", "ResourceChip");
            else AssertNoOverlap(hud, "PrepSquadCards", "PrepTopBar");
            hud.TogglePreview();
            yield return null;
            Assert.IsFalse(hud.IsShowing);

            Assert.IsTrue(battle.TryStartBattle());
            yield return null;
            Assert.IsTrue(hud.IsShowing, "전투 중에는 창을 닫아 두어도 보인다.");
            // UI-13 전투 HUD A안: 전투 중에도 준비 때 자리(칩 아래)에 서서 분대 카드·전투 상황판 칩과 겹치지 않는다.
            AssertNoOverlapRects(hud, Object.FindAnyObjectByType<PrepSquadCardsHud>().Area,
                Object.FindAnyObjectByType<BattleStatusHud>().HeaderArea, Object.FindAnyObjectByType<BattleStatusHud>().ChipArea);
            Assert.AreEqual($"{EnemyIntelHud.BattleTitle} 3", hud.Title);
            Assert.IsTrue(battle.Intel.AnyHidden, "둘째 웨이브는 아직 나오지 않았다.");

            Kill(battle.Enemies[0].Actor);
            yield return null; yield return null;
            Assert.AreEqual($"{ladderName} × 1\n? × 1", battle.Intel.Describe(), "죽은 적은 바로 빠진다.");
            Assert.AreEqual($"{EnemyIntelHud.BattleTitle} 2", hud.Title);
            Assert.AreEqual($"{ladderName} × 1\n? × 1", hud.Body);

            for (int i = 0; i < 120 && battle.WavesReleased < 2; i++) yield return null;
            Assert.AreEqual(2, battle.WavesReleased);
            yield return null;
            Assert.IsFalse(battle.Intel.AnyHidden, "전장에 나온 무리는 공개된다.");
            Assert.AreEqual($"{ladderName} × 1\n{archerName} × 1", hud.Body);

            Kill(battle.Enemies[1].Actor); Kill(battle.Enemies[2].Actor);
            yield return null; yield return null;
            Assert.AreEqual(GamePhase.Reward, GameSession.Flow.Phase);
            Assert.IsFalse(hud.IsShowing, "보상 화면에서는 보이지 않는다.");

            Assert.IsTrue(GameSession.Flow.ContinueToNextStage());
            yield return Navigation();
            Assert.IsTrue(battle.Intel.AnyHidden, "다음 준비 단계에는 다시 숨겨진다.");
            Assert.AreEqual($"{ladderName} × 2\n? × 1", battle.Intel.Describe());
        }

        [UnityTest]
        public IEnumerator 정찰_줄은_숨긴_적이_있을_때만_보이고_정찰하면_시간을_쓰며_숨긴_무리를_공개한다()
        {
            GameObject ladder = Prefab(SiegeAttackerRole.Ladder), archer = Prefab(SiegeAttackerRole.Archer);
            string ladderName = EnemyIntel.DisplayName(ladder.name), archerName = EnemyIntel.DisplayName(archer.name);
            var plan = new EncounterPlan(new[]
            {
                new EncounterWave(0f, new[] { new EncounterGroup(ladder, 2, battle.Settings.SpawnCell) }),
                new EncounterWave(2f, new[] { new EncounterGroup(archer, 1, battle.Settings.SpawnCell, hidden: true) })
            });
            GameBattleController.EncounterSourceOverride = (settings, stage) => plan;
            Assert.IsTrue(battle.RebuildEncounter());
            ProjectNeo.Run.RunState state = battle.RunLink.State;
            Assert.IsNotNull(state.PrepTime, "Game 씬 런에는 준비 시간 설정이 있어야 한다.");
            float before = state.Clock.Remaining;
            Assert.GreaterOrEqual(before, state.ScoutHours);

            var hud = Object.FindAnyObjectByType<EnemyIntelHud>();
            hud.TogglePreview();
            yield return null;
            Assert.IsTrue(hud.ScoutLineShowing, "Game 씬 적 정보 창에 정찰 줄이 있어야 한다(ProjectNeo/Setup/Enemy Intel - Scout Line).");
            StringAssert.EndsWith($"정찰 ({state.ScoutHours:0.#}시간)", hud.ScoutText);

            Assert.IsTrue(battle.TryScout());
            Assert.AreEqual(before - state.ScoutHours, state.Clock.Remaining, 0.0001f);
            Assert.IsFalse(battle.Intel.AnyHidden);
            Assert.AreEqual($"{ladderName} × 2\n{archerName} × 1", battle.Intel.Describe());
            yield return null;
            Assert.IsFalse(hud.ScoutLineShowing, "숨긴 적이 없으면 정찰 줄을 숨긴다.");
            Assert.IsFalse(battle.TryScout(), "두 번 정찰하지 않는다.");

            Assert.IsTrue(battle.RebuildEncounter());
            Assert.IsFalse(battle.Intel.AnyHidden, "같은 준비에서 적 정보를 다시 만들어도 정찰한 결과는 남는다.");
            hud.TogglePreview();
            yield return null;
        }
    }
}
