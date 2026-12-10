using System.Collections;
using System.IO;
using NUnit.Framework;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Flow;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>Game 씬의 3인칭 시점과 1인칭 전환(COMBAT-26).</summary>
    [Category(PlayModeCategories.GameScene)]
    public class GameViewPlayTests
    {
        static int cleanup;
        string folder;
        float capture;
        FirstPersonCamera view;
        PlayerInputController player;
        Vector3 startPosition;
        float startYaw;
        bool sceneLoaded;
        bool sceneDirty;

        [UnityOneTimeSetUp]
        public IEnumerator OneTimeSetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 30f;
            folder = Path.Combine(Path.GetTempPath(), "ProjectNeoView_" + Path.GetRandomFileName());
            PlayerViewPreference.UseStore(new PlayerViewStore(folder));
            yield return LoadFreshGame();
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 30f;
            if (!sceneLoaded || sceneDirty)
                yield return LoadFreshGame();
            else
                ResetViewState();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (sceneLoaded && !sceneDirty) ResetViewState();
            yield break;
        }

        [UnityOneTimeTearDown]
        public IEnumerator OneTimeTearDown()
        {
            yield return UnloadAllScenes();
            GameSession.Reset(); Time.captureDeltaTime = capture;
            PlayerViewPlayModeSetUp.UseShared();
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        IEnumerator LoadFreshGame()
        {
            if (sceneLoaded) yield return UnloadAllScenes();
            GameSession.Reset();
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null;
            view = Object.FindAnyObjectByType<FirstPersonCamera>();
            player = Object.FindAnyObjectByType<PlayerInputController>();
            startPosition = player.transform.position;
            startYaw = view.Yaw;
            sceneLoaded = true;
            sceneDirty = false;
        }

        void ResetViewState()
        {
            view.ForceFirstPerson = false;
            if (!view.IsThirdPerson) view.ToggleView();
            player.SetMovementSuspended(false);
            var motor = player.GetComponent<CharacterController>();
            motor.enabled = false;
            player.transform.position = startPosition;
            motor.enabled = true;
            view.SetOrientation(startYaw, 0f);
            Physics.SyncTransforms();
        }

        static IEnumerator UnloadAllScenes()
        {
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("GameViewCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
        }

        static IEnumerator Frames(int count) { for (int i = 0; i < count; i++) yield return null; }

        float Behind => Vector3.Dot(view.Pivot - view.transform.position, view.transform.forward);

        GameObject Box(Vector3 position, Vector3 scale)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, view.Yaw, 0f));
            box.transform.localScale = scale;
            Physics.SyncTransforms();
            return box;
        }

        // 다른 지형·건물에 닿지 않는 높은 곳에서 카메라만 본다.
        IEnumerator Lift()
        {
            player.SetMovementSuspended(true);
            var motor = player.GetComponent<CharacterController>();
            motor.enabled = false;
            player.transform.position += Vector3.up * 60f;
            motor.enabled = true;
            view.SetOrientation(view.Yaw, 0f);
            Physics.SyncTransforms();
            yield return WaitForDefaultDistance();
        }

        IEnumerator WaitForDefaultDistance()
        {
            float target = player.Settings.ThirdPersonDistance;
            for (int i = 0; i < 45; i++)
            {
                yield return null;
                if (Mathf.Abs(target - Behind) < 0.05f && !view.HidesHead) yield break;
            }
        }

        [UnityTest, Order(0)]
        public IEnumerator Default_IsThirdPerson_BehindTheRightShoulder_WithTheHeadShown()
        {
            yield return Lift();
            Assert.IsTrue(view.IsThirdPerson);
            Assert.IsFalse(view.HidesHead);
            Assert.AreEqual(player.Settings.ThirdPersonDistance, Behind, 0.1f);
            Assert.AreEqual(player.Settings.ThirdPersonShoulderOffset,
                Vector3.Dot(view.transform.position - view.Pivot, view.transform.right), 0.05f);
        }

        [UnityTest, Order(0)]
        public IEnumerator WallBehind_PullsTheCameraIn_AndHidesTheHeadWhenTooClose()
        {
            yield return Lift();
            Vector3 back = -view.transform.forward;
            GameObject wall = Box(view.Pivot + back * 2f, new Vector3(8f, 8f, 0.4f));
            yield return Frames(3);
            Assert.Less(Behind, 1.8f);
            Assert.Greater(Behind, 1f);
            wall.transform.position = view.Pivot + back * 0.8f;
            Physics.SyncTransforms();
            yield return Frames(3);
            Assert.IsTrue(view.HidesHead);
            Object.Destroy(wall);
            yield return WaitForDefaultDistance();
            Assert.AreEqual(player.Settings.ThirdPersonDistance, Behind, 0.1f);
            Assert.IsFalse(view.HidesHead);
        }

        [UnityTest, Order(0)]
        public IEnumerator AimRay_IgnoresThingsBetweenCameraAndPlayer()
        {
            yield return Lift();
            Vector3 forward = view.transform.forward;
            GameObject between = Box(view.transform.position + forward * 2f, Vector3.one * 0.2f);
            GameObject ahead = Box(view.transform.position + forward * 10f, Vector3.one * 2f);
            Ray ray = PlayerAimRay.From(view.GetComponent<Camera>());
            Assert.IsTrue(Physics.Raycast(ray, out RaycastHit hit, 50f));
            Assert.AreSame(ahead, hit.collider.gameObject);
            Object.Destroy(between);
            Object.Destroy(ahead);
        }

        [UnityTest, Order(1)]
        public IEnumerator Key_TogglesView_InPreparation_AndBattle()
        {
            sceneDirty = true;
            using var inputScope = new FocusIndependentInputScope();
            Keyboard original = Keyboard.current;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                yield return Press(keyboard);
                Assert.IsFalse(view.IsThirdPerson);
                Assert.IsTrue(view.HidesHead);
                yield return Press(keyboard);
                Assert.IsTrue(view.IsThirdPerson);

                var battle = Object.FindAnyObjectByType<GameBattleController>();
                for (int i = 0; i < 600 && !battle.CanStart; i++) yield return null;
                Assert.IsTrue(battle.TryStartBattle());
                yield return null;
                yield return Press(keyboard);
                Assert.IsFalse(view.IsThirdPerson);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                original?.MakeCurrent();
            }
        }

        static IEnumerator Press(Keyboard keyboard)
        {
            Cursor.lockState = CursorLockMode.Locked;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Y));
            yield return Frames(2);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Frames(2);
        }

        [UnityTest, Order(0)]
        public IEnumerator Interaction_FindsTheNpcUnderTheCrosshair_InThirdPerson()
        {
            var interaction = Object.FindAnyObjectByType<PreparationInteraction>();
            StationNpc npc = Object.FindAnyObjectByType<ConstructionStation>().Npc;
            Vector3 near = npc.transform.position + npc.transform.forward * 2.2f;
            near.y = npc.transform.position.y;
            var motor = player.GetComponent<CharacterController>();
            motor.enabled = false; player.transform.position = near; motor.enabled = true;
            // 조준을 돌리면 어깨 카메라 자리도 바뀌므로 몇 번 맞춰 간다.
            for (int i = 0; i < 12; i++)
            {
                Vector3 angles = Quaternion.LookRotation(npc.transform.position + Vector3.up * 1.2f - view.transform.position).eulerAngles;
                view.SetOrientation(angles.y, Mathf.DeltaAngle(0f, angles.x));
                yield return null;
            }
            Cursor.lockState = CursorLockMode.Locked;
            interaction.RefreshTarget();
            Assert.IsTrue(view.IsThirdPerson);
            Assert.IsNotNull(interaction.Target);
            Assert.AreSame(npc, interaction.Target.Npc);
        }

        [UnityTest, Order(0)]
        public IEnumerator ForcedFirstPerson_BlocksToggle_AndReturns()
        {
            view.ForceFirstPerson = true;
            yield return null;
            Assert.IsFalse(view.IsThirdPerson);
            Assert.IsFalse(view.ToggleView());
            view.ForceFirstPerson = false;
            yield return null;
            Assert.IsTrue(view.IsThirdPerson);
        }

        [UnityTest, Order(0)]
        public IEnumerator ArrowInThePlayer_ShowsInThirdPerson_AndHidesInFirstPerson()
        {
            yield return Lift();
            var settings = StuckArrowSettings.Create();
            GameObject arrow = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(arrow.GetComponent<Collider>());
            arrow.transform.position = view.Pivot;
            var stuck = arrow.AddComponent<StuckArrow>();
            stuck.Configure(settings);
            Assert.IsTrue(stuck.Stick(player.GetComponent<CharacterController>(), 0f));
            var part = arrow.GetComponent<Renderer>();
            yield return Frames(2);
            Assert.IsFalse(part.forceRenderingOff);
            view.ToggleView();
            yield return Frames(2);
            Assert.IsTrue(part.forceRenderingOff);
            view.ToggleView();
            yield return Frames(2);
            Assert.IsFalse(part.forceRenderingOff);
            Object.Destroy(arrow);
            Object.Destroy(settings);
        }
    }
}
