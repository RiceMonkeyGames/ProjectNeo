using System.Collections;
using NUnit.Framework;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Economy;
using ProjectNeo.Flow;
using ProjectNeo.Squads;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>Game 씬의 플레이어 방패 방어와 명령 뒤 선택 해제(COMBAT-21).</summary>
    [Category(PlayModeCategories.GameScene)]
    public class GamePlayerGuardPlayTests
    {
        static int cleanup;
        GameBattleController battle;
        CharacterActor player;
        PlayerGuard guard;
        CharacterActor attacker;
        ItemDefinition shield;
        SoldierDefinition soldier;
        CombatProfile profile;
        float capture;
        bool sceneLoaded;
        bool sceneDirty;

        [UnityOneTimeSetUp]
        public IEnumerator OneTimeSetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 30f;
            shield = ItemDefinition.CreateEquipment("test_shield", EquipmentSlot.Offhand, new Cost(1));
            yield return LoadFreshGame();
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 30f;
            if (!sceneLoaded || sceneDirty)
                yield return LoadFreshGame();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (attacker != null) { Object.Destroy(attacker.gameObject); attacker = null; }
            if (soldier != null) { Object.Destroy(soldier); soldier = null; }
            if (profile != null) { Object.Destroy(profile); profile = null; }
            if (sceneLoaded && !sceneDirty && player != null && guard != null)
            {
                if (player.Character.BowInHand && GameSession.Flow.Phase == GamePhase.Battle)
                    battle.Bow.TrySwap();
                ItemInstance worn = player.Character.EquippedIn(EquipmentSlot.Offhand);
                if (worn != null) player.Character.TryUnequip(worn, new Inventory());
                guard.enabled = false;
                guard.Tick(2f, false, false);
                player.Health.Heal(player.Health.Maximum);
                var input = Object.FindAnyObjectByType<SquadCommandInput>();
                if (input != null && input.Center != null) input.Center.Commander.ClearSelection();
            }
            yield return null;
        }

        [UnityOneTimeTearDown]
        public IEnumerator OneTimeTearDown()
        {
            yield return UnloadAllScenes();
            if (shield != null) { Object.Destroy(shield); shield = null; }
            if (soldier != null) { Object.Destroy(soldier); soldier = null; }
            if (profile != null) { Object.Destroy(profile); profile = null; }
            GameSession.Reset(); Time.captureDeltaTime = capture;
        }

        IEnumerator LoadFreshGame()
        {
            if (sceneLoaded) yield return UnloadAllScenes();
            GameSession.Reset();
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null; yield return null;
            battle = Object.FindAnyObjectByType<GameBattleController>();
            player = Object.FindAnyObjectByType<PlayerInputController>().GetComponent<CharacterActor>();
            guard = battle.Guard;
            sceneLoaded = true;
            sceneDirty = false;
        }

        static IEnumerator UnloadAllScenes()
        {
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("GamePlayerGuardCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
        }

        IEnumerator EnsurePreparation()
        {
            if (GameSession.Flow.Phase != GamePhase.Preparation)
                yield return LoadFreshGame();
        }

        IEnumerator StartBattle()
        {
            if (GameSession.Flow.Phase == GamePhase.Preparation)
            {
                for (int i = 0; i < 300 && !battle.CanStart; i++) yield return null;
                Assert.IsTrue(battle.TryStartBattle());
                yield return null; yield return null;
            }
            else if (GameSession.Flow.Phase != GamePhase.Battle)
            {
                yield return LoadFreshGame();
                for (int i = 0; i < 300 && !battle.CanStart; i++) yield return null;
                Assert.IsTrue(battle.TryStartBattle());
                yield return null; yield return null;
            }
            battle.GetComponent<PlayerGuard>().enabled = false;
            var input = Object.FindAnyObjectByType<SquadCommandInput>();
            input.Center.Commander.ClearSelection();
        }

        void Equip()
        {
            var inventory = new Inventory();
            ItemInstance item = inventory.Add(shield);
            Assert.IsTrue(player.Character.TryEquip(item, inventory));
        }

        // 플레이어 둘레의 정한 각도에 멈춰 있는 적을 둔다.
        void PlaceAttacker(float angle, float stagger)
        {
            soldier = SoldierDefinition.Create("guard_test", new Cost(1), new ProjectNeo.Stats.StatValue(ProjectNeo.Stats.StatType.MaxHealth, 1000f),
                new ProjectNeo.Stats.StatValue(ProjectNeo.Stats.StatType.AttackSpeed, 1f));
            profile = CombatProfile.Create(staggerPower: stagger);
            var body = new GameObject("GuardTestAttacker");
            body.SetActive(false);
            attacker = body.AddComponent<CharacterActor>();
            attacker.Configure(soldier, profile, CombatTeam.Hostile);
            body.transform.position = player.transform.position
                + Quaternion.Euler(0f, angle, 0f) * player.transform.forward * 2f;
        }

        float Hit()
        {
            float before = player.Health.Current;
            player.ReceiveDamage(10f, attacker);
            return before - player.Health.Current;
        }

        [UnityTest, Order(1)]
        public IEnumerator Guard_NeedsShieldAndMeleeWeapon()
        {
            Assert.IsNotNull(guard, "RunStart에 방어 수치가 연결돼 있어야 한다.");
            yield return StartBattle();
            ItemInstance worn = player.Character.EquippedIn(EquipmentSlot.Offhand);
            if (worn == null)
            {
                guard.Tick(0.01f, true, true);
                Assert.IsFalse(guard.IsGuarding);
            }
            Equip();
            guard.Tick(0.01f, true, true);
            Assert.IsTrue(guard.IsGuarding);
            Assert.IsTrue(battle.Bow.TrySwap());
            Assert.IsFalse(guard.IsGuarding, "활을 들면 막지 못한다.");
            guard.Tick(0.01f, true, true);
            Assert.IsTrue(battle.Bow.TrySwap());
            guard.Tick(0.01f, false, true);
            Assert.IsFalse(guard.IsGuarding, "활을 든 채 누른 우클릭은 남지 않는다.");
            guard.Tick(0.01f, true, true);
            Assert.IsTrue(guard.IsGuarding);
        }

        [UnityTest, Order(1)]
        public IEnumerator Guard_ReducesFrontDamageOnly()
        {
            yield return StartBattle();
            Equip();
            PlaceAttacker(0f, 25f);
            guard.Tick(0.01f, true, true);
            Assert.AreEqual(3f, Hit(), 0.01f);
            Assert.IsTrue(guard.IsGuarding, "기본 근접 공격에는 깨지지 않는다.");
            attacker.transform.position = player.transform.position - player.transform.forward * 2f;
            Assert.AreEqual(10f, Hit(), 0.01f);
        }

        [UnityTest, Order(1)]
        public IEnumerator Guard_BreaksByStrongHit_ThenRecovers()
        {
            yield return StartBattle();
            Equip();
            PlaceAttacker(0f, 30f);
            guard.Tick(0.01f, true, true);
            Assert.AreEqual(3f, Hit(), 0.01f, "깨뜨린 공격까지는 막는다.");
            Assert.IsTrue(guard.IsBroken);
            Assert.AreEqual(10f, Hit(), 0.01f);
            guard.Tick(1.01f, false, true);
            Assert.IsTrue(guard.IsGuarding);
        }

        [UnityTest, Order(1)]
        public IEnumerator Guard_BossStaggerOverride_BreaksWhereTheProfileDoesNot()
        {
            yield return StartBattle();
            Equip();
            PlaceAttacker(0f, 10f);
            guard.Tick(0.01f, true, true);
            Hit();
            Assert.IsFalse(guard.IsBroken);
            var boss = ProjectNeo.Stages.BossDefinition.Create("guard_boss", "보스", ProjectNeo.Stages.BossRole.Siege, null, 1f, 0f, 0f, 0f)
                .WithStaggerPower(30f);
            attacker.gameObject.AddComponent<ProjectNeo.Siege.BossUnit>().Setup(boss, null, null);
            Hit();
            Assert.IsTrue(guard.IsBroken);
            Object.Destroy(boss);
        }

        float MeleeHit()
        {
            float before = player.Health.Current;
            player.ReceiveDamage(10f, attacker, melee: true);
            return before - player.Health.Current;
        }

        [UnityTest, Order(1)]
        public IEnumerator Parry_MeleeHitRightAfterRaising_TakesNoDamage_AndStaggersTheAttacker()
        {
            yield return StartBattle();
            Equip();
            PlaceAttacker(0f, 10f);
            attacker.gameObject.AddComponent<CapsuleCollider>();
            attacker.gameObject.SetActive(true);
            yield return null;
            Assert.IsTrue(attacker.TryAttack());
            int parriesBefore = guard.ParryCount;
            guard.Tick(0.01f, true, true);
            Assert.AreEqual(0f, MeleeHit(), 0.01f, "패리한 공격은 피해가 없다.");
            Assert.AreEqual(parriesBefore + 1, guard.ParryCount);
            Assert.IsTrue(attacker.IsStaggered);
            Assert.IsFalse(attacker.IsAttacking, "하던 공격은 취소된다.");
            Assert.IsTrue(guard.IsGuarding);
            guard.Tick(0.25f, false, true);
            Assert.AreEqual(3f, MeleeHit(), 0.01f, "패리 시간이 지나면 막기만 한다.");
            Assert.AreEqual(parriesBefore + 1, guard.ParryCount);
            for (int i = 0; i < 90 && (attacker.IsStaggered || attacker.CooldownRemaining > 0f); i++)
            {
                Assert.IsFalse(attacker.IsStaggered && attacker.TryAttack(), "경직 중에는 공격하지 못한다.");
                yield return null;
            }
            Assert.IsFalse(attacker.IsStaggered);
            Assert.IsTrue(attacker.TryAttack(), "경직이 풀리면 다시 공격한다.");
        }

        [UnityTest, Order(1)]
        public IEnumerator Parry_ArrowsAndRearHits_AreNotParried()
        {
            yield return StartBattle();
            Equip();
            PlaceAttacker(0f, 10f);
            int parriesBefore = guard.ParryCount;
            guard.Tick(0.01f, true, true);
            Assert.AreEqual(3f, Hit(), 0.01f, "근접이 아닌 공격은 패리 시간 안이어도 막기만 한다.");
            attacker.transform.position = player.transform.position - player.transform.forward * 2f;
            Assert.AreEqual(10f, MeleeHit(), 0.01f, "방어 각도 밖은 패리하지 못한다.");
            Assert.AreEqual(parriesBefore, guard.ParryCount);
        }

        [UnityTest, Order(1)]
        public IEnumerator Parry_BossInWindow_IsBlockedWithoutBreaking_AndNotStaggered()
        {
            yield return StartBattle();
            Equip();
            PlaceAttacker(0f, 10f);
            var boss = ProjectNeo.Stages.BossDefinition.Create("parry_boss", "보스", ProjectNeo.Stages.BossRole.Siege, null, 1f, 0f, 0f, 0f)
                .WithStaggerPower(30f);
            attacker.gameObject.AddComponent<ProjectNeo.Siege.BossUnit>().Setup(boss, null, null);
            Assert.IsTrue(attacker.IsBoss);
            int parriesBefore = guard.ParryCount;
            guard.Tick(0.01f, true, true);
            Assert.AreEqual(3f, MeleeHit(), 0.01f);
            Assert.IsFalse(guard.IsBroken, "패리 시간 안의 보스 공격은 방어를 깨지 않는다.");
            Assert.IsFalse(attacker.IsStaggered);
            Assert.AreEqual(parriesBefore, guard.ParryCount);
            guard.Tick(0.25f, false, true);
            Assert.AreEqual(3f, MeleeHit(), 0.01f);
            Assert.IsTrue(guard.IsBroken, "패리 시간이 지나면 보스 공격은 방어를 깬다.");
            Assert.IsFalse(attacker.BeginStagger(1f), "보스는 경직되지 않는다.");
            Object.Destroy(boss);
        }

        [UnityTest, Order(1)]
        public IEnumerator Hud_ShowsArcWhileGuarding_AndBrokenArcAfterBreak()
        {
            yield return StartBattle();
            Equip();
            PlaceAttacker(0f, 30f);
            yield return null;
            ProjectNeo.UI.GuardArcGraphic arc = battle.GuardHud.Arc;
            Assert.IsFalse(arc.gameObject.activeSelf);
            guard.Tick(0.01f, true, true);
            yield return null;
            Assert.IsTrue(arc.gameObject.activeSelf);
            Assert.IsTrue(arc.TryGetComponent(out CanvasRenderer drawn) && drawn.materialCount > 0, "호가 실제로 그려져야 한다.");
            Assert.IsFalse(arc.Broken);
            Hit();
            yield return null;
            Assert.IsTrue(arc.gameObject.activeSelf);
            Assert.IsTrue(arc.TryGetComponent(out CanvasRenderer drawnBroken) && drawnBroken.materialCount > 0, "호가 실제로 그려져야 한다.");
            Assert.IsTrue(arc.Broken);
            guard.Tick(1.01f, false, false);
            yield return null;
            Assert.IsFalse(arc.gameObject.activeSelf);
        }

        [UnityTest, Order(1)]
        public IEnumerator Model_PlaysBlockPose_BlockHit_AndHitReactionOnBreak()
        {
            yield return StartBattle();
            Equip();
            PlaceAttacker(0f, 10f);
            var model = player.GetComponentInChildren<CharacterModelAnimator>(true);
            var animator = model.GetComponentInChildren<Animator>(true);
            Assert.IsTrue(model.Profile.HasBlockMotion, "근접 묶음에 막기 동작이 있어야 한다.");
            guard.Tick(0.01f, true, true);
            yield return WaitState(animator, CharacterModelAnimator.BlockState);
            Assert.IsTrue(model.Blocking);
            Assert.IsTrue(model.WeaponInHand, "막는 동안 무기는 손에 있어야 한다.");
            Assert.Greater(model.Weapon.GetComponentInChildren<Renderer>().bounds.size.magnitude, 0.5f, "칼이 실제 크기로 보여야 한다.");
            Hit();
            yield return WaitState(animator, CharacterModelAnimator.BlockHitState);
            yield return WaitState(animator, CharacterModelAnimator.BlockState);
            Hit();
            attacker.StaggerPowerOverride = 30f;
            Hit();
            Assert.IsTrue(guard.IsBroken);
            yield return WaitState(animator, CharacterModelAnimator.HitState);
            Assert.IsFalse(model.Blocking);
            yield return WaitState(animator, CharacterModelAnimator.EmptyState);
            guard.Tick(1.01f, false, true);
            yield return WaitState(animator, CharacterModelAnimator.BlockState);
            Assert.IsTrue(player.TryAttack());
            yield return null; yield return null;
            Assert.IsFalse(model.Blocking, "공격하는 동안에는 방패를 내린다.");
            AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(CharacterModelAnimator.ActionLayer);
            AnimatorStateInfo now = animator.GetCurrentAnimatorStateInfo(CharacterModelAnimator.ActionLayer);
            Assert.IsFalse(next.IsName(CharacterModelAnimator.EmptyState) || now.IsName(CharacterModelAnimator.EmptyState), "공격 동작을 끊지 않는다.");
            yield return WaitState(animator, CharacterModelAnimator.BlockState);
            guard.Tick(0.01f, false, false);
            yield return WaitState(animator, CharacterModelAnimator.EmptyState);
        }

        [UnityTest, Order(2)]
        public IEnumerator Shield_ShowsWhileEquipped_AndHidesWithBowOrUnequip()
        {
            yield return EnsurePreparation();
            sceneDirty = true;
            var model = player.GetComponentInChildren<CharacterModelAnimator>(true);
            var inventory = new Inventory();
            if (player.Character.EquippedIn(EquipmentSlot.Offhand) != null)
                Assert.IsTrue(player.Character.TryUnequip(player.Character.EquippedIn(EquipmentSlot.Offhand), inventory));
            yield return null;
            Assert.IsFalse(model.ShowsShield, "방패가 없으면 보이지 않는다.");
            Assert.IsTrue(player.Character.TryEquip(inventory.Add(shield), inventory));
            yield return null;
            Assert.IsTrue(model.ShowsShield, "준비 단계에서도 보인다.");
            float size = model.Shield.GetComponentInChildren<Renderer>().bounds.size.magnitude;
            Assert.Greater(size, 0.4f);
            Assert.Less(size, 2f);
            Assert.AreEqual(0, model.Shield.GetComponentsInChildren<Collider>(true).Length);
            yield return StartBattle();
            guard.enabled = true;
            Assert.IsTrue(battle.Bow.TrySwap());
            yield return null;
            Assert.IsFalse(model.ShowsShield, "활을 들면 숨긴다.");
            Assert.IsTrue(battle.Bow.TrySwap());
            yield return null;
            Assert.IsTrue(model.ShowsShield);
            Assert.IsTrue(player.Character.TryUnequip(player.Character.EquippedIn(EquipmentSlot.Offhand), inventory));
            yield return null;
            Assert.IsFalse(model.ShowsShield);
        }

        static IEnumerator WaitState(Animator animator, string state)
        {
            for (int i = 0; i < 90; i++)
            {
                if (animator.GetCurrentAnimatorStateInfo(CharacterModelAnimator.ActionLayer).IsName(state)) yield break;
                yield return null;
            }
            Assert.Fail("동작 상태가 되지 않음: " + state);
        }

        [UnityTest, Order(0)]
        public IEnumerator Order_ClearsSelectionInBattle_ButNotInPreparationOrOnFormationChange()
        {
            yield return EnsurePreparation();
            var input = Object.FindAnyObjectByType<SquadCommandInput>();
            SquadCommander commander = input.Center.Commander;
            Assert.Greater(commander.SquadCount, 0);
            commander.Select(0);
            Assert.IsTrue(input.Order(SquadOrderKind.Hold));
            Assert.AreEqual(1, commander.SelectedCount, "준비 단계에서는 선택이 남는다.");

            yield return StartBattle();
            Equip();
            commander.Select(0);
            guard.Tick(0.01f, true, true);
            Assert.IsFalse(guard.IsGuarding, "부대를 골랐으면 우클릭은 전열이다.");
            input.CycleFormation();
            Assert.AreEqual(1, commander.SelectedCount, "진형 바꾸기는 선택을 남긴다.");
            Assert.IsTrue(input.Order(SquadOrderKind.Hold));
            Assert.AreEqual(0, commander.SelectedCount);
            guard.Tick(0.01f, true, true);
            Assert.IsTrue(guard.IsGuarding, "명령 뒤에는 바로 막을 수 있다.");
        }
    }
}
