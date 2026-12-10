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
        readonly MeleeAimTracker aim = new MeleeAimTracker();
        bool wasGuarding;
        GameFlow flow;
        PlayerGuardSettings settings;
        CharacterActor player;
        PlayerInputController input;
        SquadCommandInput command;
        InputAction guard;
        CharacterModelAnimator model;

        public bool IsGuarding => state.IsGuarding && CanGuard;
        public bool IsBroken => state.IsBroken;
        /// <summary>
        /// 막는 방향(COMBAT-24, 플레이어 기준). 방패를 드는 순간 직전 마우스 움직임으로 정하고, 드는 동안 마우스로 바꾼다.
        /// 방향 공격을 하는 보스는 이 방향이 맞아야 막힌다. 다른 공격은 방향을 보지 않는다.
        /// </summary>
        public MeleeDirection GuardDirection { get; private set; } = MeleeDirection.Overhead;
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
            if (!BattleActive) { state.Reset(); wasGuarding = false; aim.Reset(); return; }
            // 멈추거나 커서가 풀린 동안 놓은 키를 놓치지 않도록 방패를 내린다. 깨진 시간은 계속 흐른다.
            if (GamePause.IsPaused || Cursor.lockState != CursorLockMode.Locked) { Tick(Time.deltaTime, false, false); return; }
            Tick(Time.deltaTime, guard.WasPressedThisFrame(), guard.IsPressed(), input != null ? input.LookDelta : Vector2.zero);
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
        public void Tick(float deltaTime, bool pressed, bool held) => Tick(deltaTime, pressed, held, Vector2.zero);

        /// <summary>방어 입력과 마우스 움직임(<paramref name="look"/>, 화면 픽셀·위 +)을 흘린다(COMBAT-24 방향 막기).</summary>
        public void Tick(float deltaTime, bool pressed, bool held, Vector2 look)
        {
            // 활을 든 동안의 우클릭은 남기지 않는다. 근접 무기로 바꾼 뒤 새로 눌러야 막는다.
            bool melee = player.Character != null && !player.Character.BowInHand;
            state.Tick(deltaTime, pressed && melee, held && melee, HasSelection, CanGuard);
            UpdateDirection(deltaTime, look);
        }

        // 드는 순간 직전 움직임으로 방향을 정하고, 드는 동안 문턱을 넘는 움직임마다 방향을 바꾼다.
        void UpdateDirection(float deltaTime, Vector2 look)
        {
            aim.Add(look.x, look.y, deltaTime, settings.MotionMemorySeconds);
            bool guarding = IsGuarding;
            if (guarding && !wasGuarding) GuardDirection = aim.Commit(settings.DirectionThreshold);
            else if (guarding && aim.Preview(settings.DirectionThreshold) != aim.Last) GuardDirection = aim.Commit(settings.DirectionThreshold);
            wasGuarding = guarding;
        }

        /// <summary>막는 방향을 바로 정한다(테스트용).</summary>
        public void SetGuardDirection(MeleeDirection direction) => GuardDirection = direction;

        /// <summary>마지막으로 패리한 시각(<see cref="Time.time"/>, COMBAT-22). 패리한 적이 없으면 음의 무한대다.</summary>
        public float LastParryTime { get; private set; } = float.NegativeInfinity;
        /// <summary>패리할 때마다 늘어나는 수(COMBAT-22). 테스트와 표시가 읽는다.</summary>
        public int ParryCount { get; private set; }
        /// <summary>방패로 막거나 패리한 순간(때린 쪽). 외형(효과·소리)이 듣는다(ART-10).</summary>
        public event System.Action<CharacterActor> Blocked;

        public float FilterDamage(float damage, CharacterActor attacker, bool melee)
        {
            // 때린 쪽이 없는 피해(낙하, 대포 폭발)는 막지 못한다.
            if (!IsGuarding || attacker == null || damage <= 0f) return damage;
            bool covers = GuardRules.Covers(player.transform.forward, attacker.transform.position - player.transform.position, settings.ArcDegrees);
            // 방향 공격(COMBAT-24 보스)은 막는 방향이 맞아야 막는다. 틀리면 그대로 맞고 패리도 되지 않는다.
            if (melee && attacker.DirectedAttack.HasValue)
                covers &= DirectionalCombatRules.Blocks(GuardDirection, attacker.DirectedAttack.Value);
            bool breaks = ActionInterruptRules.ShouldInterrupt(ActionPoise.Interruptible(settings.Poise), attacker.StaggerPower);
            GuardOutcome outcome = GuardRules.Resolve(covers, melee, state.InParryWindow(settings.ParryWindowSeconds), attacker.IsBoss, breaks);
            switch (outcome)
            {
                case GuardOutcome.Broken:
                    state.Break(settings.BreakSeconds);
                    break;
                case GuardOutcome.Parried:
                    attacker.BeginStagger(settings.ParryStaggerSeconds);
                    LastParryTime = Time.time;
                    ParryCount++;
                    if (model != null) model.PlayBlockHit();
                    Blocked?.Invoke(attacker);
                    break;
                case GuardOutcome.Blocked:
                    if (model != null) model.PlayBlockHit();
                    Blocked?.Invoke(attacker);
                    break;
            }
            return GuardRules.DamageAfter(outcome, damage, settings.DamageReduction);
        }
    }
}
