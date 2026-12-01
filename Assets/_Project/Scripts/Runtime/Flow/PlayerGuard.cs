using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Controls;
using ProjectNeo.Economy;
using ProjectNeo.Squads;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 전투 중 플레이어의 방패 방어(COMBAT-21). 전투 오브젝트에 실행 중에 붙는다. 우클릭(전열 끌기 키)을 부대 지휘와 나눠 쓴다.
    /// 수치는 <see cref="PlayerGuardSettings"/>, 규칙은 <see cref="GuardState"/>·<see cref="GuardRules"/>에 있다.
    /// </summary>
    public sealed class PlayerGuard : MonoBehaviour, IDamageGuard
    {
        readonly GuardState state = new GuardState();
        GameFlow flow;
        PlayerGuardSettings settings;
        CharacterActor player;
        PlayerInputController input;
        SquadCommandInput command;
        InputAction guard;
        CharacterModelAnimator model;

        public bool IsGuarding => state.IsGuarding && CanGuard;
        public bool IsBroken => state.IsBroken;
        /// <summary>깨진 표시를 보일지(방어 HUD). 전투 중 살아 있을 때만 보인다.</summary>
        public bool ShowsBroken => IsBroken && BattleActive && player != null && player.Health != null && !player.Health.IsDead;
        bool BattleActive => flow != null && flow.Phase == GamePhase.Battle;

        /// <summary>지금 방패를 들 수 있는지. 근접 무기를 들고 보조무기 칸에 방패가 있어야 하고, 공격하는 동안에는 막지 못한다.</summary>
        public bool CanGuard => BattleActive && player != null && player.Health != null && !player.Health.IsDead
            && !player.IsOnLadder && !player.IsAttacking && player.Character != null && !player.Character.BowInHand
            && player.Character.EquippedIn(EquipmentSlot.Offhand) != null
            && input != null && input.isActiveAndEnabled && !input.IsMovementSuspended;

        bool HasSelection => command != null && command.Center != null && command.Center.Commander.SelectedCount > 0;

        public void Configure(GameFlow gameFlow, PlayerGuardSettings config, CharacterActor playerActor, SquadCommandInput commandInput)
        {
            flow = gameFlow; settings = config; player = playerActor; command = commandInput;
            input = player.GetComponent<PlayerInputController>();
            model = player.GetComponentInChildren<CharacterModelAnimator>(true);
            guard = KeyBindings.Create(KeyActionId.DragFormation);
            if (isActiveAndEnabled) guard.Enable();
            player.Guard = this;
            if (command == null) return;
            command.DragHandled = () => BattleActive && player.Character != null
                && player.Character.EquippedIn(EquipmentSlot.Offhand) != null;
            command.ClearsSelectionAfterOrder = () => BattleActive;
        }

        void OnEnable() => guard?.Enable();

        void OnDisable()
        {
            guard?.Disable();
            state.Lower();
        }

        void OnDestroy()
        {
            guard?.Dispose();
            if (player != null && ReferenceEquals(player.Guard, this)) player.Guard = null;
            if (command == null) return;
            command.DragHandled = null;
            command.ClearsSelectionAfterOrder = null;
        }

        void Update()
        {
            if (flow == null) return;
            if (!BattleActive) { state.Reset(); return; }
            // 멈추거나 커서가 풀린 동안 놓은 키를 놓치지 않도록 방패를 내린다. 깨진 시간은 계속 흐른다.
            if (GamePause.IsPaused || Cursor.lockState != CursorLockMode.Locked) { Tick(Time.deltaTime, false, false); return; }
            Tick(Time.deltaTime, guard.WasPressedThisFrame(), guard.IsPressed());
        }

        void LateUpdate() => RefreshShield();

        /// <summary>보조무기를 장착했고 활을 들지 않았으면 왼손에 방패를 보인다(준비 단계 포함).</summary>
        public void RefreshShield()
        {
            if (model == null || player == null || player.Character == null) return;
            bool show = player.Character.EquippedIn(EquipmentSlot.Offhand) != null && !player.Character.BowInHand;
            model.ShowShield(show, settings.ShieldModel, settings.ShieldPosition, settings.ShieldEuler);
        }

        /// <summary>방어 입력을 흘린다. 입력을 나눠 두어 테스트에서 같은 길을 검증한다.</summary>
        public void Tick(float deltaTime, bool pressed, bool held)
        {
            // 활을 든 동안의 우클릭은 남기지 않는다. 근접 무기로 바꾼 뒤 새로 눌러야 막는다.
            bool melee = player.Character != null && !player.Character.BowInHand;
            state.Tick(deltaTime, pressed && melee, held && melee, HasSelection, CanGuard);
        }

        public float FilterDamage(float damage, CharacterActor attacker)
        {
            // 때린 쪽이 없는 피해(낙하, 대포 폭발)는 막지 못한다.
            if (!IsGuarding || attacker == null || damage <= 0f) return damage;
            if (!GuardRules.Covers(player.transform.forward, attacker.transform.position - player.transform.position, settings.ArcDegrees))
                return damage;
            if (ActionInterruptRules.ShouldInterrupt(ActionPoise.Interruptible(settings.Poise), attacker.StaggerPower)) state.Break(settings.BreakSeconds);
            else if (model != null) model.PlayBlockHit();
            return GuardRules.Reduce(damage, settings.DamageReduction);
        }
    }
}
