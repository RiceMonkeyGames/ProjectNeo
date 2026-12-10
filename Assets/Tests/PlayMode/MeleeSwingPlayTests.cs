using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Economy;
using ProjectNeo.Stats;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>방향 근접 공격의 판정: 모양 안의 적 모두, 찌르기 길이, 벽 튕김(COMBAT-23).</summary>
    [Category(PlayModeCategories.Fast)]
    public class MeleeSwingPlayTests
    {
        static readonly Vector3 Origin = new Vector3(3000f, 0f, 3000f);
        readonly List<Object> created = new List<Object>();
        CombatProfile body;
        SoldierDefinition enemy;
        CharacterActor player;
        PlayerMeleeSettings settings;
        float capture;

        [SetUp]
        public void SetUp()
        {
            capture = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 30f;
            body = Track(CombatProfile.Create(0.1f, 55f));
            enemy = Track(SoldierDefinition.Create("swing_target", new Cost(0), new StatValue(StatType.MaxHealth, 100f)));
            settings = Track(PlayerMeleeSettings.Create(Track(MeleeSwingProfile.Create()), readySeconds: 0f, bounceRecoilSeconds: 0.5f));
            var hero = Track(HeroDefinition.Create("swing_hero", true, 3,
                new StatValue(StatType.MaxHealth, 100f), new StatValue(StatType.Attack, 10f),
                new StatValue(StatType.AttackSpeed, 2f), new StatValue(StatType.AttackRange, 2f)));
            player = Actor(Origin, actor => actor.Configure(hero, body));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object obj in created) if (obj != null) Object.Destroy(obj);
            created.Clear();
            Time.captureDeltaTime = capture;
        }

        T Track<T>(T obj) where T : Object
        {
            created.Add(obj);
            return obj;
        }

        CharacterActor Actor(Vector3 position, System.Action<CharacterActor> configure)
        {
            var root = Track(new GameObject("MeleeSwingTestActor"));
            root.SetActive(false);
            root.transform.position = position;
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = 2f;
            capsule.radius = 0.4f;
            capsule.center = Vector3.up;
            var actor = root.AddComponent<CharacterActor>();
            configure(actor);
            root.SetActive(true);
            return actor;
        }

        CharacterActor Enemy(float yaw, float distance) =>
            Actor(Origin + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * distance, a => a.Configure(enemy, body, CombatTeam.Hostile));

        IEnumerator Swing(MeleeDirection direction)
        {
            Physics.SyncTransforms();
            Assert.IsTrue(player.TrySwing(settings.BuildSwing(direction, null, 1f, Vector3.zero)));
            float deadline = Time.time + 1f;
            while (player.IsAttacking && Time.time < deadline) yield return null;
        }

        static bool Damaged(CharacterActor actor) => actor.Health.Current < actor.Health.Maximum;

        [UnityTest]
        public IEnumerator SideSwing_HitsEveryEnemyInItsArc()
        {
            CharacterActor left = Enemy(-45f, 1.8f), right = Enemy(45f, 1.8f), behind = Enemy(180f, 1.5f);
            yield return Swing(MeleeDirection.Left);

            Assert.IsTrue(Damaged(left) && Damaged(right), "넓은 옆 휘두르기는 양쪽 적을 모두 맞힌다.");
            Assert.IsFalse(Damaged(behind));
        }

        [UnityTest]
        public IEnumerator Thrust_IsNarrowButLonger()
        {
            CharacterActor aside = Enemy(40f, 1.8f), far = Enemy(0f, 2.4f + 0.4f);
            yield return Swing(MeleeDirection.Thrust);

            Assert.IsFalse(Damaged(aside), "찌르기는 좁아서 옆 적은 맞지 않는다.");
            Assert.IsTrue(Damaged(far), "찌르기는 사거리의 1.3배까지 닿는다.");
            float thrustDamage = far.Health.Maximum - far.Health.Current;

            CharacterActor near = Enemy(0f, 1.5f);
            yield return new WaitForSeconds(0.6f);
            yield return Swing(MeleeDirection.Overhead);
            Assert.That(near.Health.Maximum - near.Health.Current, Is.GreaterThan(thrustDamage), "내려찍기(휘두르기 값)가 찌르기보다 세다.");
        }

        [UnityTest]
        public IEnumerator SwingIntoWallOnStartingSide_BouncesWithoutDamage()
        {
            // 플레이어 오른쪽 가까이 선 벽. 오른쪽 휘두르기는 여기서 시작하므로 튕긴다.
            var wall = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            wall.transform.position = Origin + new Vector3(1.0f, 1.5f, 0.5f);
            wall.transform.localScale = new Vector3(0.3f, 3f, 2.5f);
            CharacterActor front = Enemy(0f, 1.6f);
            bool bounced = false;
            player.SwingBounced += () => bounced = true;

            yield return Swing(MeleeDirection.Right);
            Assert.IsTrue(bounced);
            Assert.IsTrue(player.IsRecoiling);
            Assert.IsFalse(Damaged(front), "튕긴 휘두르기는 피해가 없다.");
            Assert.IsFalse(player.TrySwing(settings.BuildSwing(MeleeDirection.Thrust, null, 1f, Vector3.zero)), "움찔하는 동안 다시 치지 못한다.");

            yield return new WaitForSeconds(0.6f);
            bounced = false;
            yield return Swing(MeleeDirection.Left);
            Assert.IsFalse(bounced, "반대쪽에서 시작하는 휘두르기는 앞의 적에 먼저 닿는다.");
            Assert.IsTrue(Damaged(front));
        }

        [UnityTest]
        public IEnumerator EnemyInFrontOfWall_IsHitBeforeTheWall()
        {
            var wall = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            wall.transform.position = Origin + new Vector3(0f, 1.5f, 2.2f);
            wall.transform.localScale = new Vector3(3f, 3f, 0.3f);
            CharacterActor front = Enemy(0f, 1.2f);
            bool bounced = false;
            player.SwingBounced += () => bounced = true;

            yield return Swing(MeleeDirection.Thrust);
            Assert.IsFalse(bounced);
            Assert.IsTrue(Damaged(front));
        }
    }
}
