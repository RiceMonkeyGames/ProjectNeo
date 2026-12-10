using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectNeo.Characters;
using ProjectNeo.Controls;
using ProjectNeo.Flow;
using ProjectNeo.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    [Category(PlayModeCategories.GameScene)]
    public sealed class MinimapHudPlayTests
    {
        static int cleanup;
        MinimapHud hud;
        GamePhaseView view;
        float capture;
        bool sceneLoaded;
        bool sceneDirty;

        [UnityOneTimeSetUp]
        public IEnumerator OneTimeSetUp()
        {
            capture = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 30f;
            yield return LoadFreshGame();
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 30f;
            if (!sceneLoaded || sceneDirty || hud == null)
                yield return LoadFreshGame();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GamePause.Resume(); GamePause.OptionsOpen = false;
            yield break;
        }

        [UnityOneTimeTearDown]
        public IEnumerator OneTimeTearDown()
        {
            GamePause.Resume(); GamePause.OptionsOpen = false;
            yield return UnloadAllScenes();
            GameSession.Reset();
            Time.captureDeltaTime = capture;
        }

        IEnumerator LoadFreshGame()
        {
            if (sceneLoaded) yield return UnloadAllScenes();
            GameSession.Reset();
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null; yield return null;
            hud = Object.FindAnyObjectByType<MinimapHud>();
            view = Object.FindAnyObjectByType<GamePhaseView>();
            Assert.IsNotNull(hud);
            sceneLoaded = true;
            sceneDirty = false;
        }

        static IEnumerator UnloadAllScenes()
        {
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("MinimapCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
        }

        [UnityTest, Order(0)]
        public IEnumerator CameraFollowsPlayerNorthUpAndZoomChangesProjection()
        {
            Assert.IsTrue(hud.IsShowing);
            Assert.IsNotNull(hud.MapCamera.targetTexture);
            Assert.IsTrue(hud.MapCamera.orthographic);
            Assert.That(Vector3.Dot(hud.MapCamera.transform.up, Vector3.forward), Is.GreaterThan(0.99f));
            float before = hud.WorldRadius;
            hud.StepZoom(1);
            var player = Object.FindAnyObjectByType<PlayerInputController>();
            player.transform.position += Vector3.right * 10f;
            for (int i = 0; i < 8; i++) yield return null;
            Assert.That(hud.WorldRadius, Is.GreaterThan(before));
            Assert.That(hud.MapCamera.orthographicSize, Is.EqualTo(hud.WorldRadius));
            Assert.That(hud.MapCamera.transform.position.x, Is.EqualTo(player.transform.position.x).Within(0.01f));
            Assert.That(hud.ShownMarkerCount, Is.GreaterThan(0));
            hud.StepZoom(-1);
        }

        [UnityTest, Order(0)]
        public IEnumerator PlacementAndFacilityPanelsHideMapAndRestoreItOnExit()
        {
            Assert.IsTrue(view.EnterPlacement());
            yield return null;
            Assert.IsFalse(hud.IsShowing);
            Assert.IsFalse(hud.MapCamera.enabled);
            view.ExitPlacement();
            yield return null;
            Assert.IsTrue(hud.IsShowing);
            Assert.IsTrue(view.EnterPanel());
            yield return null;
            Assert.IsFalse(hud.IsShowing);
            view.ExitPanel();
            yield return null;
            Assert.IsTrue(hud.IsShowing);
        }

        [UnityTest, Order(1)]
        public IEnumerator BattleMapHidesWhilePausedAndDestroysItsTextureWithScene()
        {
            sceneDirty = true;
            Assert.IsTrue(GameSession.Flow.StartBattle());
            yield return null;
            Assert.IsTrue(hud.IsShowing);
            GamePause.Pause();
            yield return null;
            Assert.IsFalse(hud.IsShowing);
            GamePause.Resume();
            yield return null;
            Assert.IsTrue(hud.IsShowing);
            RenderTexture texture = hud.MapCamera.targetTexture;
            Object.Destroy(hud.gameObject);
            yield return null; yield return null;
            Assert.IsTrue(texture == null);
        }

        [UnityTest, Order(0)]
        public IEnumerator SquareMapResourcesAndEnemyIntelHaveSeparateScreenAreas()
        {
            var gameHud = Object.FindAnyObjectByType<GameFlowHud>();
            var intel = Object.FindAnyObjectByType<EnemyIntelHud>();
            intel.TogglePreview();
            yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
            var map = hud.GetComponentInChildren<UnityEngine.UI.RawImage>().rectTransform;
            Assert.That(map.rect.width, Is.EqualTo(map.rect.height).Within(0.01f));
            RectTransform squadPanel = gameHud.GetComponentsInChildren<RectTransform>(true).First(t => t.name == "Sidebar_Squads");
            RectTransform gold = gameHud.GetComponentsInChildren<RectTransform>(true).First(t => t.name == "ResourceChip");
            var mapCorners = new Vector3[4]; var goldCorners = new Vector3[4];
            var squadCorners = new Vector3[4]; var intelCorners = new Vector3[4];
            ((RectTransform)hud.transform.Find("Visual")).GetWorldCorners(mapCorners);
            gold.GetWorldCorners(goldCorners);
            squadPanel.GetWorldCorners(squadCorners); intel.Area.GetWorldCorners(intelCorners);
            Assert.That(goldCorners[1].y, Is.LessThan(mapCorners[0].y));
            Assert.That(mapCorners[2].x - mapCorners[1].x, Is.EqualTo(goldCorners[2].x - goldCorners[1].x).Within(0.5f));
            Assert.That(mapCorners[2].x, Is.EqualTo(goldCorners[2].x).Within(0.5f));
            Assert.That(intelCorners[1].y, Is.LessThan(squadCorners[0].y));
            Assert.That(intelCorners[0].y, Is.GreaterThan(0f));
            intel.TogglePreview();
        }
    }
}
