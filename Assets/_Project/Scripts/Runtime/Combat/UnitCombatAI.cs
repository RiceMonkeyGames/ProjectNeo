using System.Collections.Generic;
using ProjectNeo.Stats;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Combat
{
    /// <summary>유닛 하나가 지금 따르는 행동 방식. 부대 지시가 이 값을 정한다.</summary>
    public enum UnitDirective
    {
        Engage = 0, // 가까운 적을 찾아 쫓아가 싸운다. 적이 없으면 그 자리에서 기다린다.
        Hold = 1,   // 자리를 지킨다. 닿는 적은 공격하고, 근접은 자리 주변(반경 안)의 적에게 다가가 싸운 뒤 돌아온다.
        Move = 2,   // 적을 무시하고 목적지로 간다. 도착하면 Hold가 된다.
    }

    /// <summary>
    /// 공통 추격·공격과 지시별 행동. 성벽별 적 행동 조합은 후속 단계다.
    /// 세부 행동은 이 유닛이 가진 도우미가 맡는다(TOOL-split-combat-siege-files): 대상 찾기 <see cref="UnitTargetFinder"/>,
    /// 중지 임무 <see cref="UnitHoldDutyRunner"/>, 크레넬 옮기기 <see cref="UnitCrenelMover"/>, 마치콜레이션 구멍
    /// <see cref="UnitOpeningUser"/>, 근접 자리 <see cref="UnitMeleeApproach"/>, 근접 위협 후퇴 <see cref="UnitRangedFallback"/>,
    /// Flow Field 전진 <see cref="UnitFlowFieldEngage"/>.
    /// </summary>
    [RequireComponent(typeof(CharacterActor), typeof(NavMeshAgent))]
    public sealed class UnitCombatAI : MonoBehaviour
    {
        [SerializeField] UnitAISettings settings;
        CharacterActor actor;
        NavMeshAgent agent;
        NavMeshPath path;
        float decisionRemaining;
        bool destinationPending;
        float advanceRepathRemaining;
        readonly MoveStallTracker stall = new MoveStallTracker();
        bool returningToPost;
        bool advancePathRetryPending;
        float targetLockRemaining;
        CharacterActor retaliatingTarget;
        bool suppressRetaliation;
        float coverCheckRemaining;
        bool behindCover;
        RangedBlockAction blockAction = RangedBlockAction.Attack;
        // 사선 캐시(PERF-ai-query-budget): 판단 주기마다, 대상이 바뀔 때, 또는 실제 공격 직전에만 갱신한다.
        bool hasClearShotCached = true;
        bool clearShotDirty = true;
        readonly List<CharacterActor> spatialCandidates = new List<CharacterActor>(64);
        public static readonly AIDecisionScheduler Scheduler = new AIDecisionScheduler();
        // 대규모 전투 3단계 AI LOD(PERF-ai-lod).
        AILodTier lodTier = AILodTier.Lod0;
        bool inViewCone = true;
        float lodCheckRemaining;
        // 분대 단위 대기 슬립(PERF-siege-ai-scale): 분대 전체 바운딩 범위 안에 적이 없으면 Hold 탐색을 건너뛴다.
        bool squadNeighborhoodClear;
        public void SetSquadNeighborhoodClear(bool clear) => squadNeighborhoodClear = clear;
        public bool IsSquadNeighborhoodClear => squadNeighborhoodClear;
        // 원거리(LOD 2) 하이브리드 Flow Field 이동(PERF-ai-flow-field).
        readonly UnitFlowFieldEngage flowField = new UnitFlowFieldEngage();
        public bool IsUsingFlowField => flowField.IsActive;
        // 자리 방향(COMBAT-14). 대형이 바라볼 방향이나 자리를 받은 때의 방향(도). 없으면 돌지 않는다.
        float? postFacing;
        // 근접 위협 후퇴(COMBAT-14).
        readonly UnitRangedFallback fallback = new UnitRangedFallback();
        float threatRecheckRemaining;
        readonly UnitTargetFinder targets = new UnitTargetFinder();
        readonly UnitHoldDutyRunner holdDuty = new UnitHoldDutyRunner();
        readonly UnitCrenelMover crenel = new UnitCrenelMover();
        readonly UnitOpeningUser openings = new UnitOpeningUser();
        readonly UnitMeleeApproach meleeApproach = new UnitMeleeApproach();

        public CharacterActor Target
        {
            get => target;
            internal set
            {
                if (ReferenceEquals(target, value)) return;
                // 대상이 바뀌면 이전 대상 둘레에 맡은 근접 자리를 놓는다(PERF-ai-alloc-and-split).
                // 남겨 두면 다른 유닛의 자리 계산이 그 자리를 찬 것으로 볼지 매번 다시 따져야 한다.
                if (!ReferenceEquals(target, null)) meleeSlotBoard.Release(this);
                target = value;
                UnitTargetSpread.MarkTargetChanged();
            }
        }
        CharacterActor target;
        /// <summary>지금 유닛의 AI LOD 등급(PERF-ai-lod).</summary>
        public AILodTier LodTier => lodTier;
        /// <summary>유닛이 카메라 시야 원뿔 안에 있는지(PERF-ai-lod).</summary>
        public bool InViewCone => inViewCone;
        /// <summary>자리를 지킬 때 돌아볼 방향(y축 각도, 도). 없으면 null(COMBAT-14).</summary>
        public float? HoldFacing => postFacing;
        /// <summary>근접 적을 피해 짧게 물러나는 중인지(COMBAT-14, 검증용).</summary>
        public bool IsFallingBack => fallback.IsActive;
        // 지시를 받지 않은 유닛(적, 관전 전투)은 기존처럼 알아서 싸운다.
        public UnitDirective Directive { get; private set; } = UnitDirective.Engage;
        public Vector3 MoveDestination { get; private set; }
        public CharacterActor Actor => actor;
        public float DecisionInterval => settings.DecisionInterval;
        public bool IsRetaliationSuppressed => suppressRetaliation;

        // ── 도우미가 쓰는 유닛 상태 ─────────────────
        internal UnitAISettings Settings => settings;
        internal NavMeshAgent Agent => agent;
        /// <summary>길찾기 결과를 담는 공용 경로. CanReach 등이 채운 뒤 바로 쓴다.</summary>
        internal NavMeshPath Path => path;
        internal MoveStallTracker Stall => stall;
        /// <summary>공간 해시 조회 결과를 담는 공용 버퍼. 조회한 함수 안에서만 쓴다.</summary>
        internal List<CharacterActor> SpatialCandidates => spatialCandidates;
        internal float DecisionRemaining { get => decisionRemaining; set => decisionRemaining = value; }
        internal bool ReturningToPost { get => returningToPost; set => returningToPost = value; }
        internal bool IsRangedUnit => actor.Profile.AttackKind == AttackKind.Projectile;

        public void Configure(UnitAISettings aiSettings) => settings = aiSettings;

        /// <summary>공성 임무 등 특정 목표를 수행하는 동안 피격 반격·타겟 전환을 막는다.</summary>
        public void SetRetaliationSuppressed(bool suppressed) => suppressRetaliation = suppressed;

        /// <summary>
        /// 대상을 고르고 바꿀 때 제곱 거리에 곱하는 배율(SIEGE-09 결투형 보스). 1보다 작으면 그 대상을 더 가깝게 본다.
        /// 비워 두면(기본) 예전처럼 거리만으로 고른다. 탐지 거리와 닿는지 검사는 실제 거리로 한다.
        /// </summary>
        public System.Func<CharacterActor, float> TargetDistanceScale { get; set; }

        // Engage에 목적지가 있으면 그 지점으로 가면서 시야에 들어온 적과 싸운다.
        public bool HasAdvancePoint { get; private set; }

        /// <summary>중지 상태에서 지키는 자리. 중지를 받은 곳이나 이동이 끝난 곳이다.</summary>
        public Vector3 HoldPost { get; internal set; }

        /// <summary>
        /// 동시에 켜지거나 부대 지시를 받은 여러 유닛의 판단 주기를 여러 프레임으로 나눈다(PERF-ai-query-budget).
        /// </summary>
        public void SetDecisionOffset(float offsetSeconds)
        {
            staggerIndex = 0;
            decisionRemaining = Mathf.Max(0f, offsetSeconds);
        }

        public void SetDirective(UnitDirective directive)
        {
            if (GetComponent<IUnitTraversal>()?.Defer(directive, false, default) == true) return;
            Directive = directive;
            HasAdvancePoint = false;
            destinationPending = false;
            advancePathRetryPending = false;
            ResetTransientState();
            targetLockRemaining = 0f;
            decisionRemaining = 0f;
            stall.Reset();
            returningToPost = false;
            squadNeighborhoodClear = false;
            // 방향은 부대 대형 방향을 함께 받은 지시(SetDirective(지시, 목적지, 방향))만 지킨다(COMBAT-14).
            // 공성 적 판단처럼 중지 중에 스스로 방향을 돌리는 쪽과 다투지 않게 여기서는 비운다.
            postFacing = null;
            if (directive == UnitDirective.Hold) HoldPost = transform.position;
            crenel.Reset(HoldPost);
        }

        public void SetDirective(UnitDirective directive, Vector3 destination)
        {
            if (GetComponent<IUnitTraversal>()?.Defer(directive, true, destination) == true) return;
            SetDirective(directive);
            if (directive == UnitDirective.Hold) HoldPost = destination;
            crenel.SetAnchor(HoldPost);
            MoveDestination = destination;
            HasAdvancePoint = directive == UnitDirective.Engage;
            destinationPending = directive != UnitDirective.Hold;
            advanceRepathRemaining = 0f;
        }

        /// <summary>
        /// 목적지와 그곳에서 바라볼 방향(대형 방향, y축 각도)을 함께 준다(COMBAT-14). 이동이 끝나 자리를 지키거나
        /// 그 자리에서 중지하면, 싸울 대상이 없을 때 이 방향으로 돌아선다.
        /// </summary>
        public void SetDirective(UnitDirective directive, Vector3 destination, float facing)
        {
            if (GetComponent<IUnitTraversal>()?.Defer(directive, true, destination, facing) == true) return;
            SetDirective(directive, destination);
            postFacing = facing;
        }

        void Awake()
        {
            actor = GetComponent<CharacterActor>();
            agent = GetComponent<NavMeshAgent>();
            path = new NavMeshPath();
        }

        void OnEnable()
        {
            actor.Died += OnDied;
            actor.HitReceivedFrom += OnHitReceived;
            if (!activeUnits.Contains(this)) activeUnits.Add(this);
        }

        static int nextStaggerIndex;
        int staggerIndex = -1;

        public static void ResetStaggerCounter() => nextStaggerIndex = 0;

        internal float NextDecisionInterval()
        {
            float baseInterval = settings.DecisionInterval * AILodRules.IntervalMultiplier(lodTier);
            if (staggerIndex < 0 && settings != null && settings.DecisionStaggerBuckets > 1)
            {
                // 첫 1명은 원래 판단 주기를 지키고, 같은 장면에 이어서 생성되는 유닛들만 버킷별로 판단 시점을 나눈다.
                staggerIndex = CharacterActor.ActiveActors.Count <= 2 ? 0 : nextStaggerIndex++;
                float offset = AIDecisionScheduler.InitialOffset(staggerIndex, settings.DecisionStaggerBuckets, baseInterval);
                if (offset > 0f) return offset;
            }
            return baseInterval;
        }

        internal int CurrentCandidateLimit() => AILodRules.PathCandidateLimit(lodTier,
            settings != null ? settings.MaxPathCandidatesPerTick : 4);

        void UpdateLodTier()
        {
            if (settings == null || !settings.EnableAiLod)
            {
                lodTier = AILodTier.Lod0;
                inViewCone = true;
                return;
            }
            lodCheckRemaining -= Time.deltaTime;
            if (lodCheckRemaining > 0f) return;
            lodCheckRemaining = settings.LodEvaluationInterval;

            if (!AILodContext.TrySampleView(transform.position, out float sqrDist, out bool inView, out bool topDown))
            {
                lodTier = AILodTier.Lod0;
                inViewCone = true;
                return;
            }
            inViewCone = inView;
            bool highPriority = actor.Character != null || (Target != null && Target.Character != null);
            AILodTier next = AILodRules.Evaluate(true, sqrDist, settings.Lod0Distance, settings.Lod1Distance,
                inView, highPriority, Target != null, topDown);
            if (next != lodTier)
            {
                lodTier = next;
                ApplyLodAvoidance();
            }
        }

        void ApplyLodAvoidance()
        {
            if (agent == null || !agent.enabled) return;
            agent.obstacleAvoidanceType = lodTier switch
            {
                AILodTier.Lod0 => ObstacleAvoidanceType.HighQualityObstacleAvoidance,
                AILodTier.Lod1 => ObstacleAvoidanceType.MedQualityObstacleAvoidance,
                _ => Directive == UnitDirective.Hold && Target == null
                    ? ObstacleAvoidanceType.NoObstacleAvoidance
                    : ObstacleAvoidanceType.LowQualityObstacleAvoidance,
            };
        }

        void Update()
        {
            if (UpdateStagger()) return;
            if (actor.Health != null && !actor.Health.IsDead && UnitTraversalHooks.AllyLadder?.Invoke(this) == true) return;
            // 성벽 위에서 내려갈 길이 없으면 성 안쪽으로 뛰어내린다(SIEGE-44, 아군만).
            if (actor.Health != null && !actor.Health.IsDead && UnitTraversalHooks.AllyWallDrop?.Invoke(this) == true) return;
            if (actor.Health == null || actor.Health.IsDead || !agent.enabled || !agent.isOnNavMesh) return;
            UpdateLodTier();
            agent.speed = actor.IsMovementLocked ? 0f : actor.Stats.GetValue(StatType.MoveSpeed);
            agent.acceleration = settings.Acceleration;
            agent.angularSpeed = settings.TurnSpeed;
            decisionRemaining -= Time.deltaTime;
            targetLockRemaining = Mathf.Max(0f, targetLockRemaining - Time.deltaTime);
            fallback.TickCooldown(Time.deltaTime);
            threatRecheckRemaining = Mathf.Max(0f, threatRecheckRemaining - Time.deltaTime);
            switch (Directive)
            {
                case UnitDirective.Move: UpdateMove(); break;
                case UnitDirective.Hold: UpdateHold(); break;
                default: UpdateEngage(); break;
            }
            UpdateCoverCrouch();
        }

        /// <summary>
        /// 패리당해 경직된 동안(COMBAT-22) 그 자리에 멈춰 선다. 판단도 미룬다. 사다리 위에서는 사다리 이동이 맡는다.
        /// 경직이 풀리면 지시별 갱신이 멈춤을 다시 정한다.
        /// </summary>
        bool UpdateStagger()
        {
            if (!actor.IsStaggered || actor.IsOnLadder || actor.Health == null || actor.Health.IsDead)
            {
                // 경직이 풀린 첫 프레임에 멈춤을 풀어 둔다. 지시별 갱신이 필요하면 다시 멈춘다.
                if (haltedByStagger && agent.enabled && agent.isOnNavMesh) agent.isStopped = false;
                haltedByStagger = false;
                return false;
            }
            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
                haltedByStagger = true;
            }
            return true;
        }

        bool haltedByStagger;

        /// <summary>
        /// 성가퀴 뒤 원거리 유닛은 재장전 동안 웅크리고, 다음 발사 직전에 일어나 쏜다(COMBAT-10).
        /// 엄폐물 검사는 멈춰 있을 때 판단 주기마다 한 번만 한다.
        /// </summary>
        void UpdateCoverCrouch()
        {
            CombatProfile profile = actor.Profile;
            bool moving = agent.velocity.sqrMagnitude > 0.04f;
            // 움직이는 동안은 엄폐물을 찾지 않고, 멈추면 바로 다시 찾는다.
            if (profile.AttackKind != AttackKind.Projectile || profile.CoverSearchRadius <= 0f || moving)
                coverCheckRemaining = 0f;
            else
            {
                coverCheckRemaining -= Time.deltaTime;
                if (coverCheckRemaining <= 0f)
                {
                    coverCheckRemaining = settings.DecisionInterval * AILodRules.IntervalMultiplier(lodTier);
                    behindCover = CombatPhysics.IsBehindOwnCover(actor, profile.CoverSearchRadius);
                }
            }
            bool covered = behindCover && profile.AttackKind == AttackKind.Projectile && profile.CoverSearchRadius > 0f;
            actor.SetCrouched(CoverCrouchRules.ShouldCrouch(covered, actor.IsAttacking, moving,
                actor.CooldownRemaining, profile.CoverRiseLead));
        }

        void UpdateMove()
        {
            Target = null;
            agent.stoppingDistance = 0f;
            agent.updateRotation = true;
            // 시작한 공격의 판정이 끝난 뒤 움직인다.
            agent.isStopped = actor.IsAttacking;
            if (destinationPending || advancePathRetryPending || decisionRemaining <= 0f)
            {
                // 지형이 바뀌어도 따라가도록 판단 주기마다 경로를 다시 구한다.
                decisionRemaining = NextDecisionInterval();
                destinationPending = false;
                // 길이 전혀 없으면 지금 자리에서 멈춘다. 일부만 이어진 길은 갈 수 있는 데까지 간다.
                if (SetAdvancePath()) return;
            }
            else if (!HasArrived()) return;
            agent.ResetPath();
            Directive = UnitDirective.Hold;
            HoldPost = transform.position;
            stall.Reset();
            returningToPost = false;
        }

        // 목적지에 닿았거나, 목적지 근처에서 다른 유닛 등에 막혀 더 나아가지 못하면 도착으로 본다.
        bool HasArrived()
        {
            if (agent.pathPending) return false;
            float remaining = agent.remainingDistance;
            if (remaining <= settings.ArrivalDistance) return true;
            // 공격 판정을 기다리느라 멈춘 시간은 막힌 것으로 세지 않는다.
            if (actor.IsAttacking) { stall.Reset(); return false; }
            return stall.IsStuck(remaining, Time.deltaTime, settings.MoveStallDistance,
                settings.MoveStallProgress, settings.MoveStallSeconds);
        }

        // 싸울 적이 없을 때: 지정한 지점이 있으면 그곳으로 가고, 도착했거나 지점이 없으면 기다린다.
        void Advance()
        {
            if (!destinationPending)
            {
                agent.isStopped = true;
                return;
            }
            agent.stoppingDistance = 0f;
            agent.updateRotation = true;
            agent.isStopped = actor.IsAttacking;
            advanceRepathRemaining -= Time.deltaTime;
            if (advancePathRetryPending || advanceRepathRemaining <= 0f)
            {
                advanceRepathRemaining = settings.DecisionInterval;
                if (SetAdvancePath()) return;
            }
            else if (!HasArrived()) return;
            agent.ResetPath();
            destinationPending = false;
            stall.Reset();
        }

        // SetDestination은 요청 접수 여부만 돌려준다. 갱신 후의 실제 경로가 무효인지,
        // 일부만 이어지는지 여기서 확인해 부분 경로의 끝에서도 지시를 마칠 수 있게 한다.
        bool SetAdvancePath()
        {
            bool retrying = advancePathRetryPending;
            advancePathRetryPending = false;
            if (!agent.CalculatePath(MoveDestination, path) || path.status == NavMeshPathStatus.PathInvalid)
            {
                // 목적지 성벽 자체가 사라지면 원래 점에는 NavMesh가 없다.
                // 주변에 남은 길까지 다시 계산하고, 연결이 끊겼으면 부분 경로를 따른다.
                var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
                if (!NavMesh.SamplePosition(MoveDestination, out NavMeshHit nearby, settings.DestinationRecoveryDistance, filter)
                    || !agent.CalculatePath(nearby.position, path) || path.status == NavMeshPathStatus.PathInvalid)
                {
                    agent.ResetPath();
                    return false;
                }
            }
            bool accepted = agent.SetPath(path);
            if (!accepted)
            {
                agent.ResetPath();
                // NavMesh 교체 직후에는 유효한 경로도 한 프레임 적용이 거부될 수 있다.
                // 다음 갱신에서 한 번 다시 계산한 뒤에도 실패하면 기존처럼 멈춘다.
                if (!retrying)
                {
                    advancePathRetryPending = true;
                    stall.Reset();
                    return true;
                }
            }
            return accepted;
        }

        // 자리를 지키는 동안의 행동(배너로드식 "여기 서 있어").
        // 1) 지금 자리에서 닿는 적은 공격한다(원거리는 사거리 안의 적을 쏜다).
        // 2) 자리에서 추격 반경 안에 들어온, 걸어서 닿는 적에게 다가가 싸운다. 원거리는 사거리가 닿으면 멈춰서 쏜다.
        //    추격 반경: 근접은 HoldEngageRadius, 원거리는 공격 사거리 + HoldRangedChaseExtra.
        //    적이 반경 밖으로 나가거나 길이 끊기면 쫓지 않는다.
        // 3) 싸울 적이 없으면 자리로 돌아온다.
        void UpdateHold()
        {
            agent.stoppingDistance = 0f;
            if (fallback.Continue(this)) return;
            if (holdDuty.IsActive) { holdDuty.Update(this, targets); return; }
            bool chases = HoldChaseRadius > 0f;
            bool refreshed = false;
            // 기존 대상의 무효화는 즉시 처리하되, 대상이 없는 동안에도 탐색 주기를 지킨다.
            // null을 무효 대상으로 매 프레임 처리하면 대기 중인 전 부대가 매번 전체 목록을 훑는다.
            if (!ReferenceEquals(Target, null) && !IsHoldTarget(Target, chases))
            {
                Target = null;
                retaliatingTarget = null;
                decisionRemaining = 0f;
            }
            if (decisionRemaining <= 0f)
            {
                decisionRemaining = NextDecisionInterval();
                refreshed = true;
                if (Target == null && !squadNeighborhoodClear)
                {
                    Target = targets.FindTargetInReach(this);
                    if (Target == null && chases) Target = targets.FindTargetNearPost(this);
                    if (Target != null) targetLockRemaining = settings.TargetSwitchCooldown;
                }
            }
            if (fallback.UpdateMeleeThreat(this, refreshed && !squadNeighborhoodClear, true)) return;
            if (refreshed && Target != null) TryUpgradeThreatTarget();
            if (Target != null && CanStrikeFromHere(Target))
            {
                agent.isStopped = true;
                agent.updateRotation = false;
                Face(Target);
                if (actor.CanAttack(Target)) actor.TryAttack(Target);
                crenel.MarkEngaged();
                return;
            }
            agent.updateRotation = true;
            // 시작한 공격의 판정이 끝난 뒤 움직인다.
            agent.isStopped = actor.IsAttacking;
            if (Target != null)
            {
                stall.Reset();
                // 움직이는 적을 따라가도록 판단 주기마다 경로를 다시 구한다. 길이 끊겼으면 놓아준다.
                if (refreshed)
                {
                    if (CanReachInHold(Target)) ApplyApproachPath(true);
                    else
                    {
                        Target = null;
                        retaliatingTarget = null;
                    }
                }
                if (Target != null) return;
            }
            if ((!squadNeighborhoodClear || openings.Current != null) && openings.Update(this, refreshed)) return;
            if (refreshed && !squadNeighborhoodClear) crenel.Update(this);
            // 자리로 돌아가기. 여유 거리(HoldReturnDistance)보다 멀리 밀려났을 때만 출발하고, 출발하면 도착 거리까지 붙는다.
            // 자리가 다른 유닛에 막혀 더 못 가면 거기서 멈춘다. 살짝 밀린 정도로 자리 다툼을 하지 않는다.
            Vector3 offset = HoldPost - transform.position;
            offset.y = 0f;
            float away = offset.magnitude;
            if (!returningToPost && away > settings.HoldReturnDistance)
            {
                returningToPost = true;
                stall.Reset();
            }
            if (returningToPost && (away <= settings.ArrivalDistance || HasArrivedAtPost(away)))
                returningToPost = false;
            if (!returningToPost)
            {
                if (agent.hasPath) agent.ResetPath();
                agent.isStopped = true;
                agent.updateRotation = false;
                RestorePostFacing();
                return;
            }
            if (refreshed || !agent.hasPath) agent.SetDestination(HoldPost);
        }

        // ── 중지 임무(SIEGE-31: 성벽 위 사다리 밀기·출구 길목) ─────────────────

        /// <summary>자리 대신 맡은 임무가 있는지(SIEGE-31).</summary>
        public bool HasHoldDuty => holdDuty.IsActive;
        /// <summary>지금 맡은 임무. <see cref="HasHoldDuty"/>가 false면 의미 없다.</summary>
        public HoldDuty CurrentHoldDuty => holdDuty.Current;

        /// <summary>
        /// 중지 중인 유닛에게 임무를 준다. 지킬 자리(<see cref="HoldPost"/>)는 바꾸지 않으므로 임무가 끝나면 그 자리로 돌아간다.
        /// 임무 자리가 NavMesh 위에 없거나, 걸어서 닿지 않거나, 허용 하강 높이 밑으로 내려가는 길이면 거절한다.
        /// 같은 자리의 임무를 다시 주면 길을 새로 찾지 않는다. 새 지시를 받거나 죽거나 꺼지면 임무는 사라진다.
        /// </summary>
        public bool TrySetHoldDuty(HoldDuty duty) => holdDuty.TrySet(this, duty);

        /// <summary>임무를 끝낸다. 유닛은 평소 중지 행동으로 돌아가 자리로 돌아간다.</summary>
        public void ClearHoldDuty() => holdDuty.Clear(this);

        internal void FacePoint(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(direction), settings.TurnSpeed * Time.deltaTime);
        }

        // ── 크레넬 자리 옮기기(COMBAT-17) ─────────────────

        /// <summary>
        /// 주변 성가퀴 빈틈(크레넬) 사격 자리를 담는 함수(center, radius, output). 성 쪽 흐름(<c>GamePrepPlacement</c>)이
        /// 성가퀴 정보를 넣는다. 없으면 옮기지 않는다.
        /// </summary>
        public static System.Action<Vector3, float, List<Vector3>> CrenelStandPoints { get; set; }

        /// <summary>크레넬 자리를 찾는 기준인 지시받은 지킬 자리(옮겨도 바뀌지 않는다).</summary>
        public Vector3 CrenelAnchor => crenel.Anchor;

        // 싸울 대상 없이 자리에 서 있으면 대형 방향으로 돌아선다(COMBAT-14).
        void RestorePostFacing()
        {
            if (!settings.HoldFacingRestore || !postFacing.HasValue || actor.IsAttacking) return;
            float yaw = transform.eulerAngles.y;
            if (!HoldFacingRules.NeedsTurn(yaw, postFacing.Value)) return;
            transform.rotation = Quaternion.Euler(0f,
                HoldFacingRules.Step(yaw, postFacing.Value, settings.TurnSpeed * Time.deltaTime), 0f);
        }

        // ── 대상 분산(COMBAT-17) ─────────────────

        static readonly List<UnitCombatAI> activeUnits = new List<UnitCombatAI>();
        /// <summary>켜져 있는 모든 유닛(대상 분산 집계·크레넬 자리 확인용).</summary>
        internal static IReadOnlyList<UnitCombatAI> ActiveUnits => activeUnits;

        /// <summary>
        /// 대상과, 대상에 딸린 일시 상태(후퇴·마치콜레이션 구멍·근접 자리·Flow Field 전진·사선 캐시)를 한 번에 비운다
        /// (PERF-ai-alloc-and-split). 지시 변경·사망·비활성화가 모두 이 한 곳을 써서 일부만 남는 일이 없게 한다.
        /// 후퇴 대기 시간은 남긴다(곧바로 다시 물러나지 않게).
        /// </summary>
        void ResetTransientState()
        {
            fallback.Cancel();
            ReleaseOpening();
            holdDuty.Reset();
            meleeSlotBoard.Release(this);
            flowField.Stop();
            Target = null;
            retaliatingTarget = null;
            blockAction = RangedBlockAction.Attack;
            hasClearShotCached = true;
            clearShotDirty = true;
        }

        // 원거리 유닛이 쏘고 있는 대상보다 위협 배율이 확실히 작은(더 위협적인) 대상이 지금 자리에서 쏠 수 있으면 바꾼다.
        // 대상 유지 시간이 지난 뒤에만, 그리고 TargetSwitchCooldown마다 한 번만 찾는다. 붙은 근접 적은 놓지 않는다.
        void TryUpgradeThreatTarget()
        {
            if (!IsRangedUnit || !settings.RangedThreatPriority || suppressRetaliation || Target == null
                || targetLockRemaining > 0f || threatRecheckRemaining > 0f || UnitRangedFallback.IsMeleeThreat(this, Target)) return;
            threatRecheckRemaining = settings.TargetSwitchCooldown;
            float current = UnitTargetFinder.ThreatFactor(this, Target);
            if (current <= RangedTargetPriorityRules.MinimumFactor) return;
            CharacterActor better = targets.FindTargetInReach(this, current);
            if (better != null && !ReferenceEquals(better, Target)) SwitchTarget(better, false);
        }

        internal void ReleaseOpening() => openings.Release(this);

        /// <summary>지금 쓰러 가거나 쓰고 있는 마치콜레이션 구멍(SIEGE-12). 없으면 null.</summary>
        public ShotOpening Opening => openings.Current;

        internal bool HasArrivedAtPost(float away)
        {
            if (actor.IsAttacking) { stall.Reset(); return false; }
            return stall.IsStuck(away, Time.deltaTime, settings.MoveStallDistance,
                settings.MoveStallProgress, settings.MoveStallSeconds);
        }

        bool IsHoldTarget(CharacterActor candidate, bool chases) => actor.IsEnemy(candidate)
            && CombatPhysics.CanTarget(actor, candidate)
            && (CanStrikeFromHere(candidate) || (chases && IsNearPost(candidate))
                || (ReferenceEquals(candidate, retaliatingTarget) && IsWithinRetaliationLeash(candidate)));

        /// <summary>중지 중에 자리에서 이 거리 안의 적을 쫓는다. 0이면 쫓지 않는다.</summary>
        public float HoldChaseRadius => suppressHoldChase ? 0f
            : actor.Profile.AttackKind == AttackKind.Melee ? settings.HoldEngageRadius
            : settings.HoldRangedChaseExtra > 0f ? actor.Stats.GetValue(StatType.AttackRange) + settings.HoldRangedChaseExtra : 0f;

        bool suppressHoldChase;
        /// <summary>
        /// 중지 중에 자리 주변 적을 쫓지 않고 그 자리에서 닿는 적만 친다(SIEGE-15). 성 밖에서 지원 사격하는 적 궁수가
        /// 가려진 수비병을 쫓아 뚫린 곳으로 들어가지 않게 한다.
        /// </summary>
        public void SetHoldChaseSuppressed(bool suppressed) => suppressHoldChase = suppressed;

        /// <summary>
        /// 중지 중에 지금 자리에서 칠 수 있는 대상으로 바로 바꾼다(SIEGE-34: 적 궁수가 사다리·마치콜레이션 수비병을 엄호 사격).
        /// 이미 그 대상이거나, 중지가 아니거나, 지금 자리에서 닿지 않으면 바꾸지 않고 false.
        /// </summary>
        public bool TrySwitchHoldTarget(CharacterActor next)
        {
            if (Directive != UnitDirective.Hold || next == null || ReferenceEquals(Target, next)
                || !CombatPhysics.CanTarget(actor, next) || !CanStrikeFromHere(next)) return false;
            SwitchTarget(next, false);
            return true;
        }
        public bool IsHoldChaseSuppressed => suppressHoldChase;

        internal bool IsNearPost(CharacterActor candidate) =>
            (candidate.transform.position - HoldPost).sqrMagnitude <= HoldChaseRadius * HoldChaseRadius;

        bool IsWithinRetaliationLeash(CharacterActor candidate)
        {
            float limit = settings.HoldRetaliationRadius;
            if (limit <= 0f) return false;
            if ((candidate.transform.position - HoldPost).sqrMagnitude > limit * limit) return false;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            Vector3 post = NavMesh.SamplePosition(HoldPost, out NavMeshHit postHit, 1f, filter) ? postHit.position : HoldPost;
            if (!NavMesh.CalculatePath(post, CombatPhysics.ReachPoint(candidate), filter, path)
                || path.status != NavMeshPathStatus.PathComplete) return false;
            return CalculatePathLength(path) <= limit;
        }

        internal static float CalculatePathLength(NavMeshPath navPath)
        {
            Vector3[] corners = navPath.corners;
            float total = 0f;
            for (int i = 1; i < corners.Length; i++) total += Vector3.Distance(corners[i - 1], corners[i]);
            return total;
        }

        void UpdateEngage()
        {
            agent.stoppingDistance = actor.Stats.GetValue(StatType.AttackRange) * settings.StoppingRangeRatio;
            if (fallback.Continue(this)) return;
            if (!ReferenceEquals(Target, null) && (!actor.IsEnemy(Target) || !CombatPhysics.CanTarget(actor, Target)))
            {
                Target = null;
                clearShotDirty = true;
                decisionRemaining = 0f;
            }
            bool refreshed = false;
            if (decisionRemaining <= 0f)
            {
                if (Target == null && settings != null && settings.MaxPathQueriesPerFrame > 0
                    && !Scheduler.HasPathBudget(Time.frameCount, settings.MaxPathQueriesPerFrame))
                {
                    decisionRemaining = 0f;
                }
                else
                {
                    decisionRemaining = NextDecisionInterval();
                    refreshed = true;
                    clearShotDirty = true;
                    if (!flowField.TryUpdate(this))
                    {
                        flowField.Stop();
                        if (Target != null && CanReach(Target))
                        {
                            if (!suppressRetaliation && targetLockRemaining <= 0f && !CanStrikeFromHere(Target))
                            {
                                CharacterActor closer = targets.FindTarget(this);
                                if (closer != null && !ReferenceEquals(closer, Target)
                                    && (CanStrikeFromHere(closer)
                                        || UnitTargetFinder.Priority(this, closer) < UnitTargetFinder.Priority(this, Target)))
                                    SwitchTarget(closer, false);
                            }
                            if (CanReach(Target)) ApplyApproachPath(false);
                        }
                        else
                        {
                            Target = targets.FindTarget(this);
                            clearShotDirty = true;
                            if (Target != null) targetLockRemaining = settings.TargetSwitchCooldown;
                            // 대상을 고르는 동안 path가 바뀔 수 있으므로 선택된 대상의 경로를 다시 얻는다.
                            if (Target != null && CanReach(Target)) ApplyApproachPath(false);
                        }
                    }
                }
            }
            if (fallback.UpdateMeleeThreat(this, refreshed, false)) return;
            if (refreshed && Target != null && !flowField.IsActive) TryUpgradeThreatTarget();
            if (Target == null)
            {
                Advance();
                return;
            }
            // 적을 쫓느라 경로가 바뀌었으므로, 처리한 뒤에는 지점으로 가는 길을 바로 다시 구한다.
            advanceRepathRemaining = 0f;
            stall.Reset();
            if (flowField.IsActive)
            {
                Vector3 flowDirection = flowField.Direction;
                if (agent.hasPath) agent.ResetPath();
                agent.isStopped = false;
                agent.updateRotation = false;
                agent.velocity = flowDirection * agent.speed;
                if (flowDirection.sqrMagnitude > 1e-4f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(flowDirection), settings.TurnSpeed * Time.deltaTime);
                return;
            }
            bool inRange = CombatPhysics.IsInRange(actor, Target);
            if (inRange) Face(Target);
            bool canAttack = actor.CanAttack(Target);
            // 판단 주기마다, 대상이 바뀔 때, 또는 실제로 공격할 준비가 되었을 때만 사선(Raycast)을 다시 검사한다(PERF-ai-query-budget).
            if (refreshed || clearShotDirty || canAttack)
            {
                hasClearShotCached = CombatPhysics.HasClearShot(actor, Target);
                clearShotDirty = false;
            }
            if (!hasClearShotCached)
            {
                HandleBlockedShot(refreshed);
                // 막은 적으로 대상을 바꿨으면 새 대상 기준으로 사거리와 사선을 바로 다시 반영한다.
                if (clearShotDirty && Target != null)
                {
                    inRange = CombatPhysics.IsInRange(actor, Target);
                    if (inRange) Face(Target);
                    canAttack = actor.CanAttack(Target);
                    hasClearShotCached = CombatPhysics.HasClearShot(actor, Target);
                    clearShotDirty = false;
                }
            }
            else blockAction = RangedBlockAction.Attack;
            // 근접 자리를 맡은 유닛은 닿는 거리에 들어와도 자리까지 간다(COMBAT-12). 가는 길에도 닿으면 친다(치는 동안은 멈춘다).
            // 원거리 유닛이 사거리 안에서 사선이 뚫려 있으면 재장전 동안에도 걸어 들어가지 않고 제자리에서 쏜다.
            bool toSlot = UnitMeleeApproach.IsWalkingToSlot(this);
            if (toSlot) agent.stoppingDistance = 0f;
            bool holdRangedRange = IsRangedUnit && inRange && hasClearShotCached;
            agent.isStopped = ((canAttack || holdRangedRange) && !toSlot) || actor.IsAttacking;
            agent.updateRotation = !inRange;
            if (canAttack) actor.TryAttack(Target);
        }

        // 교전 중 사선이 막혔을 때(COMBAT-12). 원거리는 무엇이 막는지 판단 주기마다 보고, 막은 적으로 바꾸거나
        // 사거리를 지켜 기다린다. 구조물이 막았을 때와 근접 유닛은 예전처럼 다가간다(정지 거리 0).
        void HandleBlockedShot(bool refreshed)
        {
            if (actor.Profile.AttackKind != AttackKind.Projectile)
            {
                agent.stoppingDistance = 0f;
                return;
            }
            if (refreshed || blockAction == RangedBlockAction.Attack)
            {
                ShotBlock block = CombatPhysics.ClassifyShot(actor, Target, out CharacterActor blocker);
                blockAction = RangedOcclusionRules.Decide(block, blocker != null && CanStrikeFromHere(blocker));
                if (blockAction == RangedBlockAction.SwitchToBlocker)
                {
                    SwitchTarget(blocker, false);
                    blockAction = RangedBlockAction.Attack;
                    return;
                }
            }
            if (blockAction == RangedBlockAction.CloseIn) agent.stoppingDistance = 0f;
        }

        /// <summary>지금 사선 막힘에 따라 하고 있는 일(COMBAT-12, 검증용).</summary>
        public RangedBlockAction BlockAction => blockAction;

        // ── 근접 자리(COMBAT-12) ─────────────────
        // 필드 이름은 AiAllocAndSplitPlayTests가 리플렉션으로 읽는다.
        static readonly MeleeSlotBoard<UnitCombatAI> meleeSlotBoard = new MeleeSlotBoard<UnitCombatAI>();
        /// <summary>모든 유닛이 함께 쓰는 근접 자리 표.</summary>
        internal static MeleeSlotBoard<UnitCombatAI> MeleeSlots => meleeSlotBoard;

        /// <summary>근접 자리 표에서 이 유닛이 지금 대상에 맡은 자리(링, 번호). 없으면 false(검증용).</summary>
        public bool TryGetMeleeSlot(out int ring, out int index) => meleeSlotBoard.TryGet(this, Target, out ring, out index);

        // 대상에게 가는 길을 적용한다. path에는 대상 중심까지의 길이 이미 들어 있다(CanReach/CanReachInHold).
        // 근접 유닛은 대상 둘레의 자리로 가고(COMBAT-12), 쓸 자리가 없으면 예전처럼 중심으로 간다.
        internal void ApplyApproachPath(bool holdLimited) => meleeApproach.Apply(this, holdLimited);

        void OnHitReceived(CharacterActor attacker)
        {
            squadNeighborhoodClear = false;
            if (suppressRetaliation || attacker == null || !actor.isActiveAndEnabled) return;
            if (actor.Health == null || actor.Health.IsDead || actor.IsOnLadder) return;
            if (!agent.enabled || !agent.isOnNavMesh || Directive == UnitDirective.Move) return;
            if (!actor.IsEnemy(attacker) || !CombatPhysics.CanTarget(actor, attacker)) return;
            // 임무 중에는 맡은 곳 둘레의 적이 아니면 반격하지 않는다(SIEGE-31: 성벽 아래 궁수에 맞아도 계속 민다).
            if (holdDuty.IsActive && !holdDuty.IsTarget(this, attacker)) return;
            if (attacker.Character != null && lodTier != AILodTier.Lod0)
            {
                lodTier = AILodTier.Lod0;
                ApplyLodAvoidance();
            }

            bool holdMode = Directive == UnitDirective.Hold;
            bool chases = holdMode && HoldChaseRadius > 0f;
            bool holdDefault = holdMode && (CanStrikeFromHere(attacker) || (chases && IsNearPost(attacker) && CanReachInHold(attacker)));
            bool holdRetaliation = holdMode && !holdDefault && IsWithinRetaliationLeash(attacker) && CanReachInHold(attacker);
            if (holdMode && !holdDefault && !holdRetaliation) return;
            if (!holdMode && !CanStrikeFromHere(attacker) && !CanReach(attacker)) return;

            if (!ShouldSwitchTarget(Target, attacker)) return;
            SwitchTarget(attacker, holdRetaliation);
            decisionRemaining = 0f;
        }

        bool ShouldSwitchTarget(CharacterActor current, CharacterActor candidate)
        {
            if (current == null) return true;
            if (ReferenceEquals(current, candidate)) return false;
            if (targetLockRemaining > 0f) return false;
            // 이미 사거리 안에서 교전 중일 때는 다른 원거리 피격에 타겟을 바꾸지 않는다. 근접 공격만 예외 허용.
            if (CanStrikeFromHere(current))
            {
                if (candidate.Profile.AttackKind != AttackKind.Melee) return false;
                return CanStrikeFromHere(candidate)
                    || UnitTargetFinder.Priority(this, candidate) < UnitTargetFinder.Priority(this, current);
            }
            return CanStrikeFromHere(candidate)
                || UnitTargetFinder.Priority(this, candidate) < UnitTargetFinder.Priority(this, current);
        }

        internal void SwitchTarget(CharacterActor next, bool isHoldRetaliation)
        {
            Target = next;
            retaliatingTarget = isHoldRetaliation ? next : null;
            targetLockRemaining = settings.TargetSwitchCooldown;
            returningToPost = false;
            clearShotDirty = true;
        }

        /// <summary>방금 고른 대상을 TargetSwitchCooldown 동안 유지한다.</summary>
        internal void LockTarget() => targetLockRemaining = settings.TargetSwitchCooldown;

        internal void ClearRetaliation() => retaliatingTarget = null;

        internal float SqrDistanceTo(CharacterActor other) => (other.transform.position - transform.position).sqrMagnitude;

        internal void Face(CharacterActor other)
        {
            Vector3 direction = other.transform.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(direction), settings.TurnSpeed * Time.deltaTime);
        }

        // 공중 대상은 몸통 아래 바닥 투영점까지의 길을 찾는다. 찾은 길은 Path에 남는다.
        internal bool CanReach(CharacterActor other)
        {
            Scheduler.RecordPathQuery(Time.frameCount);
            return agent.CalculatePath(CombatPhysics.ReachPoint(other), path) && path.status == NavMeshPathStatus.PathComplete;
        }

        // 중지 중 걸어서 닿는지. 자리보다 HoldMaxDescent 이상 아래로 내려가는 길은 닿지 않는 것으로 본다.
        // 성벽 위에서 중지한 부대가 계단과 무너진 틈으로 성 밖까지 쫓아 나가지 않게 한다(BUG-wall-archer-leaves-wall).
        internal bool CanReachInHold(CharacterActor other) => CanReach(other)
            && (settings.HoldMaxDescent <= 0f || HoldDescentRule.StaysAbove(path.corners, HoldPost.y - settings.HoldMaxDescent));

        // 움직이지 않고 지금 자리에서 닿는 적인지. 방향은 돌려서 맞추므로 따지지 않는다.
        internal bool CanStrikeFromHere(CharacterActor other) => actor.IsEnemy(other)
            && CombatPhysics.IsInRange(actor, other) && CombatPhysics.HasClearShot(actor, other);

        void OnDied()
        {
            ResetTransientState();
            agent.enabled = false;
        }

        void OnDisable()
        {
            GetComponent<IUnitTraversal>()?.Interrupt();
            actor.Died -= OnDied;
            actor.HitReceivedFrom -= OnHitReceived;
            activeUnits.Remove(this);
            ResetTransientState();
            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.ResetPath();
                agent.isStopped = true;
            }
        }
    }
}
