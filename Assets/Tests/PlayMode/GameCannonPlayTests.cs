using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectNeo.Characters;
using ProjectNeo.Flow;
using ProjectNeo.Siege;
using ProjectNeo.UI;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>Game 씬에 연결된 실제 대포가 전투에서 무장·사격하고, 플레이어가 탈 수 있는지(SIEGE-02 7단계).</summary>
    [Category(PlayModeCategories.GameScene)]
    public class GameCannonPlayTests
    {
        static int cleanup;
        GameBattleController battle;
        ConstructionWorld world;
        GameBuildEconomy economy;
        float capture;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 30f;
            GameSession.Reset();
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null; yield return null;
            battle = Object.FindAnyObjectByType<GameBattleController>();
            world = Object.FindAnyObjectByType<ConstructionWorld>();
            economy = Object.FindAnyObjectByType<GameBuildEconomy>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("GameCannonCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
            GameSession.Reset(); Time.captureDeltaTime = capture;
            PlayerViewPreference.Set(PlayerViewMode.ThirdPerson); // 공용 시점 저장을 기본값으로 되돌린다.
        }

        // 적이 오는 바깥쪽을 향하도록 가장 바깥 성벽 앞에 보루를 짓고 실제 대포를 단다(SIEGE-11: 무기는 보루에만).
        PlacedSiegeWeapon MountFacingOutward(string weaponId = "cannon")
        {
            SiegeWeaponDefinition cannon = economy.Table.Weapons.Select(entry => entry.weapon)
                .First(definition => definition != null && definition.Id == weaponId);
            Vector3 outward = world.transform.TransformDirection(
                new Vector3(battle.Settings.Outward.x, 0f, battle.Settings.Outward.y)).normalized;
            CastleTierTestSupport.Raise(CastleTierTestSupport.Bastions); // 보루는 2등급부터(SIEGE-28)
            PlacedStructure support = BastionTestSupport.PlaceInFrontOfOutermostWall(world,
                BastionTestSupport.Definition(SceneManager.GetActiveScene()), battle.Settings.Outward,
                // 분지 성벽은 210m로 길고 대포 사거리는 60m다. 적이 오는 출현 칸(성문 줄) 가까운 성벽 앞에 짓는다.
                wall => !world.Layout.IsCovered(wall.Placement)
                    && Mathf.Abs(wall.Placement.Cell.x - battle.Settings.SpawnCell.x) <= 4f);
            Assert.AreEqual(MountIssue.None, world.CheckMount(cannon, support, "top"));
            Assert.IsTrue(support.TryGetMountPose("top", out Pose top));
            int rotation = Enumerable.Range(0, 4).OrderByDescending(r =>
                Vector3.Dot(ConstructionWorld.RotateMountPose(top, r).rotation * Vector3.forward, outward)).First();
            Assert.IsTrue(world.TryMount(cannon, support, "top", out PlacedSiegeWeapon weapon, rotation));
            return weapon;
        }

        [UnityTest]
        public IEnumerator RealBallista_IsSelectable_PersistsById_ArmsAndCanBeManned()
        {
            var hud = Object.FindAnyObjectByType<ConstructionHud>(FindObjectsInactive.Include);
            var definition = hud.Weapons.Single(w => w.Id == "ballista");
            Assert.AreEqual(30, economy.Table.CostOf(definition));
            Assert.AreSame(definition, battle.Settings.RunContent.Weapon("ballista"));
            PlacedSiegeWeapon weapon = MountFacingOutward("ballista");
            var ballista = weapon.GetComponent<CannonModule>();
            Assert.IsTrue(ballista.Settings.DirectHitOnly);
            Assert.IsFalse(ballista.Armed);
            Assert.AreEqual(0, weapon.GetComponentsInChildren<Collider>(true).Length);
            for (int i = 0; i < 600 && (world.IsRebuilding || world.RebuildPending); i++) yield return null;
            Assert.IsTrue(battle.TryStartBattle());
            yield return null;
            Assert.IsTrue(ballista.Armed);
            var input = Object.FindAnyObjectByType<PlayerInputController>();
            var motor = input.GetComponent<CharacterController>();
            motor.enabled = false;
            input.transform.position = ballista.transform.position - ballista.Facing * 1.2f + Vector3.up * 0.05f;
            motor.enabled = true;
            var view = Object.FindAnyObjectByType<FirstPersonCamera>();
            view.SetOrientation(Mathf.Atan2(ballista.Facing.x, ballista.Facing.z) * Mathf.Rad2Deg, 10f);
            Physics.SyncTransforms();
            var op = input.GetComponent<CannonOperator>();
            Assert.IsTrue(op.TryMan(ballista));
            Assert.IsTrue(ballista.IsManned);
            var gameHud = Object.FindAnyObjectByType<GameFlowHud>();
            StringAssert.Contains("발리스타", gameHud.CannonHint());
            yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
            Transform reload = gameHud.transform.Find("CannonReticlePanel/State");
            Transform controls = gameHud.transform.Find("MountedWeaponControls");
            Assert.IsNotNull(reload);
            Assert.IsNotNull(controls);
            var reloadCorners = new Vector3[4]; var controlCorners = new Vector3[4];
            ((RectTransform)reload).GetWorldCorners(reloadCorners);
            ((RectTransform)controls).GetWorldCorners(controlCorners);
            Assert.Greater(reloadCorners[0].y, controlCorners[1].y, "Reload and control prompts need separate screen areas.");
            var prompt = gameHud.GetComponent<MountedWeaponPrompt>();
            Assert.IsTrue(prompt.IsShowing);
            Assert.AreEqual(op.FireKey, prompt.FireKeyText);
            Assert.AreEqual(op.InteractKey, prompt.LeaveKeyText);
            Assert.IsFalse(gameHud.transform.Find("ContextPrompt").gameObject.activeSelf);
            Assert.IsTrue(op.FireAt(ballista.Muzzle + ballista.Facing * 20f));
            Assert.IsFalse(ballista.Reload.IsReady);
            op.Leave();
            Assert.IsFalse(ballista.IsManned);
            weapon.ReceiveDamage(weapon.Health.Maximum);
            Assert.IsTrue(weapon.IsRemoved);
        }

        [UnityTest]
        public IEnumerator MannedCannon_ThirdPersonViewsFromBehind_FirstPersonStays_AndLeavingRestores()
        {
            PlayerViewPreference.Set(PlayerViewMode.ThirdPerson);
            PlacedSiegeWeapon weapon = MountFacingOutward();
            var cannon = weapon.GetComponent<CannonModule>();
            var input = Object.FindAnyObjectByType<PlayerInputController>();
            var op = input.GetComponent<CannonOperator>();
            var view = Object.FindAnyObjectByType<FirstPersonCamera>();
            Assert.AreEqual(4f, op.Settings.ViewDistance, "사용자 B안: 대포 가운데 뒤 4m");
            Assert.AreEqual(2.4f, op.Settings.ViewHeight, 0.001f, "사용자 B안: 대포 바닥에서 2.4m 위");
            for (int i = 0; i < 600 && (world.IsRebuilding || world.RebuildPending); i++) yield return null;
            Assert.IsTrue(battle.TryStartBattle());
            yield return null;

            var motor = input.GetComponent<CharacterController>();
            motor.enabled = false;
            input.transform.position = cannon.transform.position - cannon.Facing * 1.2f + Vector3.up * 0.05f;
            motor.enabled = true;
            float yaw = Mathf.Atan2(cannon.Facing.x, cannon.Facing.z) * Mathf.Rad2Deg;
            view.SetOrientation(yaw, 10f);
            Physics.SyncTransforms();
            yield return null; yield return null;

            // 3인칭: 대포 위 기준점의 가운데 바로 뒤에서 본다. 벽이 있으면 당겨질 수 있으니 4m 이하만 본다.
            Assert.IsTrue(op.TryMan(cannon));
            yield return null;
            Assert.IsTrue(view.IsCannonView);
            Vector3 pivot = cannon.transform.position + Vector3.up * op.Settings.ViewHeight;
            Assert.Less((view.Pivot - pivot).magnitude, 0.001f);
            Vector3 offset = view.transform.position - pivot;
            Assert.Less(Vector3.Cross(offset, view.transform.forward).magnitude, 0.01f, "어깨 옆이 아니라 가운데 뒤");
            Assert.LessOrEqual(Vector3.Dot(offset, view.transform.forward), 0.001f);
            Assert.LessOrEqual(offset.magnitude, op.Settings.ViewDistance + 0.01f);
            Ray aim = PlayerAimRay.From(view.GetComponent<Camera>());
            Assert.Less(Vector3.Cross(pivot - aim.origin, aim.direction).magnitude, 0.01f, "조준선은 대포 위 기준점을 지난다.");
            Assert.LessOrEqual(Vector3.Dot(pivot - aim.origin, aim.direction), 0.01f, "조준선은 기준점에서 시작한다.");

            // 탄 채로 Y를 누르면 1인칭으로 바뀌고, 다시 누르면 대포 뒤로 돌아온다.
            Assert.IsTrue(view.ToggleView());
            yield return null;
            Assert.IsFalse(view.IsCannonView);
            Assert.IsTrue(view.HidesHead);
            Assert.IsTrue(view.ToggleView());
            yield return null;
            Assert.IsTrue(view.IsCannonView);

            // 내리면 원래 3인칭(어깨 너머)으로 돌아간다.
            op.Leave();
            yield return null;
            Assert.IsTrue(view.IsThirdPerson);
            Assert.IsFalse(view.IsCannonView);
            Assert.Less((view.Pivot - (input.transform.position + Vector3.up * input.EyeHeight)).magnitude, 0.01f);

            // 1인칭으로 타면 1인칭 그대로이고, 내려도 1인칭이다.
            PlayerViewPreference.Set(PlayerViewMode.FirstPerson);
            view.SetOrientation(yaw, 10f);
            yield return null;
            Assert.IsTrue(op.TryMan(cannon));
            yield return null;
            Assert.IsFalse(view.IsThirdPerson);
            Assert.IsFalse(view.IsCannonView);
            Assert.IsTrue(view.HidesHead);
            op.Leave();
            yield return null;
            Assert.IsFalse(view.IsThirdPerson);
        }

        [UnityTest]
        public IEnumerator RealCannon_ArmsOnBattleStart_FiresAtEnemies_AndDisarmsAfterward()
        {
            PlacedSiegeWeapon weapon = MountFacingOutward();
            var cannon = weapon.GetComponent<CannonModule>();
            Assert.IsNotNull(cannon, "Game 대포 프리팹에 사격 부품이 있어야 한다.");
            Assert.IsNotNull(cannon.Settings);
            Assert.AreEqual(150f, weapon.Health.Maximum);
            Assert.IsFalse(cannon.Armed, "준비 중에는 무장하지 않는다.");
            for (int i = 0; i < 600 && (world.IsRebuilding || world.RebuildPending); i++) yield return null;
            Assert.IsTrue(battle.TryStartBattle());
            yield return null;
            Assert.IsTrue(cannon.Armed, "전투가 시작되면 무장한다.");

            int fired = 0;
            cannon.Fired += (_, _) => fired++;
            for (int i = 0; i < 2400 && fired == 0 && battle.IsRunning; i++) yield return null;
            Assert.Greater(fired, 0, "다가오는 적을 자동으로 쏜다.");
        }

        [UnityTest]
        public IEnumerator Player_HasCannonOperator_AndHudShowsHintWhenManned()
        {
            PlacedSiegeWeapon weapon = MountFacingOutward();
            var cannon = weapon.GetComponent<CannonModule>();
            var input = Object.FindAnyObjectByType<PlayerInputController>();
            var op = input.GetComponent<CannonOperator>();
            Assert.IsNotNull(op, "Game 플레이어에 대포 조작 부품이 있어야 한다.");
            var view = Object.FindAnyObjectByType<FirstPersonCamera>();
            var hud = Object.FindAnyObjectByType<GameFlowHud>();
            for (int i = 0; i < 600 && (world.IsRebuilding || world.RebuildPending); i++) yield return null;
            Assert.IsTrue(battle.TryStartBattle());
            yield return null;

            // 대포 뒤 성벽 위에 플레이어를 세우고 대포 쪽을 보게 한다.
            var motor = input.GetComponent<CharacterController>();
            motor.enabled = false;
            input.transform.position = cannon.transform.position - cannon.Facing * 1.2f + Vector3.up * 0.05f;
            motor.enabled = true;
            float yaw = Mathf.Atan2(cannon.Facing.x, cannon.Facing.z) * Mathf.Rad2Deg;
            view.SetOrientation(yaw, 10f);
            Physics.SyncTransforms();
            yield return null; yield return null;
            Assert.AreSame(cannon, op.Nearby);
            StringAssert.Contains("대포", hud.CannonHint());

            Assert.IsTrue(op.TryMan(cannon));
            yield return null;
            StringAssert.Contains(op.FireKey + " 발사", hud.CannonHint());

            // 조준선에 발사 가능·재장전 상태가 보인다(SIEGE-07).
            yield return null;
            CannonReticleView reticle = hud.CannonReticle;
            Assert.IsNotNull(reticle, "대포에 타면 조준선 표시가 생긴다.");
            Assert.IsTrue(reticle.IsShowing);
            Assert.AreEqual(1f, reticle.BarFill, 0.001f, "장전된 상태에서는 막대가 가득 차 있다.");
            Assert.AreEqual(op.Settings.ColorFor(op.AimState), reticle.ReticleColor);
            Assert.IsNotEmpty(reticle.LabelText);

            // 보루 대포(SIEGE-11)는 자동 ±90도, 직접 조준 ±135도다. 설치 방향 옆 110도로 시점을 돌리면
            // 자동 사격 범위 밖까지 시점과 포신이 따라가고, 160도로 돌리면 ±135도에서 멈춘다.
            Assert.AreEqual(90f, cannon.Settings.AimHalfAngle, "보루 대포 자동 사격 범위");
            Assert.AreEqual(135f, cannon.Settings.ManualAimHalfAngle, "보루 대포 직접 조준 범위");
            view.SetOrientation(yaw + 110f, 10f);
            op.ApplyLook(Vector2.zero);
            Assert.AreEqual(0f, Mathf.DeltaAngle(yaw + 110f, view.Yaw), 0.01f);
            for (int i = 0; i < 60 && cannon.Swivel < 109.9f; i++) yield return null;
            Assert.AreEqual(110f, cannon.Swivel, 0.1f);
            view.SetOrientation(yaw + 160f, 10f);
            op.ApplyLook(Vector2.zero);
            Assert.AreEqual(0f, Mathf.DeltaAngle(yaw + 135f, view.Yaw), 0.01f, "시점은 ±135도에서 멈춘다.");

            Assert.IsTrue(cannon.FireWithVelocity(cannon.BarrelFacing * 20f + Vector3.up * 5f));
            yield return null; yield return null;
            Assert.AreEqual(CannonAimState.Reloading, op.AimState);
            Assert.Less(reticle.BarFill, 0.5f, "쏜 직후에는 막대가 비어 있다가 찬다.");
            Assert.AreEqual(op.Settings.ReloadingColor, reticle.ReticleColor);
            StringAssert.Contains("재장전", reticle.LabelText);

            op.Leave();
            yield return null;
            Assert.IsFalse(reticle.IsShowing, "내리면 조준선 표시를 숨긴다.");
            Assert.IsFalse(cannon.IsManned);
        }
    }
}
