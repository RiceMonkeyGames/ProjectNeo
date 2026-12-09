using System.Collections.Generic;
using ProjectNeo.Combat;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Siege
{
    public enum SiegeAttackerRole
    {
        Ladder = 0,      // 들어갈 길이 없으면 사다리를 세우고 오른다.
        GateBreaker = 1, // 들어갈 길이 없으면 성문만 공격한다. 사다리는 타지 않는다.
        Archer = 2,      // 아래에서 성벽 위 아군을 쏜다.
        WallBreaker = 3, // 선택 전략으로 성벽 밑단을 공격하고 열린 길로 진입한다.
        Flyer = 4,       // 성벽을 넘어 날아가 아군 옆에 떠서 공격한다(FlyerBrain).
    }

    /// <summary>
    /// 성을 공격하는 적 하나의 판단. 걸어서 닿는 아군이 있으면(뚫린 곳, 무너진 성문, 이미 오른 성벽 위)
    /// 기존 자동 전투에 맡긴다. 아군은 없고 걸어서 닿는 대포가 있으면(성벽 위에 올라온 경우 등) 대포를 부순다(SIEGE-02).
    /// 둘 다 없으면 종류에 따라 사다리·성문·사격을 고른다.
    /// 이동과 공격 자체는 UnitCombatAI의 지시(Engage·Hold·Move)로 실행한다.
    /// 세부 판단은 이 적이 가진 도우미가 맡는다(TOOL-split-combat-siege-files): 돌격 <see cref="SiegeAssaultFinder"/>,
    /// 사다리 <see cref="SiegeLadderClimber"/>, 사다리 운반 <see cref="SiegeLadderCarrier"/>, 성문·대포 <see cref="SiegeStructureStriker"/>,
    /// 궁수 <see cref="SiegeArcherShooter"/>.
    /// </summary>
    [RequireComponent(typeof(UnitCombatAI), typeof(CharacterActor), typeof(NavMeshAgent))]
    public sealed class SiegeAttackerBrain : SiegeAttacker, IAnimationCueSource, ITargetThreatSource
    {
        internal enum Mode
        {
            Deciding = 0, Assault = 1, ToLadder = 2, Raising = 3, Climbing = 4, Falling = 5, ToGate = 6, Shooting = 7,
            Retreating = 8, ToWall = 9, ToCannon = 10, Carrying = 11, ToPickup = 12,
        }

        [SerializeField] SiegeAttackerRole role;
        [SerializeField] ConstructionWorld world;
        [SerializeField] SiegeSettings settings;
        [SerializeField] SiegeLadder[] ladders = new SiegeLadder[0];
        // 전투가 넘겨 준 사다리 목록(SIEGE-37). 운반병이 사다리를 들고 나오면 목록이 늘어난다. 없으면 직렬화한 고정 사다리를 쓴다.
        IReadOnlyList<SiegeLadder> liveLadders;
        // 성 바깥을 향하는 격자 방향. 성문 앞과 사격 위치를 잡을 때 쓴다.
        [SerializeField] Vector2Int outward = new Vector2Int(0, 1);
        UnitCombatAI ai;
        NavMeshAgent agent;
        UnitFallController fall;
        NavMeshPath path;
        WallBreakerAttack wallBreaker;
        readonly TargetCandidateBuffer<CharacterActor> reachableCandidates = new TargetCandidateBuffer<CharacterActor>(4);
        readonly List<CharacterActor> spatialCandidates = new List<CharacterActor>(64);
        public static readonly SiegeReachabilityCache ReachabilityCache = new SiegeReachabilityCache();
        static int nextAttackerStagger;
        bool attackerStaggerApplied;
        // 필드 이름은 GameBattlePlayTests가 리플렉션으로 읽는다.
        Mode mode = Mode.Deciding;

        // 성 안팎 판정(SIEGE-15). 모든 공격자가 같은 성을 보므로 함께 쓴다.
        static readonly CastleFootprint footprint = new CastleFootprint();
        static ConstructionWorld footprintWorld;
        // 판단을 바로 다시 하게 만드는 길찾기·사다리 변화(SIEGE-15, AI LOD로 판단 주기가 길어졌을 때).
        int seenNavigationRevision = -1;
        int seenLadderMask = -1;

        readonly SiegeAssaultFinder assault = new SiegeAssaultFinder();
        readonly SiegeLadderClimber climber = new SiegeLadderClimber();
        readonly SiegeLadderCarrier carrier = new SiegeLadderCarrier();
        readonly SiegeStructureStriker striker = new SiegeStructureStriker();
        readonly SiegeArcherShooter archer = new SiegeArcherShooter();

        public static void ResetStaggerCounter()
        {
            nextAttackerStagger = 0;
            ReachabilityCache.Invalidate();
            footprintWorld = null;
            SiegeLadderCarrier.InvalidateSlots();
        }

        // 이 높이 이상이면 성벽 위에 올라온 것으로 본다.
        internal const float WallTopMinimumHeight = 1f;
        float think;
        public override SiegeAttackerRole Role => role;
        bool Shooting => role == SiegeAttackerRole.Archer && mode == Mode.Shooting;
        /// <summary>
        /// 궁수가 지금 서 있는 자리에서 쏠 대상이 있어 멈춰 쏘는 중인지. 애니메이션(조준·발사 자세)을 붙일 때 읽는다.
        /// </summary>
        public bool IsArcherFiring => Shooting && archer.HasShot;
        /// <summary>궁수가 성가퀴에 가려 옆으로 비켜선 사격 자리로 가거나 그 자리에 있는지(SIEGE-10). 검증과 애니메이션용.</summary>
        public bool IsArcherRepositioning => Shooting && archer.Cover != null && archer.Cover.HasSpot;
        /// <summary>
        /// 궁수가 쏠 곳도 옮길 곳도 없어 제자리에서 겨눈 채 기다리는지(SIEGE-10). 애니메이션에서 활을 당긴 채 기다리는 자세(Hold)를 붙인다.
        /// </summary>
        public bool IsArcherWaiting => Shooting && archer.Cover != null && archer.Cover.IsWaiting;
        // 애니메이션 신호(ART-04): 겨누는 대상은 UnitCombatAI의 대상을 그대로 쓰고, 사격 중이거나 기다리는 궁수는 활을 당긴 채 둔다.
        CharacterActor IAnimationCueSource.AimTarget => null;
        bool IAnimationCueSource.HoldsDrawnBow => IsArcherFiring || IsArcherWaiting;
        public bool IsClimbing => mode == Mode.Climbing;
        /// <summary>
        /// 원거리 유닛의 위협 우선순위에 쓰는 종류(COMBAT-14). 사다리를 세우거나 오르면 사다리 위협,
        /// 성문·성벽·수성 무기를 부수러 가거나 부수면 공성 위협이다.
        /// </summary>
        public TargetThreat Threat => mode switch
        {
            Mode.Raising or Mode.Climbing => TargetThreat.LadderClimber,
            Mode.ToGate or Mode.ToWall or Mode.ToCannon => TargetThreat.SiegeBreaker,
            _ => TargetThreat.None,
        };
        public override bool IsAssaulting => mode == Mode.Assault;
        /// <summary>
        /// 돌격 중이거나, 돌파구가 열린 것을 보고 바깥에서 지원 사격하는 궁수(SIEGE-15). 공성 수단을 잃었는지(후퇴) 볼 때 쓴다.
        /// </summary>
        public override bool HasEntryRoute => IsAssaulting
            || (role == SiegeAttackerRole.Archer && mode == Mode.Shooting && assault.BreachSeen);
        /// <summary>지금 부수러 가는 수성 무기. 없으면 null.</summary>
        public PlacedSiegeWeapon CannonTarget => mode == Mode.ToCannon ? striker.Cannon : null;
        public override bool HasDecided => mode != Mode.Deciding;
        public override bool IsRetreating => retreatRequested && !Fled;
        public override bool IsMidAction => agent == null || !agent.enabled || !agent.isOnNavMesh || (fall != null && fall.IsFalling);
        bool retreatRequested;
        float retreatRemaining;

        // ── 도우미가 쓰는 적 상태 ─────────────────
        internal Mode CurrentMode { get => mode; set => mode = value; }
        /// <summary>다음 판단까지 남은 시간. 0으로 두면 다음 프레임에 바로 판단한다.</summary>
        internal float Think { get => think; set => think = value; }
        internal UnitCombatAI Ai => ai;
        internal NavMeshAgent Agent => agent;
        /// <summary>길찾기 결과를 담는 공용 경로.</summary>
        internal NavMeshPath Path => path;
        internal SiegeSettings Settings => settings;
        internal ConstructionWorld World => world;
        internal Vector2Int Outward => outward;
        internal IReadOnlyList<SiegeLadder> Ladders => liveLadders ?? ladders;
        internal UnitFallController Fall => fall;
        internal WallBreakerAttack WallBreaker => wallBreaker;
        /// <summary>공간 해시 조회 결과를 담는 공용 버퍼. 조회한 함수 안에서만 쓴다.</summary>
        internal List<CharacterActor> SpatialCandidates => spatialCandidates;
        /// <summary>길찾기를 시험할 가까운 상위 후보 버퍼. 조회한 함수 안에서만 쓴다.</summary>
        internal TargetCandidateBuffer<CharacterActor> ReachableCandidates => reachableCandidates;
        internal SiegeLadderClimber Climber => climber;
        internal SiegeLadderCarrier Carrier => carrier;
        internal SiegeStructureStriker Striker => striker;
        internal SiegeArcherShooter Archer => archer;

        /// <summary>판 바깥으로 물러나게 한다. 오르거나 떨어지는 중이면 그 동작이 끝난 뒤 물러난다.</summary>
        public override void Retreat()
        {
            if (Fled || Actor.Health == null || Actor.Health.IsDead) return;
            retreatRequested = true;
        }

        public void Configure(SiegeAttackerRole attackerRole, ConstructionWorld owner, SiegeSettings siegeSettings,
            SiegeLadder[] ladderSpots, Vector2Int outwardDirection)
        {
            role = attackerRole; world = owner; settings = siegeSettings; ladders = ladderSpots; outward = outwardDirection;
            liveLadders = null;
            climber.ForgetChoices();
        }

        /// <summary>프리팹으로 만든 적을 씬의 성과 사다리에 연결한다. 활성화하기 전에 부른다.</summary>
        public override void Bind(ConstructionWorld owner, IReadOnlyList<SiegeLadder> ladderSpots,
            Vector2Int outwardDirection, SiegeSettings battleSettings = null)
        {
            world = owner; liveLadders = ladderSpots ?? new SiegeLadder[0]; outward = outwardDirection;
            climber.ForgetChoices();
            if (battleSettings != null) settings = battleSettings;
            GetComponent<WallBreakerAttack>()?.Bind(owner);
        }

        void Awake()
        {
            Actor = GetComponent<CharacterActor>();
            Actor.ThreatSource = this;
            ai = GetComponent<UnitCombatAI>();
            agent = GetComponent<NavMeshAgent>();
            fall = GetComponent<UnitFallController>();
            path = new NavMeshPath();
            wallBreaker = GetComponent<WallBreakerAttack>();
            wallBreaker?.Bind(world);
        }

        void OnEnable()
        {
            Actor.Died += OnDied;
            Actor.HitReceivedFrom += OnHitReceived;
            carrier.TakeUp(this);
        }

        void OnDisable()
        {
            Actor.Died -= OnDied;
            Actor.HitReceivedFrom -= OnHitReceived;
            ai?.SetHoldChaseSuppressed(false);
            carrier.ReleasePickup(this);
            carrier.HideWithCarrier(this);
            climber.Leave(this);
            wallBreaker?.Clear();
            striker.ClearCannon();
        }

        internal Vector3 OutwardWorld => world.transform.TransformDirection(new Vector3(outward.x, 0f, outward.y)).normalized;

        void Update()
        {
            if (Actor.Health == null || Actor.Health.IsDead) return;
            if (mode == Mode.Climbing) { climber.UpdateClimb(this); return; }
            if (mode == Mode.Falling)
            {
                if (fall != null && fall.IsFalling) return;
                mode = Mode.Deciding;
                think = 0f;
            }
            if (!agent.enabled || !agent.isOnNavMesh) return;
            if (retreatRequested) { UpdateRetreat(); return; }
            think -= Time.deltaTime;
            if (mode == Mode.ToWall && wallBreaker != null && wallBreaker.TargetInvalidated) think = 0f;
            if (mode == Mode.ToGate && striker.GateLost) think = 0f;
            WakeOnSiegeChange();
            if (think <= 0f)
            {
                // AI LOD(PERF-ai-lod)에 맞춰 먼 적은 공성 판단도 드물게 한다(SIEGE-15). 큰 변화는 WakeOnSiegeChange가 바로 깨운다.
                float interval = settings.AttackerDecisionInterval * AILodRules.IntervalMultiplier(ai.LodTier);
                if (!attackerStaggerApplied)
                {
                    attackerStaggerApplied = true;
                    int idx = CharacterActor.ActiveActors.Count <= 2 ? 0 : nextAttackerStagger++;
                    float offset = AIDecisionScheduler.InitialOffset(idx, 8, interval);
                    if (offset > 0f) interval = offset;
                }
                think = interval;
                Decide();
            }
            if (mode == Mode.ToCannon && striker.CannonLost) think = 0f;
            if (mode == Mode.ToGate) striker.StrikeGate(this);
            else if (mode == Mode.ToCannon) striker.StrikeCannon(this);
            else if (mode == Mode.ToWall) wallBreaker?.Tick();
            else if (mode == Mode.Raising && climber.Current != null) Face(-climber.Current.OutwardWorld);
            // 운반병이 고른 자리나 떨어진 사다리에 닿으면 판단 주기를 기다리지 않고 내려놓거나 줍는다(SIEGE-37).
            else if (mode == Mode.Carrying && carrier.IsAtSlot(this)) think = 0f;
            else if (mode == Mode.ToPickup && carrier.IsAtPickup(this)) think = 0f;
        }

        // 길찾기 메시가 바뀌거나(성문·성벽 파괴) 사다리가 서거나 쓰러지면 판단 주기를 기다리지 않고 다시 판단한다(SIEGE-15).
        void WakeOnSiegeChange()
        {
            if (world == null) return;
            int navigation = world.NavigationRevision;
            int ladderMask = CurrentLadderMask();
            if (navigation == seenNavigationRevision && ladderMask == seenLadderMask) return;
            bool first = seenNavigationRevision < 0;
            seenNavigationRevision = navigation;
            seenLadderMask = ladderMask;
            if (!first) think = 0f;
        }

        // 맞으면 AI LOD로 길어진 판단 주기를 기본 주기까지 줄여, 근접 반경 안의 아군에게 늦지 않게 반응한다(SIEGE-15).
        // 화살 한 발마다 판단하지는 않는다(대규모 전투 비용).
        void OnHitReceived(CharacterActor attacker)
        {
            if (attacker != null && mode != Mode.Climbing && settings != null)
                think = Mathf.Min(think, settings.AttackerDecisionInterval);
        }

        void Decide()
        {
            // 지형을 반영하는 동안에는 길 판단이 틀릴 수 있으므로 하던 일을 계속한다.
            if (world.IsRebuilding || world.RebuildPending) return;
            // 사다리를 든 운반병은 싸우지 않고 고른 자리로 간다. 맞아도 계속 걷고, 죽을 때만 사다리를 떨어뜨린다(SIEGE-37).
            if (carrier.Carried != null)
            {
                ai.SetRetaliationSuppressed(true);
                carrier.Decide(this);
                return;
            }
            if (assault.Evaluate(this, out CharacterActor nearest, out bool viaLeash))
            {
                assault.LeashAssault = viaLeash;
                if (mode != Mode.Assault)
                {
                    carrier.ReleasePickup(this);
                    climber.Leave(this);
                    striker.ClearGate();
                    striker.ClearCannon();
                    wallBreaker?.Clear();
                    ai.SetRetaliationSuppressed(false);
                    ai.SetHoldChaseSuppressed(false);
                    mode = Mode.Assault;
                    ai.SetDirective(UnitDirective.Engage, nearest.transform.position);
                }
                // 감지 범위 밖이면 Engage는 제자리에서 기다리므로, 싸울 대상이 없는 동안 가장 가까운
                // 닿는 아군 쪽으로 계속 나아간다. 성문이 부서진 채 시작한 다음 스테이지에서 먼 들판의 적이 서 있던 문제.
                else if (ai.Target == null) ai.SetDirective(UnitDirective.Engage, nearest.transform.position);
                return;
            }
            assault.LeashAssault = false;
            // 근접 반경의 아군이 멀어졌고 돌파구도 없으면 공성 임무로 돌아간다(SIEGE-15).
            // 돌격 때의 교전(Engage) 지시가 남아 계속 쫓지 않게 먼저 멈춘다. 아래 역할 판단이 새 지시를 준다.
            if (mode == Mode.Assault)
            {
                mode = Mode.Deciding;
                ai.SetDirective(UnitDirective.Hold);
            }
            // 걸어서 닿는 아군이 없을 때만 대포를 노린다(Q-21). 궁수는 기존 사격을 유지한다.
            if (role != SiegeAttackerRole.Archer && striker.DecideCannon(this))
            {
                ai.SetRetaliationSuppressed(true);
                return;
            }
            if (mode == Mode.ToCannon) { striker.ClearCannon(); mode = Mode.Deciding; }
            switch (role)
            {
                case SiegeAttackerRole.Ladder:
                    ai.SetRetaliationSuppressed(true);
                    climber.Decide(this);
                    break;
                case SiegeAttackerRole.GateBreaker:
                    ai.SetRetaliationSuppressed(true);
                    striker.DecideGate(this);
                    break;
                case SiegeAttackerRole.WallBreaker:
                    ai.SetRetaliationSuppressed(true);
                    mode = Mode.ToWall;
                    if (wallBreaker != null) wallBreaker.Decide();
                    else if (ai.Directive != UnitDirective.Hold) ai.SetDirective(UnitDirective.Hold);
                    break;
                default:
                    ai.SetRetaliationSuppressed(false);
                    archer.Decide(this);
                    break;
            }
        }

        /// <summary>
        /// 돌격 판단과 같은 기준으로 닿는 아군이 있는지(SIEGE-15). 성 안·성벽 위면 걸어서 닿는 아무 아군, 성 밖 땅이면
        /// 돌파구나 근접 반경 안의 성 밖 아군만 센다. 그래서 멀리 나온 아군 하나 때문에 후퇴도 돌격도 하지 않는 일이 없다.
        /// </summary>
        public override bool CanReachAnyEnemy() => assault.CanReachAnyEnemy(this);

        /// <summary>판단을 멈추고 걸어서 출구로 간다. 길이 없으면 제자리에 선다.</summary>
        public override Vector3 BeginExit(Vector3 exit, float searchRadius)
        {
            Vector3 target = transform.position;
            if (NavMesh.SamplePosition(exit, out NavMeshHit hit, searchRadius, NavMesh.AllAreas)
                && agent.CalculatePath(hit.position, path) && path.corners.Length > 0)
                target = path.corners[path.corners.Length - 1];
            enabled = false;
            ai.SetDirective(UnitDirective.Move, target);
            return target;
        }

        internal CastleFootprint Footprint()
        {
            if (world == null || world.Layout == null) return null;
            if (footprintWorld != world)
            {
                footprintWorld = world;
                footprint.Invalidate();
            }
            footprint.Refresh(world.Layout, world.Grid, world.LayoutRevision, outward);
            return footprint;
        }

        internal Vector2Int CellOf(Vector3 position) => world.Layout.WorldToCell(world.LocalPoint(position));

        internal float HeightAboveGround(Vector3 position) => position.y - world.transform.position.y;

        /// <summary>세워진 사다리 비트 묶음(앞 31개). 사다리가 서거나 쓰러지면 바뀐다.</summary>
        internal int CurrentLadderMask()
        {
            var list = Ladders;
            if (list == null) return 0;
            int mask = 0;
            for (int i = 0; i < list.Count && i < 31; i++)
                if (list[i] != null && list[i].HasWall && list[i].State.Phase == LadderPhase.Up)
                    mask |= 1 << i;
            return mask;
        }

        internal static float FlatDistance(Vector3 a, Vector3 b)
        {
            Vector3 offset = a - b;
            offset.y = 0f;
            return offset.magnitude;
        }

        // ── 사다리 ──────────────────────────────────────────────

        /// <summary>등반 진행도는 유지하면서 현재 사다리 기울기를 따라간다.</summary>
        public void FollowLadderTilt() => climber.FollowTilt(this);

        /// <summary>오르는 중에 사다리가 밀려 쓰러졌다. 그 높이에서 떨어져 낙하 피해를 받는다.</summary>
        public void OnLadderToppled()
        {
            if (mode == Mode.Climbing) climber.Drop(this);
        }

        // ── 사다리 운반(SIEGE-37) ───────────────────────────────

        /// <summary>지금 사다리를 들고 가는지(SIEGE-37). 검증과 외형용.</summary>
        public bool IsCarryingLadder => carrier.Carried != null;
        /// <summary>들고 가는 사다리. 없으면 null.</summary>
        public SiegeLadder CarriedLadder => carrier.Carried;
        /// <summary>운반병이 가는 중인 걸 자리. 고른 자리가 없으면 false.</summary>
        public bool TryGetCarrySlot(out LadderSlot slot) => carrier.TryGetSlot(out slot);

        /// <summary>
        /// 이 적이 들고 나올 사다리를 넘긴다(전투가 적을 만들 때, 활성화하기 전). 적이 판에 나오면 사다리도 함께 나온다.
        /// </summary>
        public void GiveLadder(SiegeLadder ladderToCarry) => carrier.Give(ladderToCarry);

        public static void ResetSlotCatalog() => SiegeLadderCarrier.InvalidateSlots();

        // ── 후퇴 ────────────────────────────────────────────────

        void UpdateRetreat()
        {
            if (mode != Mode.Retreating)
            {
                carrier.ReleasePickup(this);
                climber.Leave(this);
                striker.ClearGate();
                striker.ClearCannon();
                wallBreaker?.Clear();
                mode = Mode.Retreating;
                retreatRemaining = settings.RetreatTimeout;
                if (!TryGetRetreatPoint(out Vector3 point)) { Flee(); return; }
                // 이동 지시는 적을 무시하고 끝까지 간다. 물러나는 동안 싸우지 않는다.
                ai.SetRetaliationSuppressed(true);
                ai.SetDirective(UnitDirective.Move, point);
                return;
            }
            retreatRemaining -= Time.deltaTime;
            // 도착하거나 더 갈 길이 없으면 이동 지시가 중지로 바뀐다. 길이 막혀 오래 걸려도 떠난 것으로 본다.
            if (retreatRemaining <= 0f || ai.Directive != UnitDirective.Move) Flee();
        }

        // 지금 자리에서 성 바깥 방향으로 판 끝, 이미 끝을 지났으면 지금 자리보다 더 바깥으로 간 지점(SiegeRetreatRules).
        // 그 자리가 걸을 수 없는 곳이면 지금 자리 쪽으로 당기며 가장 먼 걸을 수 있는 곳을 찾는다.
        bool TryGetRetreatPoint(out Vector3 point)
        {
            Vector3 here = world.LocalPoint(transform.position);
            float size = world.Grid.CellSize;
            Vector3 local = SiegeRetreatRules.LocalPoint(here, outward, world.Grid.Width * size, world.Grid.Depth * size,
                settings.RetreatEdgeMargin, settings.RetreatOutwardDistance);
            Vector3 back = here - local;
            back.y = 0f;
            const float stepBack = 2f;
            int steps = Mathf.CeilToInt(back.magnitude / stepBack);
            for (int i = 0; i <= steps; i++)
            {
                Vector3 probe = steps == 0 ? local : Vector3.Lerp(local, new Vector3(here.x, 0f, here.z), (float)i / steps);
                if (!NavMesh.SamplePosition(world.transform.TransformPoint(probe), out NavMeshHit hit, 4f, NavMesh.AllAreas)) continue;
                point = hit.position;
                return true;
            }
            point = default;
            return false;
        }

        void Flee()
        {
            Fled = true;
            // 꺼지면 대상 후보 목록에서도 빠진다.
            gameObject.SetActive(false);
        }

        // ── 궁수 ────────────────────────────────────────────────

        /// <summary>검증용: 궁수가 지금 잠시 빼 둔(가려져 다가가지 않는) 수비병인지(SIEGE-34).</summary>
        public bool IsAvoidingBlockedTarget(CharacterActor target) => archer.IsAvoiding(target);

        internal void Face(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(direction);
        }

        void OnDied()
        {
            bool climbing = mode == Mode.Climbing;
            // 든 사다리는 죽은 자리에 떨어진다. 다른 사다리 적이 주워 갈 수 있다(SIEGE-37).
            carrier.DropOnDeath(this);
            carrier.ReleasePickup(this);
            climber.Leave(this);
            mode = Mode.Deciding;
            // 오르다 죽으면 그 자리에 떠 있지 않고 떨어진다.
            if (climbing && fall != null) fall.BeginFall(false);
        }
    }
}
