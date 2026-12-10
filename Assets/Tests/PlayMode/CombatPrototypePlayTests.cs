using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Stats;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace ProjectNeo.Tests
{
    [Category(PlayModeCategories.Prototype)]
    public class CombatPrototypePlayTests
    {
        const string SceneName = "CombatPrototype";
        Scene scene;
        CharacterActor player;
        CharacterActor dummy;
        PlayerInputController input;
        CursorLockMode cursorLock;
        bool cursorVisible;
        float previousCapture;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousCapture = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 30f;
            cursorLock = Cursor.lockState;
            cursorVisible = Cursor.visible;
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            var actors = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<CharacterActor>()).ToArray();
            player = actors.Single(actor => actor.name == "Player");
            dummy = actors.Single(actor => actor.name == "TrainingDummy_1");
            input = player.GetComponent<PlayerInputController>();
            input.enabled = false;
            Place(player, Vector3.zero);
            Place(dummy, new Vector3(0f, 0f, 2f));
            Physics.SyncTransforms();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return SceneManager.UnloadSceneAsync(scene);
            Time.captureDeltaTime = previousCapture;
            Cursor.lockState = cursorLock;
            Cursor.visible = cursorVisible;
        }

        static void Place(CharacterActor actor, Vector3 position)
        {
            var motor = actor.GetComponent<CharacterController>();
            if (motor != null) motor.enabled = false;
            actor.transform.position = position;
            if (motor != null) motor.enabled = true;
        }

        [UnityTest]
        public IEnumerator Attack_HitsAfterDelay_RejectsSpam_AndKillsDummy()
        {
            Assert.IsTrue(player.TryAttack());
            Assert.IsFalse(player.TryAttack());
            Assert.AreEqual(100f, dummy.Health.Current, "선딜레이 전에 피해가 들어가면 안 된다.");
            yield return new WaitForSeconds(player.Profile.ImpactDelay + 0.05f);
            Assert.AreEqual(75f, dummy.Health.Current);
            while (!dummy.Health.IsDead)
            {
                yield return new WaitForSeconds(0.75f);
                Assert.IsTrue(player.TryAttack());
                yield return new WaitForSeconds(player.Profile.ImpactDelay + 0.05f);
            }
            Assert.AreEqual(0f, dummy.Health.Current);
            Assert.IsFalse(dummy.GetComponent<Collider>().enabled);
        }

        [UnityTest]
        public IEnumerator Attack_RejectsTargetsBehindOutOfRangeAndBehindWall()
        {
            Vector3[] positions = { new Vector3(0f, 0f, -2f), new Vector3(0f, 0f, 5f), new Vector3(0f, 0f, 2f) };
            for (int i = 0; i < positions.Length; i++)
            {
                Place(dummy, positions[i]);
                GameObject wall = null;
                if (i == 2)
                {
                    wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    SceneManager.MoveGameObjectToScene(wall, scene);
                    wall.transform.position = new Vector3(0f, 1f, 1f);
                    wall.transform.localScale = new Vector3(2f, 2f, 0.2f);
                }
                Physics.SyncTransforms();
                Assert.IsTrue(player.TryAttack());
                yield return new WaitForSeconds(0.75f);
                Assert.AreEqual(100f, dummy.Health.Current);
                if (wall != null) Object.Destroy(wall);
            }
        }

        [UnityTest]
        public IEnumerator Death_CancelsPendingAttackAndMovement()
        {
            player.TryAttack();
            player.ReceiveDamage(100f);
            Vector3 start = player.transform.position;
            input.Move(Vector2.up, 0f, 0.1f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(100f, dummy.Health.Current);
            Assert.AreEqual(start, player.transform.position);
            Assert.IsFalse(player.TryAttack());
        }

        [UnityTest]
        public IEnumerator Soldier_UsesItsOwnStats_AndAppliesStatChangesToAttacks()
        {
            var definition = SoldierDefinition.Create("test_soldier", new ProjectNeo.Economy.Cost(0),
                new StatValue(StatType.MaxHealth, 80f), new StatValue(StatType.Attack, 20f),
                new StatValue(StatType.AttackSpeed, 1f), new StatValue(StatType.AttackRange, 2.5f));
            var root = new GameObject("TestSoldier");
            root.SetActive(false);
            SceneManager.MoveGameObjectToScene(root, scene);
            var soldier = root.AddComponent<CharacterActor>();
            soldier.Configure(definition, player.Profile);
            try
            {
                root.transform.position = new Vector3(-10f, 0f, 0f);
                Place(dummy, new Vector3(-10f, 0f, 2f));
                root.SetActive(true);
                Assert.IsNull(soldier.Character, "잡졸을 영웅 데이터로 바꾸지 않는다.");
                Assert.AreEqual(80f, soldier.Health.Current);
                soldier.Stats.AddModifier(StatModifier.Flat(StatType.Attack, 10f), this);
                Physics.SyncTransforms();
                Assert.IsTrue(soldier.TryAttack());
                yield return new WaitForSeconds(soldier.Profile.ImpactDelay + 0.05f);
                Assert.AreEqual(70f, dummy.Health.Current);
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(definition);
            }
        }

        [UnityTest]
        public IEnumerator FirstPersonCamera_ClampsPitch_AndFollowsPlayerAtEyeHeight()
        {
            var view = scene.GetRootGameObjects().Select(root => root.GetComponent<FirstPersonCamera>())
                .Single(camera => camera != null);
            var settings = Resources.FindObjectsOfTypeAll<PlayerControlSettings>().First();
            view.Look(new Vector2(0f, 10000f));
            yield return null;
            Assert.That(Mathf.DeltaAngle(0f, view.transform.eulerAngles.x), Is.EqualTo(settings.MinimumPitch).Within(0.1f));
            view.Look(new Vector2(0f, -10000f));
            yield return null;
            Assert.That(Mathf.DeltaAngle(0f, view.transform.eulerAngles.x), Is.EqualTo(settings.MaximumPitch).Within(0.1f));
            view.Look(new Vector2(0f, (settings.MaximumPitch - settings.InitialPitch) / settings.MouseSensitivity));
            Place(player, new Vector3(0f, 0f, -13f));
            Physics.SyncTransforms();
            yield return null;
            // 얼굴 앞으로 CameraForwardOffset만큼 내민다(SIEGE-36, 내 모델 머리 안쪽이 보이지 않게).
            Vector3 flatForward = Quaternion.Euler(0f, view.transform.eulerAngles.y, 0f) * Vector3.forward;
            Vector3 pivot = player.transform.position + Vector3.up * settings.CameraHeight + flatForward * settings.CameraForwardOffset;
            Assert.That(Vector3.Distance(view.transform.position, pivot), Is.LessThan(0.01f));
            // SIEGE-36 1인칭 몸: 원래 기사 모델의 몸 메시는 그림자만 그린다(화면에는 머리 없는 복사본 _FirstPerson, 무기는 그대로 보인다).
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly,
                player.transform.Find("Visual").GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .First(skin => !skin.transform.GetComponentsInParent<Transform>(true).Any(node => node.name.EndsWith("_FirstPerson")))
                    .shadowCastingMode);
        }

        [UnityTest]
        public IEnumerator Locomotion_KeyboardHoldsReleaseAndBothModifierSides()
        {
            using var focus = new FocusIndependentInputScope();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                input.enabled = true;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftCtrl, Key.LeftShift));
                yield return null;
                yield return null;
                Assert.IsTrue(input.IsCrouching);
                Assert.IsFalse(input.IsSprinting);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightShift));
                yield return null;
                yield return null;
                Assert.IsFalse(input.IsCrouching);
                Assert.IsTrue(input.IsSprinting);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightCtrl));
                yield return null;
                yield return null;
                Assert.IsTrue(input.IsCrouching);
                Assert.IsFalse(input.IsSprinting);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                yield return null;
                Assert.IsFalse(input.IsCrouching);
                Assert.IsFalse(input.IsSprinting);
            }
            finally
            {
                input.enabled = false;
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator Locomotion_CrouchOverridesSprint_AndRestoresSpeedAndFeet()
        {
            Place(dummy, new Vector3(10f, 0f, 10f));
            var motor = player.GetComponent<CharacterController>();
            float height = motor.height;
            float bottom = motor.center.y - height * 0.5f;
            float speed = player.Stats.GetValue(StatType.MoveSpeed);
            input.SetLocomotion(true, true);
            Assert.IsTrue(input.IsCrouching);
            Assert.IsFalse(input.IsSprinting);
            Assert.Less(motor.height, height);
            Assert.That(motor.center.y - motor.height * 0.5f, Is.EqualTo(bottom).Within(0.001f));
            input.Move(Vector2.one, 0f, 0.1f);
            var position = player.transform.position;
            Assert.That(new Vector2(position.x, position.z).magnitude, Is.EqualTo(speed * 0.05f).Within(0.02f));
            input.SetLocomotion(false, true);
            Assert.IsFalse(input.IsCrouching);
            Assert.IsTrue(input.IsSprinting);
            Assert.That(motor.height, Is.EqualTo(height));
            Vector3 start = player.transform.position;
            input.Move(Vector2.one, 0f, 0.1f);
            Vector3 delta = player.transform.position - start;
            Assert.That(new Vector2(delta.x, delta.z).magnitude, Is.EqualTo(speed * 0.15f).Within(0.02f));
            input.SetLocomotion(false, false);
            start = player.transform.position;
            input.Move(Vector2.up, 0f, 0.1f);
            Assert.That(player.transform.position.z - start.z, Is.EqualTo(speed * 0.1f).Within(0.02f));
            Assert.That(player.Stats.GetValue(StatType.MoveSpeed), Is.EqualTo(speed));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Jump_RisesToConfiguredHeight_LandsAndCannotDoubleJump()
        {
            Place(dummy, new Vector3(10f, 0f, 10f));
            const float step = 0.02f;
            for (int i = 0; i < 10; i++) input.Move(Vector2.zero, 0f, step);
            float ground = player.transform.position.y;
            Assert.IsTrue(input.TryJump());
            Assert.IsTrue(input.IsJumping);
            Assert.IsFalse(input.TryJump(), "공중에서 다시 뛰지 않는다.");
            float peak = ground;
            for (int i = 0; i < 200 && input.IsJumping; i++)
            {
                input.Move(Vector2.zero, 0f, step);
                peak = Mathf.Max(peak, player.transform.position.y);
                if (i == 5) Assert.IsFalse(input.TryJump(), "공중에서 다시 뛰지 않는다.");
            }
            Assert.IsFalse(input.IsJumping, "착지해야 한다.");
            Assert.That(peak - ground, Is.EqualTo(input.Settings.JumpHeight).Within(0.1f));
            Assert.Less(input.Settings.JumpHeight, 3f, "3m 성벽 한 칸은 넘지 못한다.");
            Assert.That(player.transform.position.y, Is.EqualTo(ground).Within(0.05f));
            input.Move(Vector2.zero, 0f, step);
            Assert.IsTrue(input.TryJump(), "착지한 뒤에는 다시 뛸 수 있다.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Jump_BlockedWhileCrouchingOrSuspended_KeepsSprintTakeoffWithPartialAirControl()
        {
            Place(dummy, new Vector3(10f, 0f, 10f));
            const float step = 0.02f;
            float speed = player.Stats.GetValue(StatType.MoveSpeed);
            input.SetLocomotion(true, false);
            input.Move(Vector2.zero, 0f, step);
            Assert.IsFalse(input.TryJump(), "웅크린 채로는 뛰지 않는다.");
            input.SetLocomotion(false, false);
            input.SetMovementSuspended(true);
            Assert.IsFalse(input.TryJump(), "이동이 멈춘 동안(사다리·대포·건설·낙하)은 뛰지 않는다.");
            input.SetMovementSuspended(false);

            input.SetLocomotion(false, true);
            for (int i = 0; i < 5; i++) input.Move(Vector2.up, 0f, step);
            Assert.IsTrue(input.TryJump());
            input.SetLocomotion(true, true);
            Assert.IsFalse(input.IsCrouching, "공중에서는 웅크리지 않는다.");
            float sprint = speed * input.Settings.SprintSpeedMultiplier;
            float control = input.Settings.AirControl;
            Vector3 start = player.transform.position;
            input.Move(Vector2.right, 0f, step);
            Vector3 delta = player.transform.position - start;
            Assert.That(delta.z, Is.EqualTo(sprint * (1f - control) * step).Within(0.01f), "뛸 때의 달리기 속도를 유지한다.");
            Assert.That(delta.x, Is.EqualTo(sprint * control * step).Within(0.01f), "공중 입력은 일부만 반영한다.");
            for (int i = 0; i < 200 && input.IsJumping; i++) input.Move(Vector2.zero, 0f, step);
            Assert.IsFalse(input.IsJumping);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Locomotion_LowCeilingBlocksStanding_AndEyeHeightTracksCapsule()
        {
            var motor = player.GetComponent<CharacterController>();
            float standingHeight = motor.height;
            input.SetLocomotion(true, false);
            float crouchingHeight = motor.height;
            var ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SceneManager.MoveGameObjectToScene(ceiling, scene);
            ceiling.transform.position = new Vector3(0f, (standingHeight + crouchingHeight) * 0.5f, 0f);
            ceiling.transform.localScale = new Vector3(3f, 0.1f, 3f);
            Physics.SyncTransforms();
            input.SetLocomotion(false, true);
            Assert.IsTrue(input.IsCrouching);
            Assert.IsFalse(input.IsSprinting);
            yield return new WaitForSeconds(0.25f);
            var view = scene.GetRootGameObjects().Select(root => root.GetComponent<FirstPersonCamera>()).Single(camera => camera != null);
            Assert.That(view.transform.position.y - player.transform.position.y, Is.EqualTo(input.EyeHeight).Within(0.01f));
            ceiling.GetComponent<Collider>().isTrigger = true;
            Physics.SyncTransforms();
            input.SetLocomotion(false, true);
            Assert.IsFalse(input.IsCrouching, "트리거는 일어서기를 막지 않는다.");
            Assert.IsTrue(input.IsSprinting);
            input.SetMovementSuspended(true);
            Vector3 start = player.transform.position;
            input.Move(Vector2.up, 0f, 0.1f);
            Assert.AreEqual(start, player.transform.position);
            Assert.IsFalse(input.IsSprinting);
            input.SetMovementSuspended(false);
            Object.Destroy(ceiling);
        }

        [UnityTest]
        public IEnumerator Locomotion_ViewSmoothsPostureAndReversal_WithoutDelayingPlayerPosition()
        {
            var view = scene.GetRootGameObjects().Select(root => root.GetComponent<FirstPersonCamera>()).Single(camera => camera != null);
            float originalCaptureDeltaTime = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 0.02f;
                yield return null;
                float standingEye = view.transform.position.y - player.transform.position.y;
                input.SetLocomotion(true, false);
                float crouchingEye = input.EyeHeight;
                yield return null;
                yield return null;
                float midEye = view.transform.position.y - player.transform.position.y;
                Assert.That(midEye, Is.GreaterThan(crouchingEye).And.LessThan(standingEye));
                input.SetLocomotion(false, false);
                Place(player, new Vector3(4f, 2f, 0f));
                yield return null;
                yield return null;
                float reversedEye = view.transform.position.y - player.transform.position.y;
                Assert.That(reversedEye, Is.GreaterThan(midEye).And.LessThan(standingEye));
                Assert.That(view.transform.position.x, Is.EqualTo(player.transform.position.x).Within(0.001f));
                yield return new WaitForSeconds(0.25f);
                Assert.That(view.transform.position.y - player.transform.position.y, Is.EqualTo(standingEye).Within(0.001f));
                input.SetLocomotion(true, false);
                yield return new WaitForSeconds(0.25f);
                Assert.That(view.transform.position.y - player.transform.position.y, Is.EqualTo(crouchingEye).Within(0.001f));
                view.enabled = false;
                input.SetLocomotion(false, false);
                view.enabled = true;
                Assert.That(view.transform.position.y - player.transform.position.y, Is.EqualTo(standingEye).Within(0.001f),
                    "카메라를 다시 켤 때는 오래된 보간 높이를 사용하지 않는다.");
            }
            finally
            {
                Time.captureDeltaTime = originalCaptureDeltaTime;
            }
        }

        [UnityTest]
        public IEnumerator Movement_UsesStatsCameraYawAndNormalizedDiagonal_AndStopsAtWall()
        {
            Place(dummy, new Vector3(10f, 0f, 10f));
            Physics.SyncTransforms();
            float speed = player.Character.Stats.GetValue(StatType.MoveSpeed);
            input.Move(Vector2.one, 90f, 0.1f);
            Vector3 displacement = player.transform.position;
            Assert.That(new Vector2(displacement.x, displacement.z).magnitude, Is.EqualTo(speed * 0.1f).Within(0.02f));
            Assert.Greater(displacement.x, 0f);
            Assert.Less(displacement.z, 0f);
            Place(player, new Vector3(0f, 0f, 23f));
            for (int i = 0; i < 20; i++) input.Move(Vector2.up, 0f, 0.05f);
            Assert.Less(player.transform.position.z, 24.5f);
            yield return null;
        }
    }
}
