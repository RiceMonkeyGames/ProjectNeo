using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Controls;
using ProjectNeo.Economy;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 플레이어 방향 근접 공격(COMBAT-23, 배너로드식). 전투 오브젝트에 실행 중에 붙는다.
    /// 좌클릭을 누르면 직전 마우스 움직임으로 방향을 정하고 그 방향으로 무기를 들어 준비한다. 놓으면 휘두른다.
    /// 방패를 들거나 맞거나 활로 바꾸면 준비가 풀린다. 수치는 <see cref="PlayerMeleeSettings"/>, 규칙은 <see cref="MeleeDirectionRules"/>·<see cref="MeleeSwingRules"/>에 있다.
    /// </summary>
    public sealed class PlayerMelee : MonoBehaviour
    {
        readonly MeleeAimTracker tracker = new MeleeAimTracker();
        GameFlow flow;
        PlayerMeleeSettings settings;
        CharacterActor player;
        PlayerInputController input;
        PlayerGuard guard;
        CharacterModelAnimator model;
        InputAction attack;
        GamePhase lastPhase;
        bool releaseQueued;

        /// <summary>공격을 준비하고 있는지(좌클릭을 누르고 있는 중).</summary>
        public bool IsReady { get; private set; }
        /// <summary>준비한 공격의 방향. 준비 중이 아니면 마지막 방향이다.</summary>
        public MeleeDirection ReadyDirection { get; private set; }
        public float HeldSeconds { get; private set; }
        /// <summary>지금 누르면 쓸 방향(준비 중이면 정해진 방향). 조준점 옆 화살표가 읽는다.</summary>
        public MeleeDirection ShownDirection => IsReady ? ReadyDirection : tracker.Preview(settings.DirectionThreshold);
        /// <summary>방향 화살표를 보일지. 근접 무기를 들고 조작할 수 있을 때만 보인다.</summary>
        public bool ShowsDirection => settings != null && CanAct && !BowInHand;
        public PlayerMeleeSettings Settings => settings;

        bool BowInHand => player != null && player.Character != null && player.Character.BowInHand;
        bool Alive => player != null && player.Health != null && !player.Health.IsDead;
        bool CanAct => Alive && !player.IsOnLadder && input != null && input.isActiveAndEnabled
            && !input.IsMovementSuspended && Cursor.lockState == CursorLockMode.Locked && !GamePause.IsPaused;

        public void Configure(GameFlow gameFlow, PlayerMeleeSettings config, CharacterActor playerActor, PlayerGuard playerGuard)
        {
            flow = gameFlow; settings = config; player = playerActor; guard = playerGuard;
            input = player.GetComponent<PlayerInputController>();
            model = player.GetComponentInChildren<CharacterModelAnimator>(true);
            attack = KeyBindings.Create(KeyActionId.Attack);
            if (isActiveAndEnabled) attack.Enable();
            player.HitReceived += OnHit;
            // 근접 무기를 든 동안의 좌클릭은 이 부품이 맡는다. 활을 든 동안은 활이 맡는다.
            if (input != null) input.MeleeHandled = () => !BowInHand;
            lastPhase = flow != null ? flow.Phase : GamePhase.Preparation;
        }

        void OnEnable() => attack?.Enable();

        void OnDisable()
        {
            Cancel();
            attack?.Disable();
        }

        void OnDestroy()
        {
            attack?.Dispose();
            if (player != null) player.HitReceived -= OnHit;
            if (input != null) input.MeleeHandled = null;
        }

        void OnHit()
        {
            // 맞으면 준비한 공격이 풀린다(배너로드식). 다시 누르면 새로 준비한다.
            if (IsReady) Cancel();
        }

        /// <summary>준비를 풀고 무기를 내린다.</summary>
        public void Cancel()
        {
            if (!IsReady) return;
            IsReady = false;
            releaseQueued = false;
            HeldSeconds = 0f;
            player.ReadiedSwing = null;
            if (model != null) model.CancelMeleeReady();
        }

        void Update()
        {
            if (settings == null || player == null) return;
            if (flow != null && flow.Phase != lastPhase)
            {
                lastPhase = flow.Phase;
                Cancel();
                // 전투마다 첫 공격은 오른쪽이다.
                if (lastPhase == GamePhase.Battle) tracker.Reset();
            }
            if (!CanAct || BowInHand) { Cancel(); return; }
            Tick(Time.deltaTime, input.LookDelta, attack.WasPressedThisFrame(), attack.IsPressed());
        }

        /// <summary>입력을 흘린다. 입력을 나눠 두어 테스트에서 같은 길을 검증한다.</summary>
        public void Tick(float deltaTime, Vector2 look, bool pressed, bool held)
        {
            // 방향은 누르는 순간에 정해진다. 준비하는 동안의 마우스 움직임은 다음 공격 방향에 쓴다.
            tracker.Add(look.x, look.y, deltaTime, settings.MotionMemorySeconds);
            if (pressed && !IsReady) TryReady();
            if (!IsReady) return;
            // 방패를 들면 준비한 공격을 거둔다(배너로드의 페인트).
            if (guard != null && guard.IsGuarding) { Cancel(); return; }
            HeldSeconds += Mathf.Max(0f, deltaTime);
            if (!held) releaseQueued = true;
            // 앞 공격의 간격이 끝나지 않았으면 끝나는 즉시 휘두른다.
            if (releaseQueued && !player.IsAttacking && player.CooldownRemaining <= 0f) Release();
        }

        bool TryReady()
        {
            if (player.IsAttacking || player.IsStaggered || player.IsRecoiling) return false;
            if (guard != null && guard.IsGuarding) return false;
            ReadyDirection = tracker.Commit(settings.DirectionThreshold);
            IsReady = true;
            releaseQueued = false;
            HeldSeconds = 0f;
            player.ReadiedSwing = ReadyDirection;
            if (model != null) model.HoldMeleeReady(settings.Clip(ReadyDirection), settings.ReadyPose(ReadyDirection));
            return true;
        }

        void Release()
        {
            ItemInstance weapon = player.Character != null ? player.Character.EquippedIn(EquipmentSlot.Weapon) : null;
            MeleeSwingProfile values = weapon != null ? weapon.Definition.MeleeSwing : null;
            MeleeSwing swing = settings.BuildSwing(ReadyDirection, values, HeldSeconds, input != null ? input.HorizontalVelocity : Vector3.zero);
            IsReady = false;
            releaseQueued = false;
            HeldSeconds = 0f;
            player.ReadiedSwing = null;
            if (!player.TrySwing(swing) && model != null) model.CancelMeleeReady();
        }
    }
}
