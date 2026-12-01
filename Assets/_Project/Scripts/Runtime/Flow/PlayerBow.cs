using System;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Controls;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 전투 중 플레이어의 활(COMBAT-20): 무기 교체, 당겨 쏘기, 화살 수, 안뜰 보급. 전투 오브젝트에 실행 중에 붙는다.
    /// 수치는 <see cref="PlayerBowSettings"/>, 규칙은 <see cref="BowDrawRules"/>·<see cref="ArrowQuiver"/>·<see cref="ArrowResupply"/>에 있다.
    /// </summary>
    public sealed class PlayerBow : MonoBehaviour, IAnimationCueSource
    {
        static readonly RaycastHit[] hits = new RaycastHit[64];
        GameFlow flow;
        PlayerBowSettings settings;
        CharacterActor player;
        PlayerInputController input;
        CharacterModelAnimator model;
        Func<Camera> aimCamera;
        InputAction swap, attack, interact;
        ArrowResupply resupply;
        Transform supply;
        GamePhase lastPhase;
        float drawSeconds;

        public ArrowQuiver Quiver { get; private set; }
        public bool IsDrawing { get; private set; }
        public float DrawRatio => IsDrawing ? BowDrawRules.Ratio(drawSeconds, settings.FullDrawSeconds) : 0f;
        public bool BowInHand => player != null && player.Character != null && player.Character.BowInHand;
        public bool BattleActive => flow != null && flow.Phase == GamePhase.Battle;
        public bool NearSupply { get; private set; }
        public float ResupplyProgress => resupply != null ? resupply.Progress : 0f;
        public string InteractKey => interact != null ? interact.GetBindingDisplayString() : "F";
        public string SwapKey => swap != null ? swap.GetBindingDisplayString() : "R";

        // 모델 애니메이션: 겨누는 유닛은 없고, 당기는 동안 활을 당긴 채 둔다.
        public CharacterActor AimTarget => null;
        public bool HoldsDrawnBow => IsDrawing;

        public void Configure(GameFlow gameFlow, PlayerBowSettings config, CharacterActor playerActor, Func<Camera> cameraSource)
        {
            flow = gameFlow; settings = config; player = playerActor; aimCamera = cameraSource;
            input = player.GetComponent<PlayerInputController>();
            model = player.GetComponentInChildren<CharacterModelAnimator>(true);
            Quiver = new ArrowQuiver(settings.MaxArrows);
            resupply = new ArrowResupply(settings.SupplyHoldSeconds);
            swap = KeyBindings.Create(KeyActionId.SwapWeapon);
            attack = KeyBindings.Create(KeyActionId.Attack);
            interact = KeyBindings.Create(KeyActionId.Interact);
            if (isActiveAndEnabled) EnableActions(true);
            player.HitReceived += OnHit;
            if (input != null) input.AttackHandled = () => BattleActive && BowInHand;
            lastPhase = flow.Phase;
            CreateSupply();
        }

        void CreateSupply()
        {
            supply = new GameObject("ArrowSupply").transform;
            supply.SetParent(transform, false);
            supply.position = settings.SupplyPosition;
            if (settings.SupplyVisual == null) return;
            GameObject visual = Instantiate(settings.SupplyVisual, supply);
            visual.name = "Visual";
            // 보급 지점은 부서지지도 길을 막지도 않는다.
            foreach (Collider body in visual.GetComponentsInChildren<Collider>(true)) Destroy(body);
        }

        void EnableActions(bool enable)
        {
            foreach (InputAction action in new[] { swap, attack, interact })
            {
                if (action == null) continue;
                if (enable) action.Enable(); else action.Disable();
            }
        }

        void OnEnable() => EnableActions(true);

        void OnDisable()
        {
            CancelActions();
            EnableActions(false);
        }

        void OnDestroy()
        {
            foreach (InputAction action in new[] { swap, attack, interact }) action?.Dispose();
            if (player != null) player.HitReceived -= OnHit;
            if (input != null) input.AttackHandled = null;
        }

        // 모델의 조준 지점은 활을 내릴 때 모델이 지운다(쏘는 동작 도중 몸이 돌아가지 않도록).
        void EndDraw()
        {
            IsDrawing = false;
            drawSeconds = 0f;
        }

        void OnHit() => resupply?.Cancel();

        void CancelActions()
        {
            EndDraw();
            resupply?.Cancel();
        }

        bool Alive => player != null && player.Health != null && !player.Health.IsDead;
        bool CanAct => BattleActive && Alive && !player.IsOnLadder && input != null && input.isActiveAndEnabled
            && !input.IsMovementSuspended && Cursor.lockState == CursorLockMode.Locked;

        void Update()
        {
            if (flow == null) return;
            if (flow.Phase != lastPhase)
            {
                lastPhase = flow.Phase;
                CancelActions();
                SetBowInHand(false);
                // 전투마다 가득 찬 화살로 시작한다.
                if (lastPhase == GamePhase.Battle) Quiver.Refill();
            }
            // 멈춘 동안 놓은 키를 놓치지 않도록 당기기와 보급을 취소한다.
            if (GamePause.IsPaused) { CancelActions(); return; }
            NearSupply = BattleActive && Alive && IsNearSupply(player.transform.position);
            if (!CanAct) { CancelActions(); return; }
            if (swap.WasPressedThisFrame()) TrySwap();
            TickResupply(Time.deltaTime, interact.WasPressedThisFrame(), interact.IsPressed());
            if (!BowInHand) return;
            if (attack.WasPressedThisFrame()) BeginDraw();
            if (!IsDrawing) return;
            TickDraw(Time.deltaTime);
            Camera view = aimCamera != null ? aimCamera() : null;
            if (model != null && view != null) model.AimPointOverride = PosePoint(view);
            if (attack.WasReleasedThisFrame() && view != null) Release(AimPoint(view));
        }

        public bool IsNearSupply(Vector3 position)
        {
            Vector3 offset = position - settings.SupplyPosition;
            if (Mathf.Abs(offset.y) > 2f) return false;
            offset.y = 0f;
            return offset.sqrMagnitude <= settings.SupplyRadius * settings.SupplyRadius;
        }

        /// <summary>보급 누르기를 흘린다. 화살이 가득 차 있으면 시작하지 않는다.</summary>
        public bool TickResupply(float deltaTime, bool pressed, bool held)
        {
            bool allowed = IsNearSupply(player.transform.position) && !Quiver.IsFull && !IsDrawing;
            if (!resupply.Tick(deltaTime, allowed, pressed, held)) return false;
            Quiver.Refill();
            return true;
        }

        /// <summary>근접 무기와 활을 바꾼다. 전투 중이고 공격하던 중이 아닐 때만 된다.</summary>
        public bool TrySwap()
        {
            if (!BattleActive || !Alive || player.IsAttacking) return false;
            CancelActions();
            return SetBowInHand(!BowInHand);
        }

        bool SetBowInHand(bool value)
        {
            if (player == null || player.Character == null || !player.Character.SetBowInHand(value)) return false;
            if (model != null)
            {
                if (value) model.HoldBow(settings.BowController, settings.BowAnimation, settings.BowModel, settings.BowModelEuler, this, settings.BowAimOffset);
                else model.HoldMelee();
            }
            return true;
        }

        /// <summary>당기기 시작한다. 화살이 없으면 당길 수 없다.</summary>
        public bool BeginDraw()
        {
            if (!BattleActive || !BowInHand || !Alive || IsDrawing || Quiver.Count <= 0 || player.CooldownRemaining > 0f) return false;
            resupply.Cancel();
            IsDrawing = true;
            drawSeconds = 0f;
            return true;
        }

        public void TickDraw(float deltaTime)
        {
            if (IsDrawing) drawSeconds += Mathf.Max(0f, deltaTime);
        }

        /// <summary>놓는다. 너무 짧게 당겼으면 쏘지 않고 화살도 쓰지 않는다.</summary>
        public bool Release(Vector3 aim)
        {
            if (!IsDrawing) return false;
            float ratio = DrawRatio;
            bool drawn = drawSeconds >= settings.MinimumDrawSeconds;
            EndDraw();
            if (!drawn || Quiver.Count <= 0) return false;
            if (!player.TryShootAt(aim, BowDrawRules.SpeedRatio(ratio, settings.LooseSpeedRatio),
                    BowDrawRules.Spread(ratio, settings.LooseSpread, settings.FullSpread))) return false;
            return Quiver.TrySpend();
        }

        /// <summary>자세만을 위한 조준점. 가까운 땅을 봐도 어깨 카메라 차이 때문에 몸이 옆으로 꺾이지 않게 멀리 잡는다.</summary>
        Vector3 PosePoint(Camera view) =>
            PlayerAimRay.From(view).GetPoint(Mathf.Max(settings.PoseDistance, Vector3.Distance(AimPoint(view), PlayerAimRay.From(view).origin)));

        /// <summary>
        /// 화면 가운데가 가리키는 곳. 화살이 지나가는 것(자신·아군·자기 편 성가퀴·마치콜레이션 통로의 성문 조각)은 지나쳐 본다.
        /// </summary>
        public Vector3 AimPoint(Camera view)
        {
            Ray ray = PlayerAimRay.From(view);
            ShotOpening opening = ShotOpening.At(player);
            int count = Physics.RaycastNonAlloc(ray, hits, settings.AimDistance, ~0, QueryTriggerInteraction.Ignore);
            float nearest = settings.AimDistance;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.distance >= nearest || hit.collider.gameObject.scene != player.gameObject.scene) continue;
                if (ShotCover.Passes(hit.collider, player.Team)) continue;
                if (opening != null && opening.Passes(hit.collider, hit.point)) continue;
                var actor = hit.collider.GetComponentInParent<CharacterActor>();
                if (actor != null && !player.IsEnemy(actor)) continue;
                nearest = hit.distance;
            }
            return ray.GetPoint(nearest);
        }
    }
}
