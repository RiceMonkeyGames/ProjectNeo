using ProjectNeo.Core;
using ProjectNeo.Characters;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 캐릭터 모델의 Animator를 게임 상태로만 움직이는 외형 전용 부품. 전투 판단은 하지 않는다.
    /// 기본 레이어: 이동(Speed) · 교전 중 이동 · 웅크리기 · 사망. 동작 레이어(상체): 근접 공격 · 활 장전/유지/발사 · 피격(ART-04).
    /// 이동 속도는 길찾기 에이전트가 있으면 그 속도를, 없으면(비행·사다리 등) 위치 변화를 쓴다.
    /// </summary>
    public sealed class CharacterModelAnimator : MonoBehaviour
    {
        public const string SpeedParameter = "Speed";
        public const string AimPitchParameter = "AimPitch";
        public const string ActionSpeedParameter = "ActionSpeed";
        public const string GaitRateParameter = "GaitRate";
        public const int BaseLayer = 0;
        public const int ActionLayer = 1;
        /// <summary>활 동작을 다리까지 따르는 하체 레이어(동작 레이어와 동기화, 활 묶음에만 있음).</summary>
        public const int BowLegsLayer = 2;
        public const string LocomotionState = "Locomotion";
        public const string CombatLocomotionState = "CombatLocomotion";
        public const string CrouchState = "Crouch";
        public const string HoverState = "Hover";
        public const string EmptyState = "Empty";
        public const string HitState = "Hit";
        public const string BowLoadState = "BowLoad";
        public const string BowHoldState = "BowHold";
        public const string BowReleaseState = "BowRelease";
        public const string UnsheatheState = "Unsheathe";
        public const string SheatheState = "Sheathe";
        public const string BlockState = "Block";
        public const string BlockHitState = "BlockHit";
        /// <summary>사다리 오르기 블렌드(내리기 -1 · 매달림 0 · 오르기 +1, ART-11).</summary>
        public const string ClimbState = "Climb";
        /// <summary>떨어지는 공중 자세. 플레이어 공중 동작과 같은 이름이다(ART-11).</summary>
        public const string FallState = PlayerAirAnimation.Fall;
        public const string ClimbDirectionParameter = "ClimbDirection";
        public const string ClimbRateParameter = "ClimbRate";
        public static string AttackState(int index) => "Attack" + index;
        public static string DeathState(int index) => "Death" + index;

        /// <summary>몸 기준 이동 방향(오른쪽 +, 앞 +, m/s). 방향별 걷기·달리기를 섞는 묶음(궁수)이 쓴다.</summary>
        public const string MoveXParameter = "MoveX";
        public const string MoveZParameter = "MoveZ";
        static readonly int Speed = Animator.StringToHash(SpeedParameter);
        static readonly int MoveX = Animator.StringToHash(MoveXParameter);
        static readonly int MoveZ = Animator.StringToHash(MoveZParameter);
        static readonly int AimPitch = Animator.StringToHash(AimPitchParameter);
        static readonly int ActionSpeed = Animator.StringToHash(ActionSpeedParameter);
        static readonly int ClimbDirection = Animator.StringToHash(ClimbDirectionParameter);
        static readonly int ClimbRate = Animator.StringToHash(ClimbRateParameter);
        const float ClimbDamping = 0.12f;
        const float ClimbBlendSeconds = 0.15f;
        // 사다리에 매달릴 때 모델을 성벽 쪽으로 돌리는 속도(도/초).
        const float ClimbTurnSpeed = 720f;
        const float BlockBlendSeconds = 0.12f;
        const float SpeedDamping = 0.1f;
        const float AimDamping = 0.15f;
        // 쓰러지는 동작 도중 몸이 바닥 가까이 왔을 때 무기를 놓는다(사망 클립 1.1~1.5초).
        const float WeaponDropDelay = 0.6f;
        // 이 속도(m/s) 아래로 서 있으면 다리도 활 자세(옆으로 선 궁술 자세)를 따른다.
        const float BowStandSpeed = 0.3f;
        const float BowLegsBlendSeconds = 0.2f;
        // 모델을 겨눈 쪽으로 돌리는 속도(도/초).
        const float ModelTurnSpeed = 360f;

        /// <summary>공격·사망 동작을 고르는 난수. 테스트에서 고정 시드로 바꿀 수 있다.</summary>
        public static IRandomSource AnimationRandom { get; set; } = new SeededRandom(System.Environment.TickCount);

        [SerializeField] CharacterActor actor;
        [SerializeField] Animator animator;
        [SerializeField] CharacterAnimationProfile profile;
        [Tooltip("손에 든 무기. 죽으면 손에서 떼어 바닥에 눕힌다.")]
        [SerializeField] Transform weapon;
        [Tooltip("허리 칼집 자리. 있으면 평소엔 무기를 여기 차고, 싸울 때 뽑아 손에 쥔다(근접 지상 유닛).")]
        [SerializeField] Transform sheath;
        float dropWeaponAt = float.PositiveInfinity;
        Transform weaponHand;
        Vector3 weaponLocalPosition;
        Quaternion weaponLocalRotation;
        WeaponSheathRule sheathRule;
        float weaponSwapAt = float.PositiveInfinity;
        bool weaponSwapToHand;
        NavMeshAgent agent;
        PlayerInputController player;
        readonly PlayerAirAnimation playerAir = new PlayerAirAnimation();
        UnitCombatAI ai;
        IAnimationCueSource cues;
        BowDrawCycle bow;
        Vector3 lastPosition;
        float lastAttackTime = float.NegativeInfinity;
        float actionEndsAt = float.NegativeInfinity;
        int lastAttack = -1;
        float bowLegsWeight;
        float modelYaw;
        CharacterActor bowTarget;
        Transform bowHand;
        Transform stringHand;
        float aimOffset = float.NaN;
        bool sampleAimNextFrame;
        int baseState;
        bool blockHitPlaying;
        bool dead;
        // 사다리 오르기(ART-11): 오르는 동안 손에서 숨긴 무기·방패와 낙하 상태 부품.
        bool climbing;
        Transform climbHiddenWeapon;
        GameObject climbHiddenShield;
        IFallState fall;
        int nextFallLookup;
        Vector3 modelRestLocal;
        float climbSetback;
        // 모델을 사다리 앞으로 물리고 되돌리는 속도(m/s).
        const float ClimbSetbackSpeed = 1.5f;
        int detailPhase;
        static int nextDetailPhase;

        /// <summary>
        /// 웅크린 자세를 직접 켠다. 전투 몸통이 웅크렸으면(<see cref="CharacterActor.IsCrouched"/>, COMBAT-10 성가퀴 뒤 재장전) 이 값과 관계없이 웅크린다.
        /// 웅크리기 클립이 없는 묶음은 무시한다.
        /// </summary>
        public bool Crouched { get; set; }
        /// <summary>사망 동작을 직접 재생하는지. 아니면 자세를 멈추고 눕히기는 PlaceholderCombatView가 맡는다.</summary>
        public bool PlaysDeath => profile != null && profile.DeathCount > 0;
        public BowDrawPhase BowPhase => bow != null ? bow.Phase : BowDrawPhase.Lowered;
        public CharacterAnimationProfile Profile => profile;
        /// <summary>방패를 든 자세인지(COMBAT-21).</summary>
        public bool Blocking { get; private set; }
        bool WantsBlock => actor.Guard != null && actor.Guard.IsGuarding && profile.HasBlockMotion;

        public Transform Weapon => weapon;
        public Transform Sheath => sheath;
        /// <summary>무기를 손에 쥐고 있는지(칼집이 없으면 늘 손에 쥔다).</summary>
        public bool WeaponInHand => weapon != null && (sheath == null || weapon.parent != sheath);

        public void Configure(CharacterActor owner, Animator target, CharacterAnimationProfile animationProfile = null,
            Transform heldWeapon = null, Transform weaponSheath = null)
        {
            actor = owner;
            animator = target;
            profile = animationProfile;
            weapon = heldWeapon;
            sheath = weaponSheath;
        }

        void Awake()
        {
            detailPhase = nextDetailPhase++;
            agent = actor.GetComponent<NavMeshAgent>();
            player = actor.GetComponent<PlayerInputController>();
            ai = actor.GetComponent<UnitCombatAI>();
            cues = actor.GetComponent<IAnimationCueSource>();
            animator.applyRootMotion = false;
            modelRestLocal = animator.transform.localPosition;
            hasActionSpeed = HasActionSpeed();
            if (animator.isHuman)
            {
                bowHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                stringHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            }
            if (profile != null && UsesBow)
                bow = new BowDrawCycle(profile.BowLoadSeconds, profile.BowReleaseSeconds);
            if (profile != null && sheath != null && weapon != null && animator.isHuman)
            {
                // 칼집 자리는 뽑기 클립에서 손이 칼자루를 잡는 순간의 손 자세라, 무기는 손과 칼집에서 같은 상대 자세를 쓴다.
                weaponHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                weaponLocalPosition = weapon.localPosition;
                weaponLocalRotation = weapon.localRotation;
                sheathRule = new WeaponSheathRule(profile.SheatheDelay);
                MoveWeapon(toHand: false);
            }
        }

        GameObject shield;
        /// <summary>왼손에 방패가 보이는지(COMBAT-21).</summary>
        public bool ShowsShield => shield != null && shield.activeSelf;
        public Transform Shield => shield != null ? shield.transform : null;

        /// <summary>왼손에 방패를 들거나 숨긴다(COMBAT-21). 손뼈가 축소된 모델에서도 모델 비율의 크기로 붙인다.</summary>
        public void ShowShield(bool show, GameObject model, Vector3 position, Vector3 euler)
        {
            if (shield == null)
            {
                if (!show || model == null || bowHand == null) return;
                float scale = animator.transform.lossyScale.y / bowHand.lossyScale.y;
                shield = Instantiate(model, bowHand);
                shield.transform.SetLocalPositionAndRotation(position * scale, Quaternion.Euler(euler));
                shield.transform.localScale = Vector3.one * scale;
                foreach (Collider body in shield.GetComponentsInChildren<Collider>(true)) Destroy(body);
            }
            if (shield.activeSelf != show) shield.SetActive(show);
        }

        RuntimeAnimatorController meleeController;
        CharacterAnimationProfile meleeProfile;
        Transform meleeWeapon;
        GameObject bowInstance;
        IAnimationCueSource meleeCues;

        /// <summary>겨누는 유닛 대신 쓰는 조준 지점(COMBAT-20 플레이어). 없으면 null.</summary>
        public Vector3? AimPointOverride { get; set; }
        /// <summary>사다리 오르기 동작 중인지(ART-11).</summary>
        public bool Climbing => climbing;
        /// <summary>근접 모델이 활을 들고 있는지(COMBAT-20).</summary>
        public bool HoldsBow => meleeProfile != null;

        /// <summary>근접 모델이 활을 든다(COMBAT-20): 동작 묶음을 활로 바꾸고 활을 왼손에 쥐며 근접 무기는 허리에 찬다(칼집이 없으면 숨긴다).</summary>
        public void HoldBow(RuntimeAnimatorController controller, CharacterAnimationProfile bowProfile, GameObject bowModel,
            Vector3 bowEuler, IAnimationCueSource source, float startAimOffset = float.NaN)
        {
            if (dead || HoldsBow || profile == null || controller == null || bowProfile == null) return;
            ResetClimbPose();
            meleeController = animator.runtimeAnimatorController;
            meleeProfile = profile;
            meleeWeapon = weapon;
            meleeCues = cues;
            if (weapon != null)
            {
                if (sheathRule != null) MoveWeapon(toHand: false);
                else weapon.gameObject.SetActive(false);
            }
            if (bowModel != null && bowHand != null)
            {
                bowInstance = Instantiate(bowModel, bowHand);
                bowInstance.transform.localPosition = Vector3.zero;
                bowInstance.transform.localRotation = Quaternion.Euler(bowEuler);
                // 손 뼈가 축소돼 있으므로(0.01) 실제 크기로 되돌린다.
                Vector3 hand = bowHand.lossyScale;
                bowInstance.transform.localScale = new Vector3(1f / hand.x, 1f / hand.y, 1f / hand.z);
                foreach (Collider body in bowInstance.GetComponentsInChildren<Collider>(true)) Destroy(body);
                weapon = bowInstance.transform;
            }
            cues = source;
            bow = new BowDrawCycle(bowProfile.BowLoadSeconds, bowProfile.BowReleaseSeconds);
            UseMotion(controller, bowProfile);
            // 첫 당기기부터 화살 선을 조준점에 맞춘다. 당긴 뒤에는 실제 자세로 다시 잰다.
            aimOffset = startAimOffset;
        }

        /// <summary>활을 내려놓고 근접 무기로 돌아온다(COMBAT-20).</summary>
        public void HoldMelee()
        {
            if (dead || !HoldsBow) return;
            ResetClimbPose();
            if (bowInstance != null) Destroy(bowInstance);
            bowInstance = null;
            weapon = meleeWeapon;
            if (weapon != null) weapon.gameObject.SetActive(true);
            if (sheathRule != null) sheathRule = new WeaponSheathRule(meleeProfile.SheatheDelay);
            cues = meleeCues;
            bow = null;
            AimPointOverride = null;
            modelYaw = 0f;
            animator.transform.localRotation = Quaternion.identity;
            CharacterAnimationProfile restored = meleeProfile;
            meleeProfile = null;
            UseMotion(meleeController, restored);
        }

        void UseMotion(RuntimeAnimatorController controller, CharacterAnimationProfile motion)
        {
            profile = motion;
            animator.runtimeAnimatorController = controller;
            baseState = 0;
            bowLegsWeight = 0f;
            bowTarget = null;
            aimOffset = float.NaN;
            sampleAimNextFrame = false;
            weaponSwapAt = actionEndsAt = float.NegativeInfinity;
            Blocking = blockHitPlaying = false;
            weaponSwapAt = float.PositiveInfinity;
            lastAttack = -1;
            readyClip = -1;
            hasActionSpeed = HasActionSpeed();
        }

        bool UsesBow => actor.Profile != null && actor.Profile.AttackKind == AttackKind.Projectile;

        void OnEnable()
        {
            lastPosition = actor.transform.position;
            actor.Died += OnDeath;
            actor.AttackStarted += OnAttack;
            actor.HitReceived += OnHit;
            actor.Staggered += OnStaggered;
            actor.SwingBounced += OnSwingBounced;
        }

        void OnDisable()
        {
            actor.Died -= OnDeath;
            actor.AttackStarted -= OnAttack;
            actor.HitReceived -= OnHit;
            actor.Staggered -= OnStaggered;
            actor.SwingBounced -= OnSwingBounced;
        }

        void Update()
        {
            if (dead)
            {
                if (Time.time >= dropWeaponAt) DropWeapon();
                return;
            }
            if (!animator.enabled) return;
            float deltaTime = Time.deltaTime;
            Vector3 position = actor.transform.position;
            Vector3 velocity = agent != null && agent.enabled && agent.isOnNavMesh
                ? agent.velocity
                : deltaTime > 0f ? (position - lastPosition) / deltaTime : Vector3.zero;
            lastPosition = position;
            velocity.y = 0f;
            animator.SetFloat(Speed, velocity.magnitude, SpeedDamping, deltaTime);
            // 활을 겨누며 모델을 돌려 둔 경우도 있으니 모델 기준 방향으로 잰다(옆걸음·앞걸음이 실제 이동과 맞도록).
            Vector3 local = animator.transform.InverseTransformDirection(velocity);
            animator.SetFloat(MoveX, local.x, SpeedDamping, deltaTime);
            animator.SetFloat(MoveZ, local.z, SpeedDamping, deltaTime);
            if (profile == null) return;
            if (profile.PlayerLocomotion)
                animator.SetFloat(GaitRateParameter, Mathf.Max(1f, velocity.magnitude / profile.MaximumGaitSpeed));
            // 사다리 위에서는 오르기 동작만 보이고 상체 동작·활·칼집 처리를 쉰다(ART-11).
            if (UpdateClimb(deltaTime)) return;

            bool holdsDrawnBow = cues != null && cues.HoldsDrawnBow;
            bool engaged = CharacterAnimationRules.IsEngaged(Time.time - lastAttackTime, profile.EngagedSeconds, holdsDrawnBow) || WantsBlock;
            UpdateBase(engaged);
            int stride = ai != null ? AILodRules.AnimatorDetailStride(ai.LodTier, ai.InViewCone) : 1;
            bool stepDetail = stride <= 1 || ((Time.frameCount + detailPhase) % stride == 0);
            CharacterActor target = AimTarget();
            if (stepDetail) UpdateAim(target, deltaTime * stride);
            if (bow != null)
            {
                // 플레이어는 당기는 동안만 활을 당긴다. AI 궁수처럼 쏜 뒤 저절로 다시 당기지 않는다(COMBAT-20).
                bool keepDrawn = HoldsBow ? holdsDrawnBow
                    : CharacterAnimationRules.KeepsBowDrawn(engaged, velocity.magnitude, profile.BowLowerSpeed, holdsDrawnBow);
                if (bow.Tick(deltaTime, keepDrawn)) PlayBowPhase();
                // 발사 동작이 끝나 활을 내릴 때까지는 쏜 방향을 본다.
                if (bow.Phase == BowDrawPhase.Lowered && !holdsDrawnBow) AimPointOverride = null;
                animator.SetFloat(ActionSpeed, bow.PhaseSpeed);
                if (stepDetail) UpdateBowStance(target, velocity.magnitude, deltaTime * stride);
            }
            UpdateBlock();
            if (sheathRule != null && !HoldsBow && (stepDetail || Time.time >= weaponSwapAt))
                UpdateSheath(target, engaged, stepDetail ? deltaTime * stride : 0f);
            if (readyClip >= 0 && readyFreezeAt > float.NegativeInfinity && Time.time >= readyFreezeAt)
            {
                readyFreezeAt = float.NegativeInfinity;
                SetActionSpeed(0f);
            }
            if (swingSpeedResetAt > float.NegativeInfinity && Time.time >= swingSpeedResetAt)
            {
                swingSpeedResetAt = float.NegativeInfinity;
                SetActionSpeed(swingFollowSpeed);
            }
            if (actionEndsAt > float.NegativeInfinity && Time.time >= actionEndsAt)
            {
                actionEndsAt = float.NegativeInfinity;
                blockHitPlaying = false;
                // 막는 중이면 막기 자세로 돌아간다. 활 동작이 이미 이어받았으면 그대로 둔다.
                if (Blocking) CrossFade(BlockState, ActionLayer, BlockBlendSeconds);
                else if (bow == null || bow.Phase == BowDrawPhase.Lowered) CrossFade(EmptyState, ActionLayer, 0.2f);
            }
        }

        // 막기 시작: 남은 공격·넣기 동작을 끊고 바로 방패를 든다. 막기 끝: 이어받은 동작(공격·피격)이 없으면 자세를 푼다.
        void UpdateBlock()
        {
            bool wants = WantsBlock;
            if (wants == Blocking) return;
            Blocking = wants;
            if (wants)
            {
                DrawWeaponNow();
                actionEndsAt = float.NegativeInfinity;
                CrossFade(BlockState, ActionLayer, BlockBlendSeconds);
                return;
            }
            if (blockHitPlaying) actionEndsAt = float.NegativeInfinity;
            blockHitPlaying = false;
            if (actionEndsAt == float.NegativeInfinity) CrossFade(EmptyState, ActionLayer, BlockBlendSeconds);
        }

        /// <summary>막은 공격에 방패가 밀리는 동작(COMBAT-21). 막기 자세일 때만 재생한다.</summary>
        public void PlayBlockHit()
        {
            if (dead || profile == null || !Blocking) return;
            animator.CrossFadeInFixedTime(BlockHitState, 0.05f, ActionLayer, 0f);
            blockHitPlaying = true;
            actionEndsAt = Time.time + profile.BlockHitSeconds * 0.8f;
        }

        // 무기를 허리에 찬 채면 뽑기 동작 없이 곧바로 손에 쥔다.
        void DrawWeaponNow()
        {
            if (sheathRule == null) return;
            sheathRule.ForceArmed();
            weaponSwapAt = float.PositiveInfinity;
            if (!WeaponInHand) MoveWeapon(toHand: true);
        }

        void UpdateBase(bool engaged)
        {
            string air = player != null && profile.PlayerLocomotion
                ? playerAir.Tick(Time.deltaTime, player.IsGrounded, player.IsJumping, player.VerticalSpeed,
                    !player.isActiveAndEnabled || player.IsMovementSuspended,
                    profile.AirGroundGraceSeconds, profile.LandingSeconds) : null;
            // 사다리에서 떨어지거나 성벽이 무너져 떨어지는 유닛은 공중 자세를 보인다(ART-11).
            if (air == null && !profile.PlayerLocomotion && profile.HasFallPose && IsFalling()) air = FallState;
            string state = air ?? (!profile.GroundLocomotion ? HoverState
                : (Crouched || actor.IsCrouched || (player != null && player.IsCrouching)) && profile.Crouch ? CrouchState
                : engaged && profile.CombatIdle ? CombatLocomotionState
                : LocomotionState);
            int hash = Animator.StringToHash(state);
            if (hash == baseState) return;
            baseState = hash;
            CrossFade(state, BaseLayer, profile.PlayerLocomotion ? profile.AirBlendSeconds : profile.CrossFadeSeconds);
        }

        // 낙하 부품은 생성 뒤에 붙는 경우가 있어(적 생성기), 없으면 가끔 다시 찾는다.
        bool IsFalling()
        {
            if (fall == null && Time.frameCount >= nextFallLookup)
            {
                fall = actor.GetComponent<IFallState>();
                nextFallLookup = Time.frameCount + 30;
            }
            return fall != null && fall.IsFalling;
        }

        /// <summary>
        /// 사다리 오르기 동작(ART-11). 전투 몸통이 사다리에 있으면 기본 레이어를 오르기 블렌드로 바꾸고,
        /// 세로 속도로 방향(오르기·매달림·내리기)과 재생 배율을 맞춘다. 오르는 중이면 true.
        /// </summary>
        bool UpdateClimb(float deltaTime)
        {
            bool wants = actor.IsOnLadder && profile.HasClimbMotion;
            if (wants != climbing)
            {
                if (wants) EnterClimb();
                else ExitClimb();
            }
            if (!climbing) return false;
            float speed = actor.LadderClimbSpeed;
            animator.SetFloat(ClimbDirection, LadderClimbAnimationRules.Direction(speed, profile.ClimbStillSpeed), ClimbDamping, deltaTime);
            animator.SetFloat(ClimbRate, LadderClimbAnimationRules.PlaybackRate(speed, profile.ClimbStillSpeed,
                profile.ClimbUpSpeed, profile.ClimbDownSpeed, profile.MinimumClimbRate, profile.MaximumClimbRate), ClimbDamping, deltaTime);
            return true;
        }

        void EnterClimb()
        {
            climbing = true;
            // 남은 공격 준비·막기·뽑기 동작을 끊고 상체를 비운다. 사다리 위에서는 공격이 시작되지 않는다.
            readyClip = -1;
            readyFreezeAt = swingSpeedResetAt = actionEndsAt = float.NegativeInfinity;
            weaponSwapAt = float.PositiveInfinity;
            SetActionSpeed(1f);
            Blocking = blockHitPlaying = false;
            if (bow != null && animator.layerCount > BowLegsLayer)
            {
                bowLegsWeight = 0f;
                animator.SetLayerWeight(BowLegsLayer, 0f);
            }
            bowTarget = null;
            playerAir.Reset();
            float speed = actor.LadderClimbSpeed;
            animator.SetFloat(ClimbDirection, LadderClimbAnimationRules.Direction(speed, profile.ClimbStillSpeed));
            animator.SetFloat(ClimbRate, 1f);
            CrossFade(EmptyState, ActionLayer, ClimbBlendSeconds);
            CrossFade(ClimbState, BaseLayer, ClimbBlendSeconds);
            baseState = Animator.StringToHash(ClimbState);
            ShowClimbHands(false);
        }

        // 사다리 위에서 무기를 바꾸면(활↔칼) 숨긴 손을 먼저 되돌리고, 다음 Update가 새 동작 묶음으로 오르기를 다시 시작한다.
        void ResetClimbPose()
        {
            if (!climbing) return;
            climbing = false;
            ShowClimbHands(true);
        }

        void ExitClimb()
        {
            climbing = false;
            ShowClimbHands(true);
            // 다음 UpdateBase가 이동·공중 자세로 섞어 돌아간다.
            baseState = 0;
            modelYaw = 0f;
            animator.transform.localRotation = Quaternion.identity;
        }

        // 사다리 클립은 몸 앞의 수직 사다리를 디딘다. 전투 몸통은 사다리 중심선에 있으므로 모델만 바깥으로 물리고, 내려오면 천천히 되돌린다.
        void UpdateClimbSetback()
        {
            Transform model = animator.transform;
            float goal = climbing && profile != null
                ? LadderClimbAnimationRules.ModelSetback(profile.ClimbReach, animator.humanScale, model.lossyScale.y, profile.ClimbSurfaceOffset)
                : 0f;
            if (goal == 0f && climbSetback == 0f) return;
            climbSetback = Mathf.MoveTowards(climbSetback, goal, ClimbSetbackSpeed * Time.deltaTime);
            Vector3 rest = model.parent != null ? model.parent.TransformPoint(modelRestLocal) : modelRestLocal;
            model.position = rest - actor.LadderFacing * climbSetback;
        }

        // 가로대를 잡는 손과 사다리 옆으로 튀어나오는 허리의 무기·방패를 숨기고, 내려오면 다시 보인다.
        void ShowClimbHands(bool show)
        {
            if (!show)
            {
                climbHiddenWeapon = weapon != null && weapon.gameObject.activeSelf ? weapon : null;
                if (climbHiddenWeapon != null) climbHiddenWeapon.gameObject.SetActive(false);
                climbHiddenShield = ShowsShield ? shield : null;
                if (climbHiddenShield != null) climbHiddenShield.SetActive(false);
                return;
            }
            if (climbHiddenWeapon != null) climbHiddenWeapon.gameObject.SetActive(true);
            if (climbHiddenShield != null) climbHiddenShield.SetActive(true);
            climbHiddenWeapon = null;
            climbHiddenShield = null;
        }

        // 사다리에 매달린 몸은 성벽 쪽 가로대를 본다. 전투 몸통 방향(플레이어 시선)과 관계없이 모델만 돌린다.
        void FaceLadder()
        {
            Vector3 facing = actor.LadderFacing;
            if (facing.sqrMagnitude < 0.0001f) return;
            Transform model = animator.transform;
            model.rotation = Quaternion.RotateTowards(model.rotation, Quaternion.LookRotation(facing, Vector3.up),
                ClimbTurnSpeed * Time.deltaTime);
        }

        /// <summary>
        /// 허리에 찬 무기를 뽑고 넣는다. 대상이 가깝거나 교전 중이면 뽑기 동작을 재생하고 손이 칼자루를 잡는 순간 손으로 옮긴다.
        /// 조용해진 뒤 일정 시간이 지나면 넣기 동작을 재생하고 손이 칼을 놓는 순간 허리로 옮긴다.
        /// </summary>
        void UpdateSheath(CharacterActor target, bool engaged, float deltaTime)
        {
            float distance = target != null ? Vector3.Distance(actor.transform.position, target.transform.position) : float.PositiveInfinity;
            if (sheathRule.Tick(deltaTime, WeaponSheathRule.WantsArmed(engaged, distance, profile.DrawDistance)))
            {
                bool draw = sheathRule.Armed;
                if (!profile.HasSheathMotion) MoveWeapon(draw);
                else
                {
                    CrossFade(draw ? UnsheatheState : SheatheState, ActionLayer, 0.1f);
                    weaponSwapToHand = draw;
                    weaponSwapAt = Time.time + (draw ? profile.UnsheatheGrabSeconds : profile.SheatheReleaseSeconds);
                    actionEndsAt = Time.time + Mathf.Max(0.1f, (draw ? profile.UnsheatheSeconds : profile.SheatheSeconds) - 0.1f);
                }
            }
            if (Time.time >= weaponSwapAt)
            {
                weaponSwapAt = float.PositiveInfinity;
                MoveWeapon(weaponSwapToHand);
            }
        }

        void MoveWeapon(bool toHand)
        {
            Transform parent = toHand ? weaponHand : sheath;
            if (weapon == null || parent == null) return;
            weapon.SetParent(parent, false);
            weapon.localPosition = weaponLocalPosition;
            weapon.localRotation = weaponLocalRotation;
        }

        CharacterActor AimTarget()
        {
            CharacterActor target = cues != null ? cues.AimTarget : null;
            if (target == null && ai != null) target = ai.Target;
            return target != null && target.isActiveAndEnabled ? target : null;
        }

        /// <summary>
        /// 활 클립은 몸을 옆으로 돌린 궁술 자세라, 상체만 따르면 허리가 꺾인다. 거의 서 있으면 다리도 활 자세를 따르게 한다(하체 레이어).
        /// 모델 방향 맞추기는 애니메이션이 끝난 뒤 <see cref="LateUpdate"/>에서 한다.
        /// </summary>
        void UpdateBowStance(CharacterActor target, float speed, float deltaTime)
        {
            bowTarget = bow.Phase != BowDrawPhase.Lowered ? target : null;
            if (animator.layerCount <= BowLegsLayer) return;
            bool groundedPose = !profile.PlayerLocomotion || (player != null && player.IsGrounded && !player.IsJumping
                && !player.IsCrouching && !player.IsMovementSuspended);
            float goal = bow.Phase != BowDrawPhase.Lowered && speed < BowStandSpeed && groundedPose ? 1f : 0f;
            bowLegsWeight = Mathf.MoveTowards(bowLegsWeight, goal, deltaTime / BowLegsBlendSeconds);
            animator.SetLayerWeight(BowLegsLayer, bowLegsWeight);
        }

        /// <summary>
        /// 활을 겨누는 동안 화살 선(시위 손→활 손)이 대상을 향하도록 모델만 돌린다(판정 무관). 활을 내리면 정면으로 돌아온다.
        /// 화살 선이 모델 정면에서 몇 도 돌아가 있는지(<see cref="aimOffset"/>)는 애니메이션이 적용된 실제 자세에서,
        /// 두 손이 화살 선에 맞춰진 순간(당긴 채 유지, 발사 첫 프레임)에만 재서 익힌다. 클립·블렌드·마스크와 관계없이 맞춰진다.
        /// </summary>
        void LateUpdate()
        {
            if (!dead) UpdateClimbSetback();
            if (climbing && !dead && animator.enabled) { FaceLadder(); return; }
            if (bow == null || dead || !animator.enabled || bowHand == null || stringHand == null) return;
            if (ai != null && ai.LodTier == AILodTier.Lod2 && !ai.InViewCone && !sampleAimNextFrame) return;
            if (bow.Phase == BowDrawPhase.Holding || sampleAimNextFrame)
            {
                sampleAimNextFrame = false;
                float measured = CharacterAnimationRules.AimOffset(animator.transform.forward, bowHand.position - stringHand.position);
                aimOffset = float.IsNaN(aimOffset) ? measured : Mathf.LerpAngle(aimOffset, measured, 0.5f);
            }
            float goal = 0f;
            if (AimPointOverride.HasValue && bow.Phase != BowDrawPhase.Lowered && !float.IsNaN(aimOffset))
                goal = CharacterAnimationRules.BowModelYaw(actor.transform.forward, AimPointOverride.Value - actor.transform.position, aimOffset);
            else if (bowTarget != null && bowTarget.isActiveAndEnabled && !float.IsNaN(aimOffset))
                goal = CharacterAnimationRules.BowModelYaw(actor.transform.forward, bowTarget.transform.position - actor.transform.position, aimOffset);
            modelYaw = Mathf.MoveTowardsAngle(modelYaw, goal, ModelTurnSpeed * Time.deltaTime);
            animator.transform.localRotation = Quaternion.Euler(0f, modelYaw, 0f);
        }

        // 활은 화살이 실제로 떠날 방향(포물선 발사 각, COMBAT-09)으로 기울인다(COMBAT-11). 대상까지의 직선이 아니다.
        // 화살과 같은 계산(CharacterActor 사격: AimPoint에서 대상 AimPoint로)이다. 사격마다 다른 조준 분산은 넣지 않는다.
        void UpdateAim(CharacterActor target, float deltaTime)
        {
            float pitch = 0f;
            if (bow != null && (target != null || AimPointOverride.HasValue))
            {
                CombatProfile combat = actor.Profile;
                Vector3 launch = ArrowBallistics.LaunchVelocity(actor.AimPoint, AimPointOverride ?? target.AimPoint,
                    combat.ProjectileSpeed, combat.ProjectileGravity);
                pitch = CharacterAnimationRules.BowPitchBlend(CharacterAnimationRules.PitchDegrees(launch),
                    profile.BowPitchDown, profile.BowPitchMiddle, profile.BowPitchUp);
            }
            animator.SetFloat(AimPitch, pitch, AimDamping, deltaTime);
        }

        // 방향 근접 공격(COMBAT-23): 누르는 동안 공격 동작을 휘두르기 직전 자세로 멈춰 둔 번호. 없으면 -1.
        int readyClip = -1;
        float readyPose;
        float readyFreezeAt = float.NegativeInfinity;
        const float ReadyBlendSeconds = 0.12f;
        bool hasActionSpeed;
        // 준비 자세에서 놓은 휘두르기는 닿는 순간까지 빠르게 돌리고, 그 뒤로는 무기 속도로 되돌린다.
        float swingSpeedResetAt = float.NegativeInfinity;
        float swingFollowSpeed = 1f;

        /// <summary>공격 준비 자세인지(COMBAT-23).</summary>
        public bool MeleeReady => readyClip >= 0;

        bool HasActionSpeed()
        {
            foreach (AnimatorControllerParameter parameter in animator.parameters)
                if (parameter.nameHash == ActionSpeed) return true;
            return false;
        }

        void SetActionSpeed(float value)
        {
            if (hasActionSpeed) animator.SetFloat(ActionSpeed, value);
        }

        /// <summary>
        /// 방향 근접 공격을 준비한다(COMBAT-23): <paramref name="clip"/> 공격 동작을 <paramref name="poseSeconds"/>(칼을 가장 뒤로 뺀 순간)에 멈춰 둔다.
        /// 놓으면(<see cref="CharacterActor.TrySwing"/>) 그 자세에서 이어서 휘두른다. 동작 속도 변수가 없는 묶음은 멈추지 않는다.
        /// </summary>
        public void HoldMeleeReady(int clip, float poseSeconds)
        {
            if (dead || profile == null || HoldsBow || bow != null || clip < 0 || clip >= profile.MeleeCount) return;
            hasActionSpeed = HasActionSpeed();
            if (!hasActionSpeed) return;
            if (!WeaponInHand) DrawWeaponNow();
            blockHitPlaying = false;
            lastAttackTime = Time.time;
            readyPose = Mathf.Clamp(poseSeconds, 0f, Mathf.Max(0f, profile.MeleeContactSeconds(clip) - 0.02f));
            // 동작 속도 변수는 모든 공격 상태가 함께 쓴다. 속도 0으로 섞으면 앞 동작과 섞기가 끝나지 않으므로,
            // 보통 속도로 섞어 준비 자세에 닿는 순간 멈춘다.
            float lead = Mathf.Min(ReadyBlendSeconds, readyPose);
            SetActionSpeed(1f);
            animator.CrossFadeInFixedTime(AttackState(clip), lead, ActionLayer, readyPose - lead);
            readyFreezeAt = Time.time + lead;
            if (lead <= 0f) SetActionSpeed(0f);
            swingSpeedResetAt = float.NegativeInfinity;
            readyClip = clip;
            actionEndsAt = float.PositiveInfinity;
        }

        /// <summary>준비를 풀고 손을 내린다(COMBAT-23: 방패를 들거나 맞거나 무기를 바꿀 때).</summary>
        public void CancelMeleeReady()
        {
            if (readyClip < 0) return;
            readyClip = -1;
            SetActionSpeed(1f);
            swingSpeedResetAt = float.NegativeInfinity;
            // 다음 Update가 막기 자세나 빈 상태로 되돌린다.
            actionEndsAt = Time.time;
        }

        // 벽에 튕긴 휘두르기(COMBAT-23): 맞는 동작을 짧게 보인다.
        void OnSwingBounced()
        {
            if (profile == null || dead) return;
            readyClip = -1;
            SetActionSpeed(1f);
            swingSpeedResetAt = float.NegativeInfinity;
            blockHitPlaying = false;
            animator.CrossFadeInFixedTime(HitState, 0.05f, ActionLayer, 0f);
            actionEndsAt = Time.time + profile.HitSeconds * 0.5f;
        }

        void OnAttack()
        {
            lastAttackTime = Time.time;
            if (profile == null || dead) return;
            float impactDelay = actor.Profile.ImpactDelay;
            if (bow == null && actor.IsSwinging && PlaySwing(actor.CurrentSwing, impactDelay)) return;
            if (bow != null)
            {
                BowDrawPhase before = bow.Phase;
                bow.Fire(impactDelay);
                if (bow.Phase != before) PlayBowPhase();
                animator.SetFloat(ActionSpeed, bow.PhaseSpeed);
                return;
            }
            // 무기를 허리에 찬 채 공격이 먼저 시작되면 뽑기 동작 없이 곧바로 손에 쥔다.
            if (!WeaponInHand) DrawWeaponNow();
            blockHitPlaying = false;
            int count = profile.MeleeCount;
            if (count == 0) return;
            SetActionSpeed(1f);
            swingSpeedResetAt = float.NegativeInfinity;
            // 공격 동작은 무작위로 고르되 바로 전 동작은 되풀이하지 않는다.
            int index = CharacterAnimationRules.PickOther(AnimationRandom, count, lastAttack);
            lastAttack = index;
            float clip = profile.MeleeClipSeconds(index);
            float start = CharacterAnimationRules.MeleeStartSeconds(profile.MeleeContactSeconds(index), impactDelay, clip);
            animator.CrossFadeInFixedTime(AttackState(index), 0.05f, ActionLayer, start);
            actionEndsAt = Time.time + Mathf.Max(0.1f, clip - start - 0.15f);
        }

        // 방향 근접 공격의 동작(COMBAT-23). 준비 자세가 같은 동작이면 거기서 이어 가고, 아니면 휘두르기 직전부터 재생한다.
        bool PlaySwing(MeleeSwing swing, float impactDelay)
        {
            int clip = swing.ClipIndex;
            if (clip < 0 || clip >= profile.MeleeCount) return false;
            if (!WeaponInHand) DrawWeaponNow();
            blockHitPlaying = false;
            float length = profile.MeleeClipSeconds(clip);
            float contact = profile.MeleeContactSeconds(clip);
            float hitAfter = Mathf.Max(0f, impactDelay) / swing.Speed;
            if (readyClip == clip)
            {
                // 준비 자세에서 이어 휘두른다. 닿는 순간이 실제 타격과 맞도록 그때까지만 빠르게 돌린다.
                readyFreezeAt = float.NegativeInfinity;
                SetActionSpeed(MeleeSwingRules.ReleasePlaybackSpeed(contact, readyPose, impactDelay, swing.Speed));
                swingSpeedResetAt = Time.time + hitAfter;
                swingFollowSpeed = swing.Speed;
            }
            else
            {
                float start = CharacterAnimationRules.MeleeStartSeconds(contact, impactDelay, length);
                animator.CrossFadeInFixedTime(AttackState(clip), 0.05f, ActionLayer, start);
                SetActionSpeed(swing.Speed);
                swingSpeedResetAt = float.NegativeInfinity;
            }
            readyClip = -1;
            lastAttack = clip;
            actionEndsAt = Time.time + hitAfter + Mathf.Max(0.1f, (length - contact - 0.15f) / swing.Speed);
            return true;
        }

        void OnHit()
        {
            // 사다리에 매달린 동안은 가로대를 놓는 맞는 동작을 보이지 않는다(번쩍임만, ART-11).
            if (profile == null || dead || climbing) return;
            // 맞으면 준비한 공격이 풀린다(COMBAT-23, 배너로드식). 맞는 동작을 보인다.
            if (readyClip >= 0)
            {
                readyClip = -1;
                SetActionSpeed(1f);
                swingSpeedResetAt = float.NegativeInfinity;
                actionEndsAt = float.NegativeInfinity;
            }
            // 공격·활 동작 중에는 끊지 않는다(번쩍임은 PlaceholderCombatView가 따로 보여 준다).
            // 방패가 깨진 타격이면 막기 동작을 이어 가지 않고 맞는 동작을 보인다.
            if ((Time.time < actionEndsAt && (!blockHitPlaying || WantsBlock)) || (bow != null && bow.Phase != BowDrawPhase.Lowered)) return;
            blockHitPlaying = false;
            animator.CrossFadeInFixedTime(HitState, 0.05f, ActionLayer, 0f);
            actionEndsAt = Time.time + profile.HitSeconds * 0.8f;
        }

        // 패리당한 경직(COMBAT-22): 하던 공격 동작을 끊고 맞는 동작을 보인다.
        void OnStaggered()
        {
            if (profile == null || dead || climbing) return;
            readyClip = -1;
            SetActionSpeed(1f);
            swingSpeedResetAt = float.NegativeInfinity;
            blockHitPlaying = false;
            animator.CrossFadeInFixedTime(HitState, 0.05f, ActionLayer, 0f);
            actionEndsAt = Time.time + profile.HitSeconds * 0.8f;
        }

        void PlayBowPhase()
        {
            switch (bow.Phase)
            {
                case BowDrawPhase.Drawing: CrossFade(BowLoadState, ActionLayer, 0.1f); break;
                case BowDrawPhase.Holding: CrossFade(BowHoldState, ActionLayer, 0.1f); break;
                case BowDrawPhase.Releasing:
                    // 발사 직전 자세(두 손이 화살 선에 있음)로 조준 각도를 잰다.
                    sampleAimNextFrame = true;
                    CrossFade(BowReleaseState, ActionLayer, 0.05f);
                    break;
                default: CrossFade(EmptyState, ActionLayer, 0.3f); break;
            }
        }

        void CrossFade(string state, int layer, float seconds) => animator.CrossFadeInFixedTime(state, seconds, layer);

        void OnDeath()
        {
            if (!PlaysDeath)
            {
                // 사망 동작이 없는 묶음(비행 적)은 현재 자세로 멈추고, 눕히기는 PlaceholderCombatView가 맡는다.
                animator.enabled = false;
                return;
            }
            dead = true;
            // 사다리에서 죽으면 숨긴 무기를 다시 보이고 사망 동작으로 넘어간다(무기는 아래에서 떨어뜨린다, ART-11).
            if (climbing)
            {
                climbing = false;
                ShowClimbHands(true);
            }
            // 죽을 때마다 사망 동작을 무작위로 고른다.
            int variant = AnimationRandom.NextInt(profile.DeathCount);
            animator.CrossFadeInFixedTime(DeathState(variant), 0.1f, BaseLayer);
            animator.CrossFadeInFixedTime(EmptyState, 0.1f, ActionLayer);
            // 허리에 차고 있던 무기는 그대로 두고, 손에 쥔 무기만 떨어뜨린다.
            if (WeaponInHand) dropWeaponAt = Time.time + WeaponDropDelay;
        }

        /// <summary>
        /// 무기를 손에서 떼어 바닥에 눕힌다. 손 뼈에 붙은 채면 쓰러진 뒤 손 방향대로 무기가 서 버린다.
        /// 무기 메쉬는 긴 축이 Y, 얇은 축이 X라 X를 위로, Y를 지금 무기가 향한 수평 방향으로 둔다.
        /// </summary>
        void DropWeapon()
        {
            dropWeaponAt = float.PositiveInfinity;
            if (weapon == null) return;
            Vector3 along = CharacterAnimationRules.FlatDirection(weapon.up, actor.transform.right);
            Vector3 position = weapon.position;
            position.y = actor.transform.position.y + 0.03f;
            weapon.SetParent(transform, true);
            weapon.SetPositionAndRotation(position, Quaternion.LookRotation(Vector3.Cross(Vector3.up, along), along));
        }
    }
}
