using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Core;
using ProjectNeo.Economy;
using ProjectNeo.Flow;
using ProjectNeo.Siege;
using ProjectNeo.Stages;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>
    /// COMBAT-24 Game 씬 보스 방향 전투: 플레이어 방패의 마우스 방향, 보스의 준비 자세 뒤 방향 공격,
    /// 보스가 플레이어의 준비 방향을 읽어 막기와 페인트. 시간 값은 테스트를 빠르게 하려고 줄였다.
    /// </summary>
    [Category(PlayModeCategories.GameScene)]
    public class GameBossDuelPlayTests
    {
        sealed class FixedRandom : IRandomSource
        {
            readonly int integer; readonly float fraction;
            public FixedRandom(int integer, float fraction) { this.integer = integer; this.fraction = fraction; }
            public int NextInt(int maxExclusive) => integer % maxExclusive;
            public float NextFloat() => fraction;
        }

        static int cleanup;
        GameBattleController battle;
        CharacterActor player;
        PlayerGuard guard;
        ItemDefinition shield;
        BossDefinition boss;
        IRandomSource savedRandom;
        float capture;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 30f;
            savedRandom = BossDuelStance.Random;
            GameSession.Reset();
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null;
            battle = Object.FindAnyObjectByType<GameBattleController>();
            player = Object.FindAnyObjectByType<PlayerInputController>().GetComponent<CharacterActor>();
            guard = battle.Guard;
            shield = ItemDefinition.CreateEquipment("duel_test_shield", EquipmentSlot.Offhand, new Cost(1));
            ConstructionWorld world = Object.FindAnyObjectByType<ConstructionWorld>();
            for (int i = 0; i < 600 && (world.IsRebuilding || world.RebuildPending); i++) yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SingleWaveEncounterFixture.UseSingleWave();
            BossDuelStance.Random = savedRandom;
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("GameBossDuelCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
            Object.Destroy(shield);
            if (boss != null) Object.Destroy(boss);
            GameSession.Reset(); Time.captureDeltaTime = capture;
        }

        EnemyDefinition Ladder()
        {
            GameObject prefab = battle.Settings.Enemies.First(group => group.unitPrefab != null
                && group.unitPrefab.GetComponent<SiegeAttacker>().Role == SiegeAttackerRole.Ladder).unitPrefab;
            return battle.Settings.EnemyCatalog.FindByPrefab(prefab);
        }

        // 방향 전투를 켠 결투형 보스 한 마리만 나오는 전투를 시작하고, 보스를 멈춰 플레이어 바로 앞에 세운다.
        IEnumerator StartDuel(float readySeconds, float readSeconds, float guardChance)
        {
            boss = BossDefinition.Create("boss_test_duel", "Test Duelist", BossRole.Duelist, Ladder(), 1.4f, 5000f, 28f, 0f)
                .WithDirectionalCombat(true, readySeconds, readSeconds, guardChance, 0.8f);
            Vector2 cell = battle.Settings.SpawnCell;
            var plan = new EncounterPlan(new[] { new EncounterWave(0f, new[] { EncounterGroup.ForBoss(boss, cell) }) });
            GameBattleController.EncounterSourceOverride = (settings, stage) => plan;
            Assert.IsTrue(battle.RebuildEncounter());
            Assert.IsTrue(battle.TryStartBattle());
            yield return null; yield return null;
            guard.enabled = false;
            battle.Melee.enabled = false;
            var inventory = new Inventory();
            Assert.IsTrue(player.Character.TryEquip(inventory.Add(shield), inventory));

            CharacterActor actor = BossActor();
            foreach (MonoBehaviour brain in actor.GetComponents<MonoBehaviour>())
                if (brain is UnitCombatAI || brain is SiegeAttacker) brain.enabled = false;
            var agent = actor.GetComponent<NavMeshAgent>();
            if (agent != null) agent.enabled = false;
            Vector3 forward = player.transform.forward; forward.y = 0f; forward.Normalize();
            actor.transform.SetPositionAndRotation(player.transform.position + forward * 1.6f, Quaternion.LookRotation(-forward));
            Physics.SyncTransforms();
            yield return null;
        }

        CharacterActor BossActor() => battle.Bosses[0].Actor;
        BossDuelStance Stance() => battle.Bosses[0].GetComponent<BossDuelStance>();

        float HitPlayer(CharacterActor attacker)
        {
            float before = player.Health.Current;
            player.ReceiveDamage(10f, attacker, melee: true);
            return before - player.Health.Current;
        }

        IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        [UnityTest]
        public IEnumerator 방패를_드는_동안_마우스로_막는_방향을_바꾸고_호가_따라_돈다()
        {
            yield return StartDuel(0.3f, 0.2f, 0f);
            guard.Tick(0.01f, false, false, new Vector2(0f, 30f));
            guard.Tick(0.01f, true, true, Vector2.zero);
            Assert.IsTrue(guard.IsGuarding);
            Assert.AreEqual(MeleeDirection.Overhead, guard.GuardDirection, "드는 순간 직전 움직임(위)으로 정한다.");
            guard.Tick(0.01f, false, true, new Vector2(-30f, 0f));
            Assert.AreEqual(MeleeDirection.Left, guard.GuardDirection);
            guard.Tick(0.01f, false, true, new Vector2(0f, -60f));
            Assert.AreEqual(MeleeDirection.Thrust, guard.GuardDirection);
            guard.Tick(0.01f, false, true, new Vector2(1f, 0f));
            Assert.AreEqual(MeleeDirection.Thrust, guard.GuardDirection, "문턱보다 작은 움직임은 방향을 바꾸지 않는다.");

            var hud = Object.FindAnyObjectByType<ProjectNeo.UI.PlayerGuardHud>();
            Assert.IsNotNull(hud);
            yield return null;
            guard.Tick(0.01f, false, true, Vector2.zero);
            yield return null;
            Assert.AreEqual(180f, hud.Arc.rectTransform.localEulerAngles.z, 0.5f, "찌르기를 막으면 호가 아래로 간다.");
        }

        [UnityTest]
        public IEnumerator 보스는_준비_자세를_보인_뒤에만_치고_막는_방향이_맞아야_막힌다()
        {
            BossDuelStance.Random = new FixedRandom((int)MeleeDirection.Right, 0.99f);
            yield return StartDuel(0.3f, 0.2f, 0f);
            CharacterActor actor = BossActor();
            BossDuelStance stance = Stance();
            Assert.IsNotNull(stance, "방향 전투를 켠 보스는 방향 전투 부품을 받는다.");

            Assert.IsFalse(actor.TryAttack(player), "처음에는 준비 자세만 보인다.");
            Assert.IsTrue(stance.IsReadying);
            Assert.AreEqual(MeleeDirection.Right, stance.ReadyDirection);
            Assert.IsFalse(actor.IsAttacking);
            for (int i = 0; i < 60 && stance.ReadyElapsed < 0.3f; i++)
            {
                Assert.IsFalse(actor.TryAttack(player), "준비 시간 동안은 치지 않는다.");
                yield return null;
            }
            Assert.IsTrue(actor.TryAttack(player));
            Assert.IsFalse(stance.IsReadying);
            Assert.AreEqual(MeleeDirection.Right, actor.DirectedAttack);

            guard.Tick(0.5f, true, true, Vector2.zero);
            guard.SetGuardDirection(MeleeDirection.Right);
            Assert.AreEqual(10f, HitPlayer(actor), 0.01f, "보스의 오른쪽 공격은 플레이어 왼쪽으로 들어오므로 오른쪽 막기는 뚫린다.");
            guard.SetGuardDirection(MeleeDirection.Left);
            Assert.AreEqual(3f, HitPlayer(actor), 0.01f, "맞는 방향이면 방패 감소(-70%)가 그대로 든다.");

            for (int i = 0; i < 60 && actor.IsAttacking; i++) yield return null;
            Assert.IsNull(actor.DirectedAttack, "판정이 끝나면 공격 방향은 비워진다.");
        }

        [UnityTest]
        public IEnumerator 보스는_플레이어의_준비_방향을_읽어_막고_페인트에는_뚫린다()
        {
            BossDuelStance.Random = new FixedRandom(0, 0f);
            yield return StartDuel(0.3f, 0.2f, 1f);
            CharacterActor actor = BossActor();
            BossDuelStance stance = Stance();
            // 성의 다른 아군도 보스를 치므로 플레이어가 준 피해만 센다.
            float fromPlayer = 0f, lastHealth = actor.Health.Current, change = 0f;
            actor.Health.Changed += () => { change = lastHealth - actor.Health.Current; lastHealth = actor.Health.Current; };
            actor.HitReceivedFrom += attacker => { if (attacker == player) fromPlayer += change; };

            // 오른쪽으로 준비하고 읽는 시간이 지나면 보스가 그 공격이 들어올 쪽(보스의 왼쪽)을 막는다.
            player.ReadiedSwing = MeleeDirection.Right;
            yield return Wait(0.3f);
            Assert.IsTrue(stance.IsGuarding);
            Assert.AreEqual(MeleeDirection.Left, stance.GuardSide);
            player.ReadiedSwing = null;
            Assert.IsTrue(StartSwing(MeleeDirection.Right), "플레이어가 보스를 향해 휘두를 수 있어야 한다.");
            for (int i = 0; i < 60 && player.IsAttacking; i++) yield return null;
            float blocked = fromPlayer;
            Assert.AreEqual(1, stance.BlockedHits);

            // 다음 공격도 오른쪽으로 들고 기다리다가, 준비를 거두고 다른 방향으로 바로 치면(읽기 전) 앞의 막기로는 막지 못한다.
            player.ReadiedSwing = MeleeDirection.Right;
            for (int i = 0; i < 120 && player.CooldownRemaining > 0f; i++) yield return null;
            player.ReadiedSwing = MeleeDirection.Overhead;
            yield return null;
            player.ReadiedSwing = null;
            Assert.IsTrue(stance.IsGuarding, "읽기 전에는 앞의 막기가 그대로다.");
            Assert.AreEqual(MeleeDirection.Left, stance.GuardSide);
            fromPlayer = 0f;
            Assert.IsTrue(StartSwing(MeleeDirection.Left));
            for (int i = 0; i < 60 && player.IsAttacking; i++) yield return null;
            float full = fromPlayer;
            Assert.AreEqual(1, stance.BlockedHits, "페인트한 공격은 막히지 않는다.");
            Assert.Greater(full, 0f);
            Assert.AreEqual(full * 0.2f, blocked, full * 0.05f, "막은 공격은 -80%");
        }

        // 보스 쪽으로 같은 세기의 방향 공격을 시작한다(판정은 선딜레이 뒤).
        bool StartSwing(MeleeDirection direction) =>
            player.TrySwing(new MeleeSwing(direction, 0, 1f, 1f, 90f, 1.5f, 6f, 0f, Vector3.zero));
    }
}
