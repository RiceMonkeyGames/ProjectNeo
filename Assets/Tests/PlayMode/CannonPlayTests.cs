using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProjectNeo.Combat;
using ProjectNeo.Siege;
using ProjectNeo.Stats;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>대포 자동 사격·포탄 폭발(SIEGE-02 4단계). 건설 시험 씬에 시험용 대포와 허수아비를 놓는다.</summary>
    [Category(PlayModeCategories.Prototype)]
    public class CannonPlayTests
    {
        Scene scene;
        ConstructionWorld world;
        ConstructionSandbox sandbox;
        float previousCapture;
        readonly List<Object> owned = new List<Object>();
        T Own<T>(T value) where T : Object { owned.Add(value); return value; }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousCapture = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 30f;
            yield return SceneManager.LoadSceneAsync("ConstructionPrototype", LoadSceneMode.Additive);
            scene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            var roots = scene.GetRootGameObjects();
            world = roots.Select(root => root.GetComponent<ConstructionWorld>()).Single(value => value != null);
            sandbox = roots.Select(root => root.GetComponent<ConstructionSandbox>()).Single(value => value != null);
            roots.Select(root => root.GetComponent<PlacementController>()).Single(value => value != null).enabled = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (Object value in owned) if (value != null) Object.Destroy(value);
            owned.Clear();
            yield return SceneManager.UnloadSceneAsync(scene);
            Time.captureDeltaTime = previousCapture;
        }

        CannonModule MountCannon(CannonSettings settings)
        {
            var template = Own(new GameObject("TestCannonTemplate"));
            template.SetActive(false);
            SceneManager.MoveGameObjectToScene(template, scene);
            template.AddComponent<PlacedSiegeWeapon>();
            template.AddComponent<CannonModule>().Configure(settings, null);
            SiegeWeaponDefinition definition = Own(SiegeWeaponDefinition.Create("test_cannon", "test_cannon",
                new Vector3(1.2f, 1.1f, 1.8f), template, 150f));
            // 수성 무기는 보루에만 놓는다(SIEGE-11). 성벽 옆에 보루를 하나씩 지어 보며,
            // 정면 70m 안에 다른 성 조각이 없는 보루와 방향을 고른다. 포탄과 허수아비가 성벽에 막히지 않게 한다.
            BuildPieceDefinition bastion = BastionTestSupport.Definition(scene);
            foreach (PlacedStructure wall in world.Structures.Where(piece => piece.Placement.Definition.Kind == BuildPieceKind.Wall
                && piece.Placement.Level == 0).ToArray())
            {
                PlacedStructure support = BastionTestSupport.PlaceBeside(world, bastion, wall, out _, Vector2Int.up);
                if (support == null) continue;
                Physics.SyncTransforms();
                if (!support.TryGetMountPose("top", out Pose top)) continue;
                for (int rotation = 0; rotation < 4; rotation++)
                {
                    Vector3 facing = ConstructionWorld.RotateMountPose(top, rotation).rotation * Vector3.forward;
                    facing.y = 0f;
                    facing.Normalize();
                    if (!ClearAhead(support, top.position, facing)) continue;
                    Assert.IsTrue(world.TryMount(definition, support, "top", out PlacedSiegeWeapon weapon, rotation));
                    weapon.gameObject.SetActive(true);
                    return weapon.GetComponent<CannonModule>();
                }
            }
            Assert.Fail("정면이 트인 보루가 없다.");
            return null;
        }

        static bool ClearAhead(PlacedStructure support, Vector3 top, Vector3 facing)
        {
            foreach (float height in new[] { 0.5f, 2.5f })
                foreach (float side in new[] { -3f, 0f, 3f })
                {
                    Vector3 origin = new Vector3(top.x, height, top.z) + Vector3.Cross(Vector3.up, facing) * side;
                    foreach (RaycastHit hit in Physics.RaycastAll(origin, facing, 70f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        var piece = hit.collider.GetComponentInParent<PlacedStructure>();
                        if (piece != null && piece != support) return false;
                    }
                }
            return true;
        }

        CharacterActor Dummy(Vector3 groundPosition, CombatTeam team)
        {
            var root = Own(new GameObject("Dummy_" + team));
            root.SetActive(false);
            SceneManager.MoveGameObjectToScene(root, scene);
            var actor = root.AddComponent<CharacterActor>();
            actor.Configure(sandbox.Unit.Character.Definition, sandbox.Unit.Profile, team);
            var body = root.AddComponent<CapsuleCollider>();
            body.height = 2f; body.radius = 0.4f; body.center = Vector3.up;
            root.transform.position = groundPosition;
            root.SetActive(true);
            return actor;
        }

        static Vector3 Ground(CannonModule cannon, float forward, float side = 0f)
        {
            Vector3 right = Vector3.Cross(Vector3.up, cannon.Facing);
            Vector3 point = cannon.Muzzle + cannon.Facing * forward + right * side;
            point.y = 0f;
            return point;
        }

        static IEnumerator WaitForShells(int frames = 300)
        {
            for (int i = 0; i < frames && CannonShell.Active.Count > 0; i++) yield return null;
            Assert.AreEqual(0, CannonShell.Active.Count, "포탄이 제때 터지거나 사라져야 한다.");
        }

        [UnityTest]
        public IEnumerator ArmedCannon_AutoFiresAtNearestEnemy_AndBlastSparesAllies()
        {
            CannonModule cannon = MountCannon(Own(CannonSettings.Create(autoScatterRadius: 0f)));
            CharacterActor near = Dummy(Ground(cannon, 12f), CombatTeam.Hostile);
            CharacterActor far = Dummy(Ground(cannon, 25f), CombatTeam.Hostile);
            CharacterActor ally = Dummy(Ground(cannon, 12f, 1.2f), CombatTeam.Allied);
            Physics.SyncTransforms();
            float expected = DamageRules.Calculate(40f, near.Stats.GetValue(StatType.Defense), 1f);
            int fired = 0;
            cannon.Fired += (_, _) => fired++;

            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(0, fired, "무장 전에는 쏘지 않는다.");

            cannon.SetArmed(true);
            for (int i = 0; i < 300 && near.Health.Current >= near.Health.Maximum; i++) yield return null;
            Assert.AreEqual(1, fired);
            Assert.AreSame(near, cannon.LastTarget, "가장 가까운 적을 노린다.");
            Assert.AreEqual(near.Health.Maximum - expected, near.Health.Current, 0.01f, "포탄 중심 피해에서 방어력을 뺀다.");
            Assert.AreEqual(far.Health.Maximum, far.Health.Current, "반경 밖 적은 다치지 않는다.");
            Assert.AreEqual(ally.Health.Maximum, ally.Health.Current, "아군 피해는 꺼져 있다.");
            Assert.IsFalse(cannon.Reload.IsReady, "쏜 뒤에는 재장전한다.");
            Assert.IsFalse(cannon.TryAutoFire());
            yield return WaitForShells();
        }

        [UnityTest]
        public IEnumerator BallistaBolt_HitsOnlyFirstEnemy_WithoutSplashOrPenetration()
        {
            CannonModule ballista = MountCannon(Own(CannonSettings.Create(directHitOnly: true,
                shellSpeed: 60f, centerDamage: 60f, reloadSeconds: 4f, autoScatterRadius: 0f)));
            CharacterActor first = Dummy(Ground(ballista, 12f), CombatTeam.Hostile);
            CharacterActor behind = Dummy(Ground(ballista, 14f), CombatTeam.Hostile);
            CharacterActor beside = Dummy(Ground(ballista, 12f, 1.2f), CombatTeam.Hostile);
            CharacterActor ally = Dummy(Ground(ballista, 8f), CombatTeam.Allied);
            Physics.SyncTransforms();
            Assert.IsInstanceOf<NearestCannonTargetSelector>(ballista.Selector);
            ballista.SetArmed(true);
            Assert.IsTrue(ballista.TryAutoFire());
            ballista.SetManned(true); // Test one shot only.
            yield return WaitForShells();
            float damage = DamageRules.Calculate(60f, first.Stats.GetValue(StatType.Defense), 1f);
            Assert.AreEqual(first.Health.Maximum - damage, first.Health.Current, 0.01f);
            foreach (CharacterActor untouched in new[] { behind, beside, ally })
                Assert.AreEqual(untouched.Health.Maximum, untouched.Health.Current);
        }

        [UnityTest]
        public IEnumerator BallistaBolt_StopsAtObstacle_WithoutDamagingNearbyEnemy()
        {
            CannonModule ballista = MountCannon(Own(CannonSettings.Create(directHitOnly: true,
                shellSpeed: 60f, autoScatterRadius: 0f)));
            CharacterActor target = Dummy(Ground(ballista, 12f), CombatTeam.Hostile);
            var obstacle = Own(GameObject.CreatePrimitive(PrimitiveType.Cube));
            SceneManager.MoveGameObjectToScene(obstacle, scene);
            obstacle.transform.position = Ground(ballista, 11f) + Vector3.up * 3f;
            obstacle.transform.localScale = new Vector3(4f, 6f, 0.3f);
            Physics.SyncTransforms();
            ballista.SetArmed(true);
            ballista.SetManned(true);
            Assert.IsTrue(ballista.FireAt(target.Body.bounds.center));
            yield return WaitForShells();
            Assert.AreEqual(target.Health.Maximum, target.Health.Current);
        }

        [UnityTest]
        public IEnumerator BallistaBolt_EmbedsInEnemy_FollowsIt_AndExpiresWithoutRepeatedDamage()
        {
            CannonModule ballista = MountCannon(Own(CannonSettings.Create(directHitOnly: true,
                shellSpeed: 28f, centerDamage: 1f, autoScatterRadius: 0f)));
            CharacterActor target = Dummy(Ground(ballista, 12f), CombatTeam.Hostile);
            var sticking = Own(StuckArrowSettings.Create(lifetime: 0.6f));
            CannonShell shot = null;
            ballista.Fired += (_, shell) => { shot = shell; shell.gameObject.AddComponent<StuckArrow>().Configure(sticking); };
            Physics.SyncTransforms();
            Assert.IsTrue(ballista.FireAt(target.Body.bounds.center));
            for (int i = 0; i < 60 && shot != null && !shot.GetComponent<StuckArrow>().IsStuck; i++) yield return null;
            Assert.IsNotNull(shot);
            Assert.IsTrue(shot.GetComponent<StuckArrow>().IsStuck);
            float health = target.Health.Current;
            Assert.Less(health, target.Health.Maximum);
            Vector3 before = shot.transform.position;
            target.transform.position += Vector3.right * 2f;
            yield return null;
            Assert.AreEqual(2f, shot.transform.position.x - before.x, 0.01f);
            for (int i = 0; i < 40 && shot != null; i++) yield return null;
            Assert.IsTrue(shot == null);
            Assert.AreEqual(health, target.Health.Current);
        }

        [UnityTest]
        public IEnumerator BallistaBolt_EmbedsInWall_AndDisappearsWhenItsAnchorIsRemoved()
        {
            CannonModule ballista = MountCannon(Own(CannonSettings.Create(directHitOnly: true, shellSpeed: 28f)));
            var wall = Own(GameObject.CreatePrimitive(PrimitiveType.Cube));
            SceneManager.MoveGameObjectToScene(wall, scene);
            wall.transform.position = Ground(ballista, 12f) + Vector3.up * 1.5f;
            wall.transform.localScale = new Vector3(3f, 3f, 0.4f);
            var sticking = Own(StuckArrowSettings.Create());
            CannonShell shot = null;
            ballista.Fired += (_, shell) => { shot = shell; shell.gameObject.AddComponent<StuckArrow>().Configure(sticking); };
            Physics.SyncTransforms();
            Assert.IsTrue(ballista.FireAt(wall.transform.position));
            for (int i = 0; i < 60 && shot != null && !shot.GetComponent<StuckArrow>().IsStuck; i++) yield return null;
            Assert.IsNotNull(shot);
            Assert.IsTrue(shot.GetComponent<StuckArrow>().IsStuck);
            Assert.AreSame(wall.transform, shot.GetComponent<StuckArrow>().Anchor);
            Object.Destroy(wall);
            yield return null; yield return null;
            Assert.IsTrue(shot == null);
        }

        [UnityTest]
        public IEnumerator ImpactMotion_PushesWithoutCrossingWall_ThenReleasesMovementLock()
        {
            CannonModule ballista = MountCannon(Own(CannonSettings.Create()));
            CharacterActor target = Dummy(Ground(ballista, 12f), CombatTeam.Hostile);
            var wall = Own(GameObject.CreatePrimitive(PrimitiveType.Cube));
            SceneManager.MoveGameObjectToScene(wall, scene);
            wall.transform.position = target.transform.position + Vector3.up * 1.5f + ballista.Facing * 1.5f;
            wall.transform.localScale = new Vector3(3f, 3f, 0.3f);
            Physics.SyncTransforms();
            Vector3 origin = target.transform.position;
            var effect = ImpactMotion.On(target);
            Assert.IsTrue(effect.Apply(ballista.Facing, 3f, 0.2f, 0.6f));
            Assert.IsTrue(target.IsMovementLocked);
            for (int i = 0; i < 10; i++) yield return null;
            float travel = Vector3.Dot(target.transform.position - origin, ballista.Facing);
            Assert.Greater(travel, 0.2f);
            Assert.Less(travel, 1.5f, "The body must stop before the obstacle.");
            Assert.IsTrue(target.IsMovementLocked);
            for (int i = 0; i < 30; i++) yield return null;
            Assert.IsFalse(target.IsMovementLocked);
        }

        [UnityTest]
        public IEnumerator BallistaImpact_LocksNavAgentDuringPush_ThenRestoresItsMovement()
        {
            CannonModule ballista = MountCannon(Own(CannonSettings.Create(directHitOnly: true,
                shellSpeed: 28f, centerDamage: 1f, knockbackDistance: 2f, knockbackSeconds: 0.2f,
                immobilizeSeconds: 0.8f, autoScatterRadius: 0f)));
            CharacterActor target = Dummy(Ground(ballista, 12f), CombatTeam.Hostile);
            Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(target.transform.position,
                out UnityEngine.AI.NavMeshHit ground, 3f, UnityEngine.AI.NavMesh.AllAreas));
            target.transform.position = ground.position;
            var agent = target.gameObject.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.radius = 0.3f;
            Assert.IsTrue(agent.Warp(ground.position));
            Physics.SyncTransforms();
            Vector3 origin = target.transform.position;
            Assert.IsTrue(ballista.FireAt(target.Body.bounds.center));
            for (int i = 0; i < 60 && !target.IsMovementLocked; i++) yield return null;
            Assert.IsTrue(target.IsMovementLocked, "The physical bolt impact applies the movement effect.");
            Assert.Less(target.Health.Current, target.Health.Maximum);
            agent.SetDestination(origin + ballista.Facing * 10f);
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(0f, agent.speed);
            Assert.That(Vector3.Dot(target.transform.position - origin, ballista.Facing), Is.EqualTo(2f).Within(0.2f));
            Vector3 held = target.transform.position;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsTrue(target.IsMovementLocked);
            Assert.Less(Vector3.Distance(held, target.transform.position), 0.05f);
            for (int i = 0; i < 40; i++) yield return null;
            Assert.IsFalse(target.IsMovementLocked);
            Assert.AreEqual(target.Stats.GetValue(StatType.MoveSpeed), agent.speed);
            Assert.Greater(Vector3.Dot(target.transform.position - origin, ballista.Facing), 2.1f);
        }

        [UnityTest]
        public IEnumerator Cannon_IgnoresEnemiesBehind_InsideMinimumRange_OrBeyondMaximumRange()
        {
            CannonModule cannon = MountCannon(Own(CannonSettings.Create(autoScatterRadius: 0f)));
            CharacterActor behind = Dummy(Ground(cannon, -15f), CombatTeam.Hostile);
            CharacterActor close = Dummy(Ground(cannon, 3f), CombatTeam.Hostile);
            CharacterActor distant = Dummy(Ground(cannon, 70f), CombatTeam.Hostile);
            CharacterActor wide = Dummy(Ground(cannon, 10f, 14f), CombatTeam.Hostile); // 약 54도
            Physics.SyncTransforms();
            cannon.SetArmed(true);
            Assert.IsFalse(cannon.TryAutoFire());
            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(0, CannonShell.Active.Count);
            foreach (CharacterActor actor in new[] { behind, close, distant, wide })
                Assert.AreEqual(actor.Health.Maximum, actor.Health.Current);
            Assert.IsTrue(cannon.Reload.IsReady, "쏘지 않았으면 장전 상태 그대로다.");
        }

        [UnityTest]
        public IEnumerator Disarming_StopsAutoFire_AndRemovedCannonNeverFires()
        {
            CannonModule cannon = MountCannon(Own(CannonSettings.Create(autoScatterRadius: 0f, reloadSeconds: 0.2f)));
            CharacterActor target = Dummy(Ground(cannon, 15f), CombatTeam.Hostile);
            Physics.SyncTransforms();
            int fired = 0;
            cannon.Fired += (_, _) => fired++;
            cannon.SetArmed(true);
            cannon.SetArmed(false);
            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(0, fired, "무장을 풀면 쏘지 않는다.");

            cannon.SetManned(true);
            cannon.SetArmed(true);
            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(0, fired, "사람이 타고 있으면 자동 사격을 멈춘다.");
            cannon.SetManned(false);

            Assert.IsTrue(world.RemoveWeapon(cannon.Weapon));
            Assert.IsFalse(cannon.Armed);
            Assert.IsFalse(cannon.FireAt(target.transform.position));
            yield return null;
            Assert.AreEqual(0, fired);
            Assert.AreEqual(target.Health.Maximum, target.Health.Current);
        }

        CannonOperator Operator(CannonModule cannon, float back, float turn = 0f)
        {
            var root = Own(new GameObject("TestOperator"));
            root.SetActive(false);
            SceneManager.MoveGameObjectToScene(root, scene);
            var actor = root.AddComponent<CharacterActor>();
            actor.Configure(sandbox.Unit.Character.Definition, sandbox.Unit.Profile, CombatTeam.Allied);
            var body = root.AddComponent<CapsuleCollider>();
            body.height = 2f; body.radius = 0.4f; body.center = Vector3.up;
            var op = root.AddComponent<CannonOperator>();
            op.Configure(Own(CannonOperatorSettings.Create()), world, null, null);
            Vector3 position = cannon.transform.position - cannon.Facing * back;
            root.transform.SetPositionAndRotation(position,
                Quaternion.LookRotation(Quaternion.Euler(0f, turn, 0f) * cannon.Facing));
            root.SetActive(true);
            return op;
        }

        [Test]
        public void OperatorSettings_DefaultBindingsMatchConfirmedControls()
        {
            CannonOperatorSettings settings = Own(CannonOperatorSettings.Create());
            Assert.AreEqual("<Keyboard>/f", settings.Interact.bindings[0].path);
            Assert.AreEqual("<Keyboard>/escape", settings.Leave.bindings[0].path);
            Assert.AreEqual("<Mouse>/leftButton", settings.Fire.bindings[0].path);
            Assert.AreEqual("<Mouse>/delta", settings.Look.bindings[0].path);
        }

        [UnityTest]
        public IEnumerator Operator_MansOnlyNearbyArmedCannon_PausesAutoFire_AndLeaves()
        {
            CannonModule cannon = MountCannon(Own(CannonSettings.Create(autoScatterRadius: 0f)));
            CannonOperator far = Operator(cannon, 5f);
            CannonOperator away = Operator(cannon, 1.5f, 180f);
            CannonOperator op = Operator(cannon, 1.5f);
            Physics.SyncTransforms();

            Assert.IsFalse(op.TryMan(cannon), "전투 전(무장 전)에는 탈 수 없다.");
            cannon.SetArmed(true);
            Assert.IsFalse(far.TryMan(cannon), "멀면 탈 수 없다.");
            Assert.IsFalse(away.TryMan(cannon), "등지고 있으면 탈 수 없다.");
            yield return null;
            Assert.AreSame(cannon, op.Nearby, "정면 가까이의 대포를 탈 후보로 보여준다.");
            Assert.IsTrue(op.TryMan(cannon));
            Assert.IsTrue(cannon.IsManned);
            Assert.AreSame(cannon, op.Manned);
            Assert.IsFalse(away.TryMan(cannon), "이미 사람이 탄 대포에는 탈 수 없다.");

            // 탄 뒤에 적을 놓는다. 탈 때까지 기다리는 프레임에 자동 사격이 먼저 나가지 않게 한다.
            CharacterActor enemy = Dummy(Ground(cannon, 15f), CombatTeam.Hostile);
            Physics.SyncTransforms();
            int fired = 0;
            cannon.Fired += (_, _) => fired++;
            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(0, fired, "타고 있는 동안 자동 사격은 멈춘다.");
            Assert.AreEqual(enemy.Health.Maximum, enemy.Health.Current);

            op.Leave();
            Assert.IsFalse(cannon.IsManned);
            Assert.IsNull(op.Manned);
            for (int i = 0; i < 300 && fired == 0; i++) yield return null;
            Assert.AreEqual(1, fired, "내리면 자동 사격을 다시 한다.");
            yield return WaitForShells();
        }

        [UnityTest]
        public IEnumerator Operator_ManualFire_HitsAimPointWithoutScatter_AndRespectsReloadAndArc()
        {
            // 자동 사격 흩어짐은 2m지만 직접 쏘면 흩어지지 않는다.
            CannonModule cannon = MountCannon(Own(CannonSettings.Create()));
            CharacterActor enemy = Dummy(Ground(cannon, 18f), CombatTeam.Hostile);
            CannonOperator op = Operator(cannon, 1.5f);
            Physics.SyncTransforms();
            cannon.SetArmed(true);
            Assert.IsTrue(op.TryMan(cannon));

            Assert.IsFalse(op.FireAt(Ground(cannon, -15f)), "회전 범위 밖은 쏘지 않는다.");
            StringAssert.Contains("사거리", op.Message);
            Assert.IsFalse(op.FireAt(Ground(cannon, 3f)), "최소 사거리 안은 쏘지 않는다.");
            Assert.IsTrue(cannon.Reload.IsReady);

            Assert.IsTrue(op.FireAt(enemy.transform.position + Vector3.up));
            Assert.IsFalse(op.FireAt(enemy.transform.position), "재장전 중에는 다시 쏠 수 없다.");
            StringAssert.Contains("재장전", op.Message);
            float expected = DamageRules.Calculate(40f, enemy.Stats.GetValue(StatType.Defense), 1f);
            for (int i = 0; i < 300 && enemy.Health.Current >= enemy.Health.Maximum; i++) yield return null;
            Assert.AreEqual(enemy.Health.Maximum - expected, enemy.Health.Current, 0.01f, "겨눈 곳에 정확히 떨어진다.");
            yield return WaitForShells();
        }

        [UnityTest]
        public IEnumerator Operator_ManualFire_ReachesWideArc_AndBarrelSwivelsWithoutMovingFacing()
        {
            // 옆 약 63도: 자동 사격(±45도)은 못 쏘지만 직접 조작(±90도)은 쏜다(SIEGE-07).
            CannonModule cannon = MountCannon(Own(CannonSettings.Create(autoScatterRadius: 0f)));
            Vector3 facing = cannon.Facing;
            Vector3 muzzle = cannon.Muzzle;
            Vector3 wide = Ground(cannon, 10f, 20f);
            CharacterActor enemy = Dummy(wide, CombatTeam.Hostile);
            CannonOperator op = Operator(cannon, 1.5f);
            Physics.SyncTransforms();
            cannon.SetArmed(true);
            Assert.IsFalse(cannon.TryAutoFire(), "자동 사격 회전 범위는 넓어지지 않는다.");
            Assert.IsTrue(op.TryMan(cannon));

            // 조준만 하면 포신이 설정 속도로 따라 돌고, 설치 방향과 판정은 그대로다.
            cannon.SetSwivel(60f);
            yield return null;
            Assert.Greater(cannon.Swivel, 0f);
            Assert.Less(cannon.Swivel, 60f, "한 프레임에 다 돌지 않는다.");
            for (int i = 0; i < 60 && cannon.Swivel < 59.9f; i++) yield return null;
            Assert.AreEqual(60f, cannon.Swivel, 0.01f);
            Assert.AreEqual(0f, Vector3.Angle(facing, cannon.Facing), 0.05f, "설치 방향은 포신이 돌아도 그대로다.");
            Assert.AreEqual(60f, Vector3.SignedAngle(facing, cannon.BarrelFacing, Vector3.up), 0.05f);
            Assert.AreEqual(0f, Vector3.Distance(muzzle, cannon.AimContext.Origin), 0.01f, "판정 기준점은 포신 방향에 흔들리지 않는다.");
            cannon.SetSwivel(170f);
            Assert.IsFalse(cannon.TryAutoFire());
            for (int i = 0; i < 60; i++) yield return null;
            Assert.AreEqual(90f, cannon.Swivel, 0.01f, "회전 한계 밖으로는 돌지 않는다.");

            Assert.IsTrue(op.FireAt(enemy.transform.position + Vector3.up));
            float expectedYaw = Vector3.SignedAngle(facing, wide - cannon.transform.position, Vector3.up);
            Assert.AreEqual(expectedYaw, cannon.Swivel, 1f, "쏘는 순간 포신이 목표를 향한다.");
            float expected = DamageRules.Calculate(40f, enemy.Stats.GetValue(StatType.Defense), 1f);
            for (int i = 0; i < 300 && enemy.Health.Current >= enemy.Health.Maximum; i++) yield return null;
            Assert.AreEqual(enemy.Health.Maximum - expected, enemy.Health.Current, 0.01f, "넓은 각도에서도 겨눈 곳에 떨어진다.");
            yield return WaitForShells();

            cannon.SetArmed(false);
            Assert.AreEqual(0f, cannon.Swivel, "전투가 끝나면 포신이 설치 방향으로 돌아온다.");
            Assert.AreEqual(0f, Vector3.Angle(facing, cannon.BarrelFacing), 0.05f);
        }

        [UnityTest]
        public IEnumerator Operator_AimState_TracksReloadAndUnmannedState()
        {
            CannonModule cannon = MountCannon(Own(CannonSettings.Create(autoScatterRadius: 0f, reloadSeconds: 0.5f)));
            CannonOperator op = Operator(cannon, 1.5f);
            Physics.SyncTransforms();
            cannon.SetArmed(true);
            Assert.IsTrue(op.TryMan(cannon));
            op.RefreshAim();
            Assert.AreEqual(CannonAimState.NoTarget, op.AimState, "조준 카메라가 없으면 겨눈 곳이 없다.");

            Assert.IsTrue(op.FireAt(Ground(cannon, 20f)));
            op.RefreshAim();
            Assert.AreEqual(CannonAimState.Reloading, op.AimState);
            for (int i = 0; i < 60 && !cannon.Reload.IsReady; i++) yield return null;
            yield return null;
            Assert.AreNotEqual(CannonAimState.Reloading, op.AimState, "장전이 끝나면 재장전 표시가 풀린다.");

            // 받침이 다시 자세를 잡으면(내려앉기 등) 그 자세가 새 설치 방향이 된다.
            cannon.SetSwivel(40f, true);
            Quaternion reset = cannon.transform.rotation * Quaternion.Euler(0f, 90f, 0f);
            cannon.transform.rotation = reset;
            Assert.AreEqual(0f, cannon.Swivel);
            Assert.AreEqual(0f, Quaternion.Angle(reset, cannon.transform.rotation), 0.01f);

            op.Leave();
            Assert.AreEqual(CannonAimState.NoTarget, op.AimState);
            yield return WaitForShells();
        }

        [UnityTest]
        public IEnumerator Operator_LeavesAutomatically_WhenBattleEndsOrCannonIsDestroyed()
        {
            CannonModule cannon = MountCannon(Own(CannonSettings.Create(autoScatterRadius: 0f)));
            CannonOperator op = Operator(cannon, 1.5f);
            Physics.SyncTransforms();
            cannon.SetArmed(true);
            Assert.IsTrue(op.TryMan(cannon));
            cannon.SetArmed(false);
            yield return null;
            Assert.IsNull(op.Manned, "전투가 끝나 무장이 풀리면 내린다.");
            Assert.IsFalse(cannon.IsManned);

            cannon.SetArmed(true);
            Assert.IsTrue(op.TryMan(cannon));
            cannon.Weapon.ReceiveDamage(cannon.Weapon.Health.Current);
            Assert.IsTrue(ReferenceEquals(op.Manned, null), "대포가 부서지는 순간 내린다.");
            yield return null;
            Assert.IsTrue(ReferenceEquals(op.Manned, null));
        }

        [UnityTest]
        public IEnumerator Blast_DamagesEveryEnemyInRadius_WithDistanceFalloff()
        {
            CannonSettings settings = Own(CannonSettings.Create(autoScatterRadius: 0f));
            CannonModule cannon = MountCannon(settings);
            CharacterActor center = Dummy(Ground(cannon, 20f), CombatTeam.Hostile);
            CharacterActor edge = Dummy(Ground(cannon, 20f, 2.4f), CombatTeam.Hostile);
            Physics.SyncTransforms();
            var shell = new GameObject("ManualShell").AddComponent<CannonShell>();
            SceneManager.MoveGameObjectToScene(shell.gameObject, scene);
            Vector3 impact = center.transform.position + Vector3.up * 0.5f;
            shell.Launch(impact + Vector3.up * 5f, Vector3.down, settings, CombatTeam.Allied);
            int exploded = 0;
            shell.Exploded += (_, _) => exploded++;
            shell.Explode(impact);
            shell.Explode(impact);
            Assert.AreEqual(1, exploded, "한 번만 터진다.");
            float defense = center.Stats.GetValue(StatType.Defense);
            Assert.AreEqual(center.Health.Maximum - DamageRules.Calculate(40f, defense, 1f), center.Health.Current, 0.01f);
            float edgeDistance = Vector3.Distance(edge.Body.ClosestPoint(impact), impact);
            float edgeDamage = CannonBlast.Damage(40f, edgeDistance, 3f, 0.5f, defense, 1f);
            Assert.Greater(edgeDamage, 0f);
            Assert.AreEqual(edge.Health.Maximum - edgeDamage, edge.Health.Current, 0.01f, "가장자리일수록 덜 다친다.");
            yield return null;
        }

        // ── SIEGE-33: 무리·위협 조준, 포물선 막힘 검사, 앞지르기 ──────────

        GameObject Blocker(Vector3 center, Vector3 size, Vector3 facing)
        {
            var block = Own(GameObject.CreatePrimitive(PrimitiveType.Cube));
            block.name = "TestArcBlocker";
            SceneManager.MoveGameObjectToScene(block, scene);
            block.transform.SetPositionAndRotation(center, Quaternion.LookRotation(facing));
            block.transform.localScale = size;
            return block;
        }

        [UnityTest]
        public IEnumerator AutoFire_PrefersDenseGroupOverNearerLoneEnemy()
        {
            CannonModule cannon = MountCannon(Own(CannonSettings.Create(autoScatterRadius: 0f)));
            Dummy(Ground(cannon, 12f), CombatTeam.Hostile);
            CharacterActor middle = Dummy(Ground(cannon, 28f), CombatTeam.Hostile);
            Dummy(Ground(cannon, 28f, 1.2f), CombatTeam.Hostile);
            Dummy(Ground(cannon, 28f, -1.2f), CombatTeam.Hostile);
            Physics.SyncTransforms();
            cannon.SetArmed(true);
            Assert.IsTrue(cannon.TryAutoFire());
            Assert.AreSame(middle, cannon.LastTarget, "가까운 외톨이 대신 무리 한가운데를 쏜다.");
            yield return WaitForShells();
        }

        [UnityTest]
        public IEnumerator AutoFire_SkipsTargetBehindBlockingObstacle_AndHoldsWhenAllBlocked()
        {
            CannonModule cannon = MountCannon(Own(CannonSettings.Create(autoScatterRadius: 0f)));
            CharacterActor near = Dummy(Ground(cannon, 12f), CombatTeam.Hostile);
            CharacterActor side = Dummy(Ground(cannon, 25f, 10f), CombatTeam.Hostile);
            // 바로 앞 목표로 가는 포물선만 막는 높은 기둥.
            float top = cannon.Muzzle.y + 4f;
            GameObject pillar = Blocker(Ground(cannon, 7f) + Vector3.up * (top * 0.5f), new Vector3(2f, top, 1f), cannon.Facing);
            Physics.SyncTransforms();
            cannon.SetArmed(true);
            Assert.IsTrue(cannon.TryAutoFire(), "막히지 않은 다음 후보를 쏜다.");
            Assert.AreSame(side, cannon.LastTarget);
            Assert.AreNotSame(near, cannon.LastTarget);
            yield return WaitForShells();

            // 정면 전체를 막으면 쏘지 않고 장전 상태를 지킨다.
            pillar.transform.localScale = new Vector3(60f, top, 1f);
            Physics.SyncTransforms();
            cannon.Reload.Reset();
            Assert.IsFalse(cannon.TryAutoFire());
            Assert.IsTrue(cannon.Reload.IsReady, "막혀서 못 쏘면 장전을 쓰지 않는다.");
            Assert.AreEqual(0, CannonShell.Active.Count);
        }

        [UnityTest]
        public IEnumerator AutoFire_LeadsVelocitySource_AndFallsBackWhenLeadLeavesRange()
        {
            CannonModule cannon = MountCannon(Own(CannonSettings.Create(autoScatterRadius: 0f)));
            Vector3 right = Vector3.Cross(Vector3.up, cannon.Facing);
            CharacterActor flyer = Dummy(Ground(cannon, 20f) + Vector3.up * 6f, CombatTeam.Hostile);
            var motion = flyer.gameObject.AddComponent<TestMotionVelocitySource>();
            motion.Value = right * 4f;
            Assert.AreEqual(motion.Value, MotionVelocity.Of(flyer), "속도 창구 값을 그대로 읽는다.");
            Physics.SyncTransforms();
            CannonShell shot = null;
            cannon.Fired += (_, shell) => shot = shell;
            cannon.SetArmed(true);
            Assert.IsTrue(cannon.TryAutoFire());
            Assert.IsNotNull(shot);
            Vector3 toTarget = flyer.transform.position - cannon.Muzzle;
            float leadYaw = Vector3.SignedAngle(new Vector3(toTarget.x, 0f, toTarget.z),
                new Vector3(shot.Velocity.x, 0f, shot.Velocity.z), Vector3.up);
            Assert.Greater(leadYaw, 1f, "움직이는 쪽으로 앞질러 쏜다.");
            // 시험 목표는 실제로 움직이지 않아 앞지른 포탄이 허공을 지난다. 기다리지 않고 치운다.
            Object.Destroy(shot.gameObject);
            yield return WaitForShells();

            // 사거리 끝에서 멀어지는 목표: 앞지른 자리가 사거리 밖이면 지금 자리를 쏜다.
            flyer.transform.position = Ground(cannon, 59f);
            motion.Value = cannon.Facing * 6f;
            Physics.SyncTransforms();
            shot = null;
            cannon.Reload.Reset();
            Assert.IsTrue(cannon.TryAutoFire());
            Assert.IsTrue(CannonBallistics.TrySolve(cannon.Muzzle, flyer.transform.position, 30f, 9.81f,
                out Vector3 direct, out _));
            Assert.AreEqual(0f, Vector3.Angle(direct, shot.Velocity), 0.5f, "지금 위치로 쏜다.");
            yield return WaitForShells();
        }
    }
}
