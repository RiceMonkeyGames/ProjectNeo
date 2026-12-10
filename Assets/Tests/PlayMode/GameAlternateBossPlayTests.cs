using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Flow;
using ProjectNeo.Siege;
using ProjectNeo.Stages;
using ProjectNeo.Stats;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>
    /// CONTENT-02 Game 씬 새 보스: 소환형은 전투 중 적을 불러내고(보상 없음) 죽으면 함께 쓰러뜨린다,
    /// 돌격형은 땅 위 플레이어에게 돌진해 피해·넉백을 준다, 제압형은 성벽 위 아군을 굳히고 원 안 플레이어를 느리게 한다.
    /// 시간 값은 테스트를 빠르게 하려고 줄였다. 실제 값은 보스 에셋에 있다.
    /// </summary>
    [Category(PlayModeCategories.GameScene)]
    public class GameAlternateBossPlayTests
    {
        static int cleanup;
        GameBattleController battle;
        float capture;
        BossDefinition boss;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 30f;
            GameSession.Reset();
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null;
            battle = Object.FindAnyObjectByType<GameBattleController>();
            ConstructionWorld world = Object.FindAnyObjectByType<ConstructionWorld>();
            for (int i = 0; i < 600 && (world.IsRebuilding || world.RebuildPending); i++) yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SingleWaveEncounterFixture.UseSingleWave();
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("GameAlternateBossCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
            GameSession.Reset(); Time.captureDeltaTime = capture;
            if (boss != null) Object.Destroy(boss);
        }

        GameObject Prefab(SiegeAttackerRole role) => battle.Settings.Enemies
            .First(group => group.unitPrefab != null && group.unitPrefab.GetComponent<SiegeAttacker>().Role == role).unitPrefab;

        EnemyDefinition Definition(GameObject prefab)
        {
            EnemyDefinition found = battle.Settings.EnemyCatalog != null ? battle.Settings.EnemyCatalog.FindByPrefab(prefab) : null;
            Assert.IsNotNull(found, "전투 설정의 적 종류 목록에 " + prefab.name + "이 있어야 한다.");
            return found;
        }

        void UseBossOnly()
        {
            Vector2 cell = battle.Settings.SpawnCell;
            var plan = new EncounterPlan(new[] { new EncounterWave(0f, new[] { EncounterGroup.ForBoss(boss, cell) }) });
            GameBattleController.EncounterSourceOverride = (settings, stage) => plan;
            Assert.IsTrue(battle.RebuildEncounter());
        }

        static CharacterActor Player() => Object.FindAnyObjectByType<PlayerInputController>().GetComponent<CharacterActor>();

        static void Teleport(CharacterActor actor, Vector3 position)
        {
            var motor = actor.GetComponent<CharacterController>();
            if (motor != null) motor.enabled = false;
            actor.transform.position = position;
            Physics.SyncTransforms();
            if (motor != null) motor.enabled = true;
        }

        // 성 구조물 위의 NavMesh 자리 중 성벽 위로 보이는 첫 자리.
        static Vector3 WallTopSpot()
        {
            foreach (PlacedStructure piece in Object.FindObjectsByType<PlacedStructure>())
                foreach (Collider body in piece.Bodies)
                {
                    if (body == null || !body.enabled) continue;
                    Vector3 top = new Vector3(body.bounds.center.x, body.bounds.max.y, body.bounds.center.z);
                    if (NavMesh.SamplePosition(top, out NavMeshHit hit, 1f, NavMesh.AllAreas) && BossFooting.IsOnWallTop(hit.position))
                        return hit.position;
                }
            Assert.Fail("성벽 위 NavMesh 자리를 찾지 못했다.");
            return Vector3.zero;
        }

        static void Kill(CharacterActor actor) => actor.ReceiveDamage(actor.Health.Current + actor.Health.Maximum);

        [UnityTest]
        public IEnumerator 소환형은_전투_중_적을_불러내고_보상은_없으며_죽으면_불러낸_적도_쓰러진다()
        {
            EnemyDefinition ladder = Definition(Prefab(SiegeAttackerRole.Ladder));
            boss = BossDefinition.Create("boss_test_shaman", "Test Shaman", BossRole.Summoner, ladder, 1.5f, 550f, 21f, 5f, rewardGold: 60)
                .WithSummon(ladder, 0.5f, 0.2f, 3, 4f, 4);
            UseBossOnly();
            Assert.IsTrue(battle.TryStartBattle());
            yield return null;
            var summoner = battle.Bosses[0].GetComponent<BossSummoner>();
            Assert.IsNotNull(summoner, "소환형 보스는 소환 부품을 받는다.");

            for (int i = 0; i < 60 && summoner.CastCount == 0; i++) yield return null;
            Assert.AreEqual(1, summoner.CastCount);
            Assert.AreEqual(3, summoner.Summons.Count, "한 번에 3마리");
            Assert.AreEqual(4, battle.Enemies.Count);
            Assert.IsTrue(summoner.Summons.All(unit => unit.gameObject.activeSelf), "불러낸 적은 바로 전장에 나온다.");
            Assert.AreEqual(4, battle.EnemiesOnField);

            for (int i = 0; i < 60 && summoner.CastCount < 2; i++) yield return null;
            Assert.AreEqual(4, summoner.Summons.Count, "동시에 살아 있는 소환은 최대 4마리");

            Kill(summoner.Summons[0].Actor);
            Kill(battle.Bosses[0].Actor);
            yield return null;
            Assert.IsTrue(summoner.Summons.All(unit => unit.Actor.Health.IsDead), "왕이 죽으면 불러낸 적도 쓰러진다.");
            for (int i = 0; i < 10 && GameSession.Flow.Phase == GamePhase.Battle; i++) yield return null;
            Assert.AreEqual(GamePhase.Reward, GameSession.Flow.Phase);
            var result = battle.RunLink.State.LastBattleResult;
            Assert.AreEqual(1, result.EnemiesKilled.Values.Sum(), "처치로 세는 적은 보스뿐(소환된 적은 보상·점수 없음)");
            Assert.AreEqual(1, result.BossesKilled.Count);
        }

        [UnityTest]
        public IEnumerator 돌격형은_예고_뒤_땅_위_플레이어에게_돌진해_피해와_넉백을_준다()
        {
            EnemyDefinition ladder = Definition(Prefab(SiegeAttackerRole.Ladder));
            boss = BossDefinition.Create("boss_test_troll", "Test Troll", BossRole.Charger, ladder, 1.5f, 500f, 26f, 5f, rewardGold: 40)
                .WithCharge(6f, 12f, 0.3f, 14f, 12f, 1.5f, 3f, 0.25f, 0.8f, 10f);
            UseBossOnly();
            Assert.IsTrue(battle.TryStartBattle());
            yield return null;
            BossUnit unit = battle.Bosses[0];
            var charger = unit.GetComponent<BossCharger>();
            Assert.IsNotNull(charger, "돌격형 보스는 돌격 부품을 받는다.");

            // 보스 앞 8m 땅 위로 플레이어를 옮긴다.
            CharacterActor player = Player();
            Vector3 toward = unit.transform.forward;
            Assert.IsTrue(NavMesh.SamplePosition(unit.transform.position + toward * 8f, out NavMeshHit spot, 3f, NavMesh.AllAreas));
            Teleport(player, spot.position);
            float healthBefore = player.Health.Current;

            for (int i = 0; i < 60 && charger.ChargeCount == 0; i++) yield return null;
            var agent = unit.GetComponent<NavMeshAgent>();
            Vector3 flat = player.transform.position - unit.transform.position; flat.y = 0f;
            Assert.AreEqual(1, charger.ChargeCount, "거리 안 땅 위 플레이어를 보고 돌격을 시작한다. distance=" + flat.magnitude
                + " bossWallTop=" + BossFooting.StructureHeightBelow(unit.transform.position) + " playerWallTop=" + BossFooting.StructureHeightBelow(player.transform.position)
                + " agentOnMesh=" + (agent != null && agent.isOnNavMesh) + " blocked=" + (agent != null && agent.isOnNavMesh && agent.Raycast(player.transform.position, out _))
                + " ladder=" + unit.Actor.IsOnLadder + " mid=" + unit.GetComponent<SiegeAttacker>().IsMidAction + " active=" + CharacterActor.ActiveActors.Contains(player));
            Assert.IsTrue(charger.IsWindingUp, "먼저 웅크려 예고한다.");
            Assert.IsTrue(unit.Actor.IsMovementLocked, "예고 동안 제자리에 선다.");
            Vector3 before = player.transform.position;

            for (int i = 0; i < 90 && charger.HitCount == 0; i++) yield return null;
            Assert.AreEqual(1, charger.HitCount, "돌진이 플레이어에게 닿는다.");
            Assert.Less(player.Health.Current, healthBefore, "돌진 피해");
            for (int i = 0; i < 30 && charger.IsCharging; i++) yield return null;
            Assert.IsFalse(charger.IsCharging, "부딪힌 뒤 거리를 다 가거나 막히면 멈춘다.");
            Assert.Greater(charger.CooldownRemaining, 0f, "다음 돌진까지 쿨다운");
            Assert.Greater((player.transform.position - before).magnitude, 1f, "플레이어가 밀려난다.");
        }

        [UnityTest]
        public IEnumerator 제압형은_성벽_위_아군을_굳히고_원_안_플레이어는_느려진다()
        {
            EnemyDefinition archer = Definition(Prefab(SiegeAttackerRole.Archer));
            // 거리를 넓혀 시작 위치에서도 성벽 위 아군을 찾게 한다.
            boss = BossDefinition.Create("boss_test_medusa", "Test Medusa", BossRole.Controller, archer, 1.4f, 550f, 24f, 3f, rewardGold: 80)
                .WithFreeze(500f, 4f, 0.5f, 2.5f, 14f, 0.5f);
            UseBossOnly();
            Assert.IsTrue(battle.TryStartBattle());
            // 시작 배치에는 성벽 위 병사가 없을 수 있다. 병사 둘을 성벽 위 한 자리로 옮긴다.
            Vector3 wallTop = WallTopSpot();
            CharacterActor[] soldiers = CharacterActor.ActiveActors
                .Where(actor => actor.Team == CombatTeam.Allied && actor.GetComponent<PlayerInputController>() == null
                    && actor.GetComponent<NavMeshAgent>() != null && actor.Health != null && !actor.Health.IsDead)
                .Take(2).ToArray();
            Assert.AreEqual(2, soldiers.Length, "Game 씬에는 아군 병사가 있다.");
            foreach (CharacterActor soldier in soldiers) soldier.GetComponent<NavMeshAgent>().Warp(wallTop);
            yield return null;
            var caster = battle.Bosses[0].GetComponent<BossFreezeCaster>();
            Assert.IsNotNull(caster, "제압형 보스는 제압 부품을 받는다.");

            for (int i = 0; i < 60 && !caster.IsTelling; i++) yield return null;
            Assert.IsTrue(caster.IsTelling, "성벽 위 아군 무리에 원을 그려 예고한다.");
            CharacterActor player = Player();
            float speed = player.Stats.GetValue(StatType.MoveSpeed);
            Teleport(player, caster.TellCenter + Vector3.up * 0.1f);

            for (int i = 0; i < 30 && caster.CastCount == 0; i++) yield return null;
            Assert.AreEqual(1, caster.CastCount);
            Assert.Greater(caster.LastFrozenCount, 0, "원 안의 병사·영웅이 굳는다. center=" + caster.TellCenter + " nearAllies="
                + CharacterActor.ActiveActors.Count(actor => actor.Team == CombatTeam.Allied && actor.GetComponent<PlayerInputController>() == null
                    && (actor.transform.position - caster.TellCenter).magnitude < 6f));
            Assert.IsTrue(CharacterActor.ActiveActors.Any(actor => actor.Team == CombatTeam.Allied && actor.IsStaggered),
                "굳은 아군은 경직 상태다.");
            Assert.IsTrue(caster.LastSlowedPlayer, "원 안의 플레이어는 굳지 않고 느려진다.");
            Assert.IsFalse(player.IsStaggered);
            Assert.AreEqual(speed * 0.5f, player.Stats.GetValue(StatType.MoveSpeed), 0.01f);

            for (int i = 0; i < 90; i++) yield return null;
            Assert.AreEqual(speed, player.Stats.GetValue(StatType.MoveSpeed), 0.01f, "2.5초 뒤 감속이 풀린다.");
        }
    }
}
