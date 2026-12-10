using System;
using System.Collections.Generic;
using ProjectNeo.Characters;
using ProjectNeo.Stats;
using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>플레이어와 영웅이 공유하는 전투 몸통. 입력과 외형은 별도 컴포넌트다.</summary>
    public sealed class CharacterActor : MonoBehaviour
    {
        [SerializeField] HeroDefinition definition;
        [SerializeField] SoldierDefinition soldierDefinition;
        [SerializeField] CombatProfile profile;
        [SerializeField] CombatTeam team = CombatTeam.Allied;
        static readonly List<CharacterActor> activeActors = new List<CharacterActor>();
        readonly List<IInterruptibleAction> interruptibleActions = new List<IInterruptibleAction>();
        float cooldown;
        float impactRemaining;
        bool pendingImpact;
        bool resolvingImpact;
        // 장착한 무기의 공격 데이터와, 그 값을 몸통 프로필에 합친 사본(COMBAT-19). 무기가 바뀔 때만 다시 만든다.
        WeaponAttackProfile weaponAttack;
        CombatProfile weaponProfile;
        CombatProfile weaponProfileBody;
        CharacterActor attackTarget;
        bool targetedAttack;
        // 유닛이 아닌 지점(충돌체 없는 수성 무기 등)을 노린 공격(SIEGE-32). 판정 때 피해 대신 콜백을 부른다.
        bool pointAttack;
        Vector3 pointAim;
        float pointStopRadius;
        Action pointImpact;
        // 방향 근접 공격(COMBAT-23, 플레이어). 판정 때 모양 안의 적을 모두 때린다.
        bool swingAttack;
        MeleeSwing swing;
        float recoilRemaining;
        static readonly List<CharacterActor> swingTargets = new List<CharacterActor>();
        public Character Character { get; private set; }
        /// <summary>잡졸이면 그 정의. 영웅이면 null이다.</summary>
        public SoldierDefinition SoldierDefinition => soldierDefinition;
        public StatSheet Stats { get; private set; }
        public Health Health { get; private set; }
        /// <summary>
        /// 지금 쓰는 전투 프로필. 장착한 무기에 공격 데이터가 있으면 공격 값은 그 무기를 따른다(COMBAT-19, <see cref="WeaponAttackRules"/>).
        /// 시작한 공격은 판정까지 같은 값을 쓰고, 그 사이 바꾼 무기는 다음 공격부터 적용된다.
        /// </summary>
        public CombatProfile Profile
        {
            get
            {
                if (profile == null) return null;
                WeaponAttackProfile attack = pendingImpact || resolvingImpact
                    ? weaponAttack : WeaponAttackRules.Select(Character);
                if (attack == null)
                {
                    weaponAttack = null;
                    return profile;
                }
                if (weaponProfile == null || attack != weaponAttack || weaponProfileBody != profile)
                {
                    DestroyWeaponProfile();
                    weaponProfile = CombatProfile.CreateWithAttack(profile, attack);
                    weaponProfileBody = profile;
                }
                weaponAttack = attack;
                return weaponProfile;
            }
        }
        public CombatTeam Team => team;
        public Collider Body { get; private set; }
        /// <summary>공중 유닛이면 그 몸통 상태. 땅 유닛은 null이다.</summary>
        public AirborneBody Airborne { get; private set; }
        public Vector3 AimPoint => transform.position + Vector3.up * (CurrentHeight * 0.5f);
        /// <summary>지금 키. 웅크렸으면 <see cref="CombatProfile.CrouchHeightRatio"/>만큼 낮다(COMBAT-10).</summary>
        public float CurrentHeight => profile.Height * (IsCrouched ? profile.CrouchHeightRatio : 1f);
        /// <summary>성가퀴 뒤에 웅크려 있는지(COMBAT-10). 판정 몸통과 조준점이 낮아진다.</summary>
        public bool IsCrouched { get; private set; }
        /// <summary>다음 공격까지 남은 시간(초).</summary>
        public float CooldownRemaining => cooldown;
        public bool IsAttacking => pendingImpact;
        float staggerRemaining;
        /// <summary>패리당해 경직된 중인지(COMBAT-22). 경직 중에는 공격하지 못하고, AI는 멈춰 선다.</summary>
        public bool IsStaggered => staggerRemaining > 0f;
        public float StaggerRemaining => staggerRemaining;
        /// <summary>지금 판정을 기다리는 공격이 방향 근접 공격인지(COMBAT-23). 외형이 방향 동작을 고른다.</summary>
        public bool IsSwinging => pendingImpact && swingAttack;
        /// <summary>마지막으로 시작한 방향 근접 공격(COMBAT-23).</summary>
        public MeleeSwing CurrentSwing => swing;
        /// <summary>휘두르기가 벽에 튕겨 움찔하는 중인지(COMBAT-23). 그동안 공격하지 못한다.</summary>
        public bool IsRecoiling => recoilRemaining > 0f;
        public bool IsOnLadder { get; private set; }
        /// <summary>적중 효과의 이동불가. 공격 경직과 별개이며 이동 처리만 읽는다.</summary>
        public bool IsMovementLocked { get; internal set; }
        /// <summary>사다리에서 오르내리는 세로 속도(m/s, 위 +). 밀리거나 멈추면 0. 외형 전용(ART-11).</summary>
        public float LadderClimbSpeed { get; private set; }
        /// <summary>사다리에 매달린 몸이 바라볼 수평 방향(성벽 쪽). 외형 전용(ART-11).</summary>
        public Vector3 LadderFacing { get; private set; }
        /// <summary>사다리 이동 부품이 매 프레임 알려 준다. 판정에는 쓰지 않는다(ART-11).</summary>
        public void SetLadderClimb(float verticalSpeed, Vector3 facing)
        {
            LadderClimbSpeed = verticalSpeed;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.0001f) LadderFacing = facing.normalized;
        }
        public void SetOnLadder(bool value)
        {
            IsOnLadder = value;
            LadderClimbSpeed = 0f;
            if (!value) return;
            pendingImpact = false;
            // 웅크린 채 사다리에 오르지 않는다(COMBAT-10). 사다리 중에는 AI의 웅크리기 판단이 돌지 않는다.
            SetCrouched(false);
        }
        /// <summary>지금 하는 일로 위협 종류를 알려 주는 판단(COMBAT-14). 공성 적의 판단이 스스로 등록한다. 없으면 null.</summary>
        public ITargetThreatSource ThreatSource { get; set; }
        /// <summary>보스인지(COMBAT-17). 원거리 유닛은 보스에게 화력을 나누지 않고 계속 집중해서 쏜다. <c>BossUnit</c>이 켠다.</summary>
        public bool IsBoss { get; set; }
        /// <summary>프로필 대신 쓰는 공격 경직(COMBAT-21, 보스). 0이면 프로필 값을 쓴다.</summary>
        public float StaggerPowerOverride { get; set; }
        /// <summary>이 유닛의 공격 경직.</summary>
        public float StaggerPower => StaggerPowerOverride > 0f ? StaggerPowerOverride : Profile != null ? Profile.StaggerPower : 0f;
        /// <summary>원거리 유닛이 대상을 고를 때 보는 위협 종류(COMBAT-14).</summary>
        public TargetThreat Threat => RangedTargetPriorityRules.Classify(IsOnLadder,
            ThreatSource != null ? ThreatSource.Threat : TargetThreat.None,
            profile != null && Profile.AttackKind == AttackKind.Projectile);
        public static IReadOnlyList<CharacterActor> ActiveActors => activeActors;
        /// <summary>활성 유닛 목록이 바뀌거나 위치가 바뀔 때 증가하는 변경 번호(PERF-ai-spatial-grid).</summary>
        public static int RegistryRevision { get; private set; }
        /// <summary>원거리 탄퍼짐에 쓰는 난수(COMBAT-09). 테스트는 고정 난수로 바꿔 끼운다.</summary>
        public static Core.IRandomSource ShotRandom { get; set; } = new Core.SeededRandom(Environment.TickCount);
        public event Action AttackStarted;
        public event Action HitReceived;
        public event Action<CharacterActor> HitReceivedFrom;
        public event Action<IInterruptibleAction, float> ActionInterrupted;
        /// <summary>경직이 걸릴 때(COMBAT-22). 외형이 맞는 동작을 보인다.</summary>
        public event Action Staggered;
        /// <summary>방향 근접 공격이 벽·성가퀴에 튕겼을 때(COMBAT-23).</summary>
        public event Action SwingBounced;
        public event Action Died;

        public void RegisterInterruptible(IInterruptibleAction action)
        {
            if (action != null && !interruptibleActions.Contains(action)) interruptibleActions.Add(action);
        }

        public void UnregisterInterruptible(IInterruptibleAction action) => interruptibleActions.Remove(action);

        public void Configure(HeroDefinition hero, CombatProfile combatProfile, CombatTeam combatTeam = CombatTeam.Allied)
        {
            definition = hero;
            soldierDefinition = null;
            profile = BodyOf(combatProfile);
            team = combatTeam;
        }

        public void Configure(SoldierDefinition soldier, CombatProfile combatProfile, CombatTeam combatTeam = CombatTeam.Allied)
        {
            definition = null;
            soldierDefinition = soldier;
            profile = BodyOf(combatProfile);
            team = combatTeam;
        }

        // Profile로 얻은 합친 사본을 다시 넣어도 원래 몸통 프로필을 쓴다(COMBAT-19).
        CombatProfile BodyOf(CombatProfile value) =>
            value != null && value == weaponProfile ? weaponProfileBody : value;

        public void SetTeam(CombatTeam combatTeam)
        {
            team = combatTeam;
            RegistryRevision++;
        }

        /// <summary>
        /// 웅크리거나 일어난다(COMBAT-10). 캡슐 판정 몸통을 발을 고정한 채 키 비율만큼 줄이고 되돌린다.
        /// 플레이어 몸통(CharacterController)은 플레이어 입력이 따로 맡으므로 건드리지 않는다.
        /// </summary>
        public void SetCrouched(bool value)
        {
            if (IsCrouched == value || profile == null) return;
            IsCrouched = value;
            if (Body is CapsuleCollider capsule)
            {
                float height = CurrentHeight;
                capsule.height = height;
                capsule.center = Vector3.up * (height * 0.5f);
            }
        }

        void Awake()
        {
            if ((definition == null && soldierDefinition == null) || profile == null)
            {
                Debug.LogError("CharacterActor needs a hero or soldier definition and combat profile.", this);
                enabled = false;
                return;
            }
            if (definition != null)
            {
                Character = new Character(definition);
                Stats = Character.Stats;
            }
            else Stats = soldierDefinition.CreateStats();
            Health = new Health(Stats);
            Health.Died += OnDied;
            Body = GetComponent<Collider>();
            Airborne = GetComponent<AirborneBody>();
        }

        void OnEnable()
        {
            if (Health != null && !Health.IsDead && !activeActors.Contains(this))
            {
                activeActors.Add(this);
                RegistryRevision++;
            }
        }

        void OnDisable()
        {
            if (activeActors.Remove(this)) RegistryRevision++;
            pendingImpact = false;
            DirectedAttack = null;
            SetCrouched(false);
        }

        public bool IsEnemy(CharacterActor other) => other != null && other != this
            && other.isActiveAndEnabled && other.gameObject.scene == gameObject.scene
            && other.Health != null && !other.Health.IsDead && other.Team != Team;

        public bool CanAttack(CharacterActor target)
        {
            if (IsOnLadder || Health == null || Health.IsDead || !IsEnemy(target)) return false;
            Vector3 direction = target.transform.position - transform.position;
            direction.y = 0f;
            return Vector3.Angle(transform.forward, direction) <= Profile.AttackHalfAngle
                && CombatPhysics.IsInRange(this, target) && CombatPhysics.HasClearShot(this, target);
        }

        void Update()
        {
            if (Health == null || Health.IsDead) return;
            cooldown = Mathf.Max(0f, cooldown - Time.deltaTime);
            if (staggerRemaining > 0f) staggerRemaining = Mathf.Max(0f, staggerRemaining - Time.deltaTime);
            if (recoilRemaining > 0f) recoilRemaining = Mathf.Max(0f, recoilRemaining - Time.deltaTime);
            if (!pendingImpact) return;
            impactRemaining -= Time.deltaTime;
            if (impactRemaining > 0f) return;
            // 판정 중에도 공격을 시작한 무기 값을 쓴다(COMBAT-19).
            resolvingImpact = true;
            pendingImpact = false;
            try { ResolveImpact(); }
            finally { resolvingImpact = false; DirectedAttack = null; }
        }

        public bool TryAttack(CharacterActor target = null)
        {
            if (IsOnLadder || Health == null || Health.IsDead || pendingImpact || cooldown > 0f || IsStaggered) return false;
            if (target != null && !CanAttack(target)) return false;
            if (Profile.AttackKind == AttackKind.Projectile && Profile.ProjectilePrefab == null) return false;
            float speed = Stats.GetValue(StatType.AttackSpeed);
            if (speed <= 0f) return false;
            if (target != null && AttackGate != null && !AttackGate.Allows(target)) return false;
            cooldown = Mathf.Max(1f / speed, Profile.ImpactDelay);
            impactRemaining = Profile.ImpactDelay;
            pendingImpact = true;
            attackTarget = target;
            targetedAttack = target != null;
            ClearPointAttack();
            swingAttack = false;
            AttackStarted?.Invoke();
            return true;
        }

        /// <summary>
        /// 방향 근접 공격을 시작한다(COMBAT-23, 플레이어). 동작 속도 배율만큼 선딜레이와 공격 간격이 줄고,
        /// 판정 때 그 방향 모양 안의 적을 모두 때린다. 근접 무기를 들었을 때만 된다.
        /// </summary>
        public bool TrySwing(MeleeSwing value)
        {
            if (IsOnLadder || Health == null || Health.IsDead || pendingImpact || cooldown > 0f || IsStaggered || IsRecoiling) return false;
            if (Profile.AttackKind != AttackKind.Melee) return false;
            float speed = Stats.GetValue(StatType.AttackSpeed);
            if (speed <= 0f) return false;
            float delay = Profile.ImpactDelay / value.Speed;
            cooldown = Mathf.Max(1f / (speed * value.Speed), delay);
            impactRemaining = delay;
            pendingImpact = true;
            attackTarget = null;
            targetedAttack = false;
            ClearPointAttack();
            swing = value;
            swingAttack = true;
            AttackStarted?.Invoke();
            return true;
        }

        /// <summary>이 방향 근접 공격이 <paramref name="target"/>에 닿는지(모양·길이·가림, COMBAT-23).</summary>
        public bool SwingReaches(CharacterActor target, MeleeSwing value)
        {
            if (IsOnLadder || Health == null || Health.IsDead || !IsEnemy(target)) return false;
            Vector3 toTarget = target.transform.position - transform.position;
            Vector3 forward = transform.forward;
            return MeleeSwingRules.InShape(forward.x, forward.z, toTarget.x, toTarget.z, value.HalfAngle)
                && CombatPhysics.IsInRange(this, target, value.ReachMultiplier) && CombatPhysics.HasClearShot(this, target);
        }

        void ResolveSwing(MeleeSwing value)
        {
            if (value.BounceRecoilSeconds > 0f && MeleeSwingObstruction.IsBlocked(this, value))
            {
                recoilRemaining = value.BounceRecoilSeconds;
                cooldown = Mathf.Max(cooldown, recoilRemaining);
                SwingBounced?.Invoke();
                return;
            }
            // 맞은 대상이 죽으면 활성 목록이 바뀌므로 먼저 모은다.
            swingTargets.Clear();
            foreach (CharacterActor target in activeActors)
                if (SwingReaches(target, value)) swingTargets.Add(target);
            float attack = Stats.GetValue(StatType.Attack);
            foreach (CharacterActor target in swingTargets)
            {
                Vector3 toward = target.transform.position - transform.position;
                toward.y = 0f;
                Vector3 velocity = value.Velocity;
                velocity.y = 0f;
                float closing = toward.sqrMagnitude > 1e-6f ? Vector3.Dot(velocity, toward.normalized) : 0f;
                float multiplier = value.DamageMultiplier * MeleeSwingRules.ApproachMultiplier(closing, value.ApproachFullSpeed, value.ApproachMaxBonus);
                target.ReceiveDamage(DamageRules.Calculate(attack * multiplier, target.Stats.GetValue(StatType.Defense), Profile.MinimumDamage), this, melee: true);
            }
            swingTargets.Clear();
        }

        /// <summary>
        /// 유닛이 아닌 지점을 노려 공격한다(SIEGE-32, 비행 적이 대포를 칠 때). 공격 속도·선딜레이는 유닛 공격과 같다.
        /// 판정 때 근접이면 바로 <paramref name="impact"/>를 부르고, 원거리면 퍼짐 없이 <paramref name="aimPoint"/>로
        /// 발사체를 날려 그것이 멈출 때(지점 <paramref name="stopRadius"/> 안에 들어오거나 무엇에든 닿거나 수명이 다할 때) 부른다.
        /// 발사체는 유닛에게 피해를 주지 않는다. 판정 전에 죽거나 끊기면 부르지 않는다.
        /// </summary>
        public bool TryAttackPoint(Vector3 aimPoint, float stopRadius, Action impact)
        {
            if (IsOnLadder || Health == null || Health.IsDead || pendingImpact || cooldown > 0f || IsStaggered) return false;
            if (Profile.AttackKind == AttackKind.Projectile && Profile.ProjectilePrefab == null) return false;
            float speed = Stats.GetValue(StatType.AttackSpeed);
            if (speed <= 0f) return false;
            cooldown = Mathf.Max(1f / speed, Profile.ImpactDelay);
            impactRemaining = Profile.ImpactDelay;
            pendingImpact = true;
            attackTarget = null;
            targetedAttack = false;
            swingAttack = false;
            pointAttack = true;
            pointAim = aimPoint;
            pointStopRadius = Mathf.Max(0f, stopRadius);
            pointImpact = impact;
            AttackStarted?.Invoke();
            return true;
        }

        /// <summary>
        /// 조준 지점으로 바로 쏜다(COMBAT-20, 플레이어 활). 대상을 고르지 않고 <paramref name="aim"/> 둘레
        /// <paramref name="spread"/>도 안으로, 무기 화살 속도에 <paramref name="speedRatio"/>를 곱해 날린다.
        /// 공격 간격은 다른 공격과 같고, 투사체 무기를 들었을 때만 쏜다.
        /// </summary>
        public bool TryShootAt(Vector3 aim, float speedRatio, float spread)
        {
            if (IsOnLadder || Health == null || Health.IsDead || pendingImpact || cooldown > 0f || IsStaggered) return false;
            CombatProfile shot = Profile;
            if (shot.AttackKind != AttackKind.Projectile || shot.ProjectilePrefab == null) return false;
            float attackSpeed = Stats.GetValue(StatType.AttackSpeed);
            if (attackSpeed <= 0f) return false;
            cooldown = 1f / attackSpeed;
            AttackStarted?.Invoke();
            Vector3 landing = AimSpreadRules.Apply(AimPoint, aim, spread, ShotRandom);
            Vector3 launch = ArrowBallistics.LaunchVelocity(AimPoint, landing, shot.ProjectileSpeed * Mathf.Clamp01(speedRatio), shot.ProjectileGravity);
            GameObject arrow = Instantiate(shot.ProjectilePrefab, AimPoint, Quaternion.LookRotation(launch));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(arrow, gameObject.scene);
            arrow.GetComponent<CombatProjectile>().Launch(this, Stats.GetValue(StatType.Attack), launch);
            return true;
        }

        void ClearPointAttack()
        {
            pointAttack = false;
            pointImpact = null;
        }

        void ResolvePointImpact()
        {
            Action impact = pointImpact;
            ClearPointAttack();
            if (Profile.AttackKind == AttackKind.Melee)
            {
                impact?.Invoke();
                return;
            }
            Vector3 launch = ArrowBallistics.LaunchVelocity(AimPoint, pointAim, Profile.ProjectileSpeed, Profile.ProjectileGravity);
            GameObject shot = Instantiate(Profile.ProjectilePrefab, AimPoint, Quaternion.LookRotation(launch));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(shot, gameObject.scene);
            shot.GetComponent<CombatProjectile>().LaunchAtPoint(this, launch, pointAim, pointStopRadius, impact);
        }

        void ResolveImpact()
        {
            if (pointAttack) { ResolvePointImpact(); return; }
            if (swingAttack)
            {
                swingAttack = false;
                ResolvingSwing = true;
                try { ResolveSwing(swing); }
                finally { ResolvingSwing = false; }
                return;
            }
            // 입력 공격은 판정 시 전방 대상을 찾는다. AI의 지정 대상은 중간에 바꾸지 않는다.
            CharacterActor nearest = attackTarget;
            float nearestDistance = float.PositiveInfinity;
            if (!targetedAttack)
            {
                foreach (CharacterActor target in activeActors)
                {
                    if (!CanAttack(target)) continue;
                    float distance = (target.Body.ClosestPoint(AimPoint) - AimPoint).sqrMagnitude;
                    if (distance >= nearestDistance) continue;
                    nearest = target;
                    nearestDistance = distance;
                }
            }
            if (!CanAttack(nearest)) return;
            float attack = Stats.GetValue(StatType.Attack);
            if (Profile.AttackKind == AttackKind.Melee)
                nearest.ReceiveDamage(DamageRules.Calculate(attack, nearest.Stats.GetValue(StatType.Defense), Profile.MinimumDamage), this, melee: true);
            else
            {
                // 몸 가운데가 가려졌으면 보이는 위쪽 몸통을 겨눈다(SIEGE-10, 낮은 난간 뒤 수비병).
                CombatPhysics.TryGetShotPoint(this, nearest, out Vector3 aimAt);
                // 조준점 둘레로 흩어진 지점을 낮은 포물선으로 노린다(COMBAT-09). 움직이는 대상의 앞을 노리지는 않는다.
                Vector3 landing = AimSpreadRules.Apply(AimPoint, aimAt, Stats.GetValue(StatType.AimSpread), ShotRandom);
                Vector3 launch = ArrowBallistics.LaunchVelocity(AimPoint, landing, Profile.ProjectileSpeed, Profile.ProjectileGravity);
                GameObject shot = Instantiate(Profile.ProjectilePrefab, AimPoint, Quaternion.LookRotation(launch));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(shot, gameObject.scene);
                shot.GetComponent<CombatProjectile>().Launch(this, attack, launch);
            }
            attackTarget = null;
        }

        /// <summary>받는 피해를 먼저 거르는 방어(COMBAT-21 플레이어 방패, COMBAT-24 보스 방향 막기). 없으면 null.</summary>
        public IDamageGuard Guard { get; set; }

        /// <summary>대상을 정한 공격을 시작하기 직전에 묻는 관문(COMBAT-24 보스 준비 자세). 없으면 null.</summary>
        public IAttackGate AttackGate { get; set; }

        /// <summary>
        /// 판정을 기다리는 공격의 방향(COMBAT-24, 공격자 기준). 방향 공격이 아니면 null이고 판정이 끝나면 비워진다.
        /// 플레이어 방패는 이 방향과 막는 방향이 맞아야 막는다.
        /// </summary>
        public MeleeDirection? DirectedAttack { get; set; }

        /// <summary>들고 준비 중인 방향 근접 공격(COMBAT-23·24, 플레이어). 준비 중이 아니면 null. 보스가 읽는다.</summary>
        public MeleeDirection? ReadiedSwing { get; set; }

        /// <summary>방향 근접 공격(<see cref="TrySwing"/>)의 판정 중인지. 이때 <see cref="CurrentSwing"/>이 맞힌 공격이다.</summary>
        public bool ResolvingSwing { get; private set; }

        /// <param name="melee">근접 공격의 타격인지. 플레이어 방패는 근접 공격만 패리한다(COMBAT-22).</param>
        public void ReceiveDamage(float damage, CharacterActor attacker = null, bool melee = false)
        {
            if (Guard != null) damage = Guard.FilterDamage(damage, attacker, melee);
            if (Health != null && Health.TakeDamage(damage) > 0f)
            {
                HitReceived?.Invoke();
                HitReceivedFrom?.Invoke(attacker);
                EvaluateInterrupts(attacker != null ? attacker.StaggerPower : 0f);
            }
        }

        /// <summary>피해 없이 경직만 건다(COMBAT-06 스킬). 강인도보다 강하면 진행 중인 행동이 끊긴다.</summary>
        public void ApplyStagger(float power)
        {
            if (Health == null || Health.IsDead || power <= 0f) return;
            EvaluateInterrupts(power);
        }

        /// <summary>
        /// 패리당해 <paramref name="seconds"/>초 경직된다(COMBAT-22). 하던 공격은 판정 전에 취소된다.
        /// 보스는 경직되지 않는다. 이미 경직 중이면 남은 시간이 더 긴 쪽을 쓴다.
        /// </summary>
        public bool BeginStagger(float seconds)
        {
            if (IsBoss || Health == null || Health.IsDead || seconds <= 0f) return false;
            staggerRemaining = Mathf.Max(staggerRemaining, seconds);
            pendingImpact = false;
            DirectedAttack = null;
            attackTarget = null;
            ClearPointAttack();
            Staggered?.Invoke();
            return true;
        }

        void EvaluateInterrupts(float incomingStagger)
        {
            for (int i = interruptibleActions.Count - 1; i >= 0; i--)
            {
                if (i >= interruptibleActions.Count) continue;
                IInterruptibleAction action = interruptibleActions[i];
                if (action == null || !ActionInterruptRules.ShouldInterrupt(action.InterruptPoise, incomingStagger)) continue;
                action.InterruptAction();
                ActionInterrupted?.Invoke(action, incomingStagger);
            }
        }

        void OnDied()
        {
            pendingImpact = false;
            DirectedAttack = null;
            ReadiedSwing = null;
            staggerRemaining = 0f;
            recoilRemaining = 0f;
            SetCrouched(false);
            if (activeActors.Remove(this)) RegistryRevision++;
            foreach (Collider body in GetComponents<Collider>()) body.enabled = false;
            Died?.Invoke();
        }

        // 날아가던 화살이 지운 사본을 들고 있어도 직렬화된 C# 값만 읽으므로 안전하다.
        void DestroyWeaponProfile()
        {
            if (weaponProfile == null) return;
            if (Application.isPlaying) Destroy(weaponProfile);
            else DestroyImmediate(weaponProfile);
            weaponProfile = null;
        }

        void OnDestroy()
        {
            DestroyWeaponProfile();
            if (Health == null) return;
            Health.Died -= OnDied;
            Health.Dispose();
        }
    }
}
