using ProjectNeo.Controls;
using System.Collections.Generic;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectNeo.Siege
{
    /// <summary>
    /// 사다리 하나. 프로토타입 씬에서는 맵에 고정된 자리에 놓이고, Game 전투에서는 사다리 적이 들고 와서
    /// 고른 빈틈 자리에 내려놓는다(SIEGE-37, <see cref="IsLoose"/>). 그 칸에 성벽이 있을 때만 쓸 수 있다.
    /// 적이 밑에서 세우고 한 명씩 오르며, 성벽 위의 아군이 밀어 쓰러뜨린다. 외형은 Visual 자식이 맡는다.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public sealed class SiegeLadder : MonoBehaviour
    {
        [SerializeField] ConstructionWorld world;
        [SerializeField] SiegeSettings settings;
        [SerializeField] Vector2Int cell;
        // 성 바깥을 향하는 격자 방향.
        [SerializeField] Vector2Int outward = new Vector2Int(0, 1);
        readonly HashSet<SiegeAttackerBrain> crowd = new HashSet<SiegeAttackerBrain>();
        SiegeAttackerBrain raiser;
        SiegeAttackerBrain climber;
        readonly LadderTraffic<CharacterActor> traffic = new LadderTraffic<CharacterActor>();
        readonly List<CharacterActor> removedRequests = new List<CharacterActor>();
        readonly Dictionary<CharacterActor, LadderPushInterruptHandle> aiPushHandles = new Dictionary<CharacterActor, LadderPushInterruptHandle>();
        readonly List<CharacterActor> staleHandles = new List<CharacterActor>();
        // 밀기 후보 검색(PERF-ai-alloc-and-split): 매 프레임 전체 유닛 대신 위쪽 끝 주변 격자 칸만 본다.
        readonly List<CharacterActor> nearbyActors = new List<CharacterActor>();
        // 유닛마다 한 번만 찾아 두는 밀기 관련 부품. 꺼지거나 죽은 유닛은 밀기 핸들과 함께 비운다.
        readonly Dictionary<CharacterActor, PusherParts> pusherParts = new Dictionary<CharacterActor, PusherParts>();

        readonly struct PusherParts
        {
            public readonly bool IsPlayer;
            public readonly LadderTraveller Traveller;
            public readonly UnitCombatAI Ai;
            public bool IsComplete => IsPlayer ? Traveller != null : Ai != null;

            public PusherParts(CharacterActor actor)
            {
                IsPlayer = actor.GetComponent<PlayerInputController>() != null;
                Traveller = IsPlayer ? actor.GetComponent<LadderTraveller>() : null;
                Ai = IsPlayer ? null : actor.GetComponent<UnitCombatAI>();
            }
        }
        CharacterActor sharedRaiser;
        CastleBattlements battlements;
        static readonly List<SiegeLadder> active = new List<SiegeLadder>();
        public static IReadOnlyList<SiegeLadder> Active => active;
        public SiegeSettings Settings => settings;
        public ConstructionWorld World => world;
        public CharacterActor Occupant => traffic.Occupant;
        public IReadOnlyList<CharacterActor> Waiting => traffic.Waiting;
        public IReadOnlyList<CharacterActor> Approaching => traffic.Approaching;
        InputAction push;
        float wallHeight = 3f;
        int supportId;
        public SiegeLadderState State { get; private set; }
        public Vector2Int Cell => cell;
        public int Crowd => crowd.Count;
        /// <summary>플레이어가 밀 수 있는 거리 안에 있고 사다리가 세워져 있는지. 안내 표시에 쓴다.</summary>
        public bool PlayerCanPush { get; private set; }

        public void Configure(ConstructionWorld owner, SiegeSettings siegeSettings, Vector2Int ladderCell, Vector2Int outwardDirection)
        {
            world = owner; settings = siegeSettings; cell = ladderCell; outward = outwardDirection;
        }

        void Awake()
        {
            State = new SiegeLadderState(settings.LadderRaiseSeconds, settings.LadderPushSeconds,
                pushTuning: settings.CreateLadderPushTuning());
            State.Toppled += OnToppled;
            State.ClimberDislodged += OnClimberDislodged;
            push = KeyBindings.Attach(settings.PushLadder.Clone(), KeyActionId.Interact);
            // 사다리 자리는 더 이상 보루·탑 자리를 막지 않는다(SIEGE-37, 사용자 2026-11-28).
        }

        // ── 운반(SIEGE-37) ─────────────────────────────────
        // 걸 자리를 따로 고른 사다리의 빈틈 거리. 없으면 무늬로 정한 기본 빈틈(CrenelOffset)을 쓴다.
        bool hasSlotOffset;
        float slotOffset;
        SiegeAttackerBrain carrier;
        SiegeAttackerBrain fetcher;
        bool hasClaim;
        LadderSlot claimedSlot;
        Vector3 loosePosition;
        Vector3 looseForward = Vector3.forward;
        // 운반병이 사다리를 어깨에 메는 높이(외형).
        const float CarryHeight = 1.3f;
        const float GroundLift = 0.08f;

        /// <summary>아직 성벽 자리에 걸리지 않은 사다리인지: 운반 중이거나 운반병이 죽어 떨어져 있다.</summary>
        public bool IsLoose => State != null && State.Phase == LadderPhase.Carried;
        /// <summary>지금 들고 가는 운반병. 없으면 null.</summary>
        public SiegeAttackerBrain Carrier => carrier;
        /// <summary>떨어진 사다리가 놓인 자리, 또는 운반 중이면 운반병의 자리.</summary>
        public Vector3 LoosePosition => loosePosition;
        /// <summary>운반병이 가는 중인 자리를 다른 운반병이 고르지 않도록 맡아 둔 자리.</summary>
        public bool TryGetClaimedSlot(out LadderSlot slot) { slot = claimedSlot; return IsLoose && hasClaim; }

        /// <summary>떨어진 채 아무도 들거나 주우러 가지 않는 사다리인지. <paramref name="asker"/>가 주우러 가는 중이면 그 유닛에게는 비어 있다.</summary>
        public bool IsFreeToPickUp(SiegeAttackerBrain asker) => IsLoose && carrier == null
            && (fetcher == null || fetcher == asker || !fetcher.isActiveAndEnabled || fetcher.Actor == null || !Alive(fetcher.Actor));

        /// <summary>떨어진 사다리를 주우러 간다고 맡는다. 이미 다른 유닛이 맡았으면 실패한다.</summary>
        public bool TryClaimPickup(SiegeAttackerBrain unit)
        {
            if (unit == null || !IsFreeToPickUp(unit)) return false;
            fetcher = unit;
            return true;
        }

        public void ReleasePickup(SiegeAttackerBrain unit) { if (fetcher == unit) fetcher = null; }

        /// <summary>운반병이 사다리를 든다(생성 직후 또는 떨어진 사다리를 주웠을 때).</summary>
        public bool Lift(SiegeAttackerBrain unit)
        {
            if (unit == null || State == null || !State.TryLift()) return false;
            carrier = unit;
            fetcher = null;
            hasClaim = false;
            TrackCarrier();
            return true;
        }

        /// <summary>운반병이 죽어 사다리를 그 자리에 떨어뜨린다. 다른 사다리 적이 주울 수 있다.</summary>
        public void DropLoose(SiegeAttackerBrain unit)
        {
            if (carrier != unit || unit == null) return;
            TrackCarrier();
            carrier = null;
            hasClaim = false;
        }

        public void Claim(LadderSlot slot) { claimedSlot = slot; hasClaim = true; }
        public void ClearClaim() => hasClaim = false;

        /// <summary>운반한 사다리를 고른 빈틈 자리에 내려놓는다. 이후 바닥에 놓인 사다리로 세우기를 기다린다.</summary>
        public bool PlaceAt(LadderSlot slot)
        {
            if (!IsLoose) return false;
            cell = slot.Cell; outward = slot.Outward;
            hasSlotOffset = true; slotOffset = slot.Offset;
            supportId = 0; storeys = 0;
            carrier = null; fetcher = null; hasClaim = false;
            return State.TryPlace();
        }

        void TrackCarrier()
        {
            if (carrier == null) return;
            loosePosition = carrier.transform.position;
            Vector3 forward = carrier.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.0001f) looseForward = forward.normalized;
        }

        /// <summary>운반 중이거나 떨어진 사다리의 외형 자세: 한쪽 끝과 놓인 방향(수평).</summary>
        public bool TryGetLoosePose(out Vector3 foot, out Vector3 direction)
        {
            direction = looseForward;
            float half = (settings != null ? settings.CarriedLadderLength : 6f) * 0.5f;
            foot = loosePosition + Vector3.up * (carrier != null ? CarryHeight : GroundLift) - looseForward * half;
            return IsLoose;
        }

        public float LooseLength => settings != null ? settings.CarriedLadderLength : 6f;

        void OnEnable() { push.Enable(); active.Add(this); }
        void OnDisable()
        {
            active.Remove(this);
            push.Disable();
            State.Topple();
            traffic.Clear();
            sharedRaiser = null;
            ClearAiPushHandles();
            LadderDefenseDirector.Release(this);
        }
        void OnDestroy()
        {
            ClearAiPushHandles();
            if (State != null)
            {
                State.Toppled -= OnToppled;
                State.ClimberDislodged -= OnClimberDislodged;
            }
            if (push != null) push.Dispose();
        }

        public bool HasWall
        {
            get
            {
                // 운반 중이거나 떨어져 놓인 사다리는 아직 어느 성벽에도 걸리지 않았다(SIEGE-37).
                if (State == null || State.Phase == LadderPhase.Carried) return false;
                BuildPlacement placement = world.Layout != null ? world.Layout.Top(cell) : null;
                if (placement == null || placement.Definition.Kind != BuildPieceKind.Wall) return false;
                float height = placement.Elevation + placement.Definition.Height;
                if (supportId != 0 && (supportId != placement.Id || !Mathf.Approximately(wallHeight, height)))
                    State?.Topple();
                supportId = placement.Id;
                if (!Mathf.Approximately(wallHeight, height) || storeys == 0)
                {
                    wallHeight = height;
                    // 층수에 따라 세우기·오르기 시간이 정해진다(SIEGE-21). 한 층 높이는 그 칸 성벽 조각의 높이다.
                    storeys = LadderScaleRules.Storeys(height, placement.Definition.Height);
                    State?.ConfigureRaiseSeconds(LadderScaleRules.RaiseSeconds(storeys,
                        settings.LadderRaiseSeconds, settings.LadderRaiseSecondsPerExtraStorey));
                }
                // 무게중심이 발 바로 위에 오는 실제 수직 각도를 규칙에 전달한다.
                float angle = Vector3.Angle(OutwardWorld, EdgePoint - BasePoint);
                State?.ConfigureBalancePoint(angle > 0f ? Mathf.Clamp01(90f / angle) : 1f);
                return true;
            }
        }

        public float WallHeight => wallHeight;
        // 마지막으로 본 받침 성벽의 층수. 0이면 아직 보지 않았다.
        int storeys;
        /// <summary>받침 성벽의 층수(최소 1). <see cref="HasWall"/>을 읽을 때 갱신된다.</summary>
        public int Storeys => Mathf.Max(1, storeys);
        /// <summary>이 사다리를 바닥부터 위쪽 끝까지 오르는 시간: 층당 시간 × 층수(SIEGE-21).</summary>
        public float ClimbSeconds => LadderScaleRules.ClimbSeconds(Storeys, settings.LadderClimbSecondsPerStorey);
        /// <summary>이 사다리를 끝까지 세우는 시간: 기본 시간 + 추가 층마다 더하는 시간(SIEGE-21).</summary>
        public float RaiseSeconds => State != null ? State.RaiseSeconds
            : LadderScaleRules.RaiseSeconds(Storeys, settings.LadderRaiseSeconds, settings.LadderRaiseSecondsPerExtraStorey);
        public void ResetBattle()
        {
            if (State == null) return;
            State.Topple();
            traffic.Clear(); sharedRaiser = null;
            ClearAiPushHandles();
            crowd.Clear(); raiser = null; climber = null; supportId = 0; storeys = 0; PlayerCanPush = false;
            hostileAtTop = false;
            LadderDefenseDirector.Release(this);
        }

        void ClearAiPushHandles()
        {
            foreach (var pair in aiPushHandles) pair.Value.Dispose();
            aiPushHandles.Clear();
            pusherParts.Clear();
        }
        public Vector3 OutwardWorld => world.transform.TransformDirection(new Vector3(outward.x, 0f, outward.y)).normalized;

        // 킷 흉벽은 면 가운데가 솟은 돌이라 가장 가까운 빈틈으로 면을 따라 옮긴다(SIEGE-20).
        // 운반병이 건 사다리는 고른 빈틈 자리를 쓴다(SIEGE-37).
        Vector3 Point(float fromCenter, float height) => SlotPoint(world, cell, outward,
            hasSlotOffset ? slotOffset : CrenelOffset, fromCenter, height);

        static Vector3 SlotPoint(ConstructionWorld owner, Vector2Int slotCell, Vector2Int slotOutward, float along,
            float fromCenter, float height)
        {
            float size = owner.Grid.CellSize;
            var center = new Vector3((slotCell.x + 0.5f) * size, height, (slotCell.y + 0.5f) * size);
            Vector3 side = slotOutward.x != 0 ? new Vector3(0f, 0f, along) : new Vector3(along, 0f, 0f);
            return owner.transform.TransformPoint(center + side + new Vector3(slotOutward.x, 0f, slotOutward.y) * fromCenter);
        }

        /// <summary>
        /// 그 칸·면·빈틈 자리에 사다리를 걸면 생길 사다리 밑과 위쪽 끝 자리(SIEGE-37). 맨 위 조각이 성벽이 아니면 false.
        /// 서 있는 사다리의 <see cref="BasePoint"/>·<see cref="TopPoint"/>와 같은 식이다.
        /// </summary>
        public static bool TryDescribeSlot(ConstructionWorld owner, SiegeSettings siegeSettings, CastleBattlements castleBattlements,
            Vector2Int slotCell, Vector2Int slotOutward, float offset, out Vector3 basePoint, out Vector3 topPoint)
        {
            basePoint = topPoint = default;
            BuildPlacement placement = owner != null && owner.Layout != null ? owner.Layout.Top(slotCell) : null;
            if (placement == null || placement.Definition.Kind != BuildPieceKind.Wall || siegeSettings == null) return false;
            float wallTop = placement.Elevation + placement.Definition.Height;
            float sill = castleBattlements != null ? castleBattlements.SillHeightAt(slotCell, slotOutward) : 0f;
            float half = owner.Grid.CellSize * 0.5f;
            basePoint = SlotPoint(owner, slotCell, slotOutward, offset, half + FootDistanceFor(siegeSettings, wallTop + sill), 0f);
            topPoint = SlotPoint(owner, slotCell, slotOutward, offset, half - siegeSettings.LadderTopInset, wallTop);
            return true;
        }

        float CrenelOffset
        {
            get
            {
                if (battlements == null && world != null) battlements = world.GetComponent<CastleBattlements>();
                return battlements != null ? battlements.LadderCrenelOffset : 0f;
            }
        }

        /// <summary>
        /// 적이 사다리를 세우고 오르기 시작하는 땅 위의 자리. 위쪽 끝 높이에 맞춰 정한 기울기가 되도록 성벽에서 떼며,
        /// 최소 거리는 <see cref="SiegeSettings.LadderBaseOffset"/>이다(SIEGE-21).
        /// </summary>
        public Vector3 BasePoint => Point(world.Grid.CellSize * 0.5f + FootDistance, 0f);

        // 성벽 바깥면에서 위쪽 끝까지의 수평 거리.
        const float EdgeOffset = 0.35f;

        float FootDistance => FootDistanceFor(settings, wallHeight + SillHeight);

        static float FootDistanceFor(SiegeSettings siegeSettings, float topHeight) => Mathf.Max(siegeSettings.LadderBaseOffset,
            EdgeOffset + LadderScaleRules.FootRun(topHeight, siegeSettings.LadderLeanDegrees));
        /// <summary>
        /// 사다리 위쪽 끝. 성벽 바깥면 바로 앞이며, 성가퀴가 있으면 빈틈의 받침 높이에 걸린다(SIEGE-10, 빈틈 자리는 SIEGE-20).
        /// 다 오른 유닛은 받침을 넘어 <see cref="TopPoint"/>로 내려선다.
        /// </summary>
        public Vector3 EdgePoint => Point(world.Grid.CellSize * 0.5f + EdgeOffset, wallHeight + SillHeight);

        float SillHeight
        {
            get
            {
                if (battlements == null && world != null) battlements = world.GetComponent<CastleBattlements>();
                return battlements != null ? battlements.SillHeightAt(cell, outward) : 0f;
            }
        }
        /// <summary>다 오른 유닛이 올라서는 성벽 위의 자리.</summary>
        public Vector3 TopPoint => Point(world.Grid.CellSize * 0.5f - settings.LadderTopInset, wallHeight);

        /// <summary>외형과 탑승자가 공유하는 현재 사다리 방향.</summary>
        public Vector3 CurrentDirection => Vector3.Slerp(OutwardWorld,
            (EdgePoint - BasePoint).normalized, State.RaisedFraction);

        /// <summary>사다리 접점만 기울이고, 몸과 접근 여유의 방향은 유지한다.</summary>
        public Vector3 FollowTilt(Vector3 raisedPosition)
        {
            Vector3 raisedDirection = (EdgePoint - BasePoint).normalized;
            float along = Mathf.Max(0f, Vector3.Dot(raisedPosition - BasePoint, raisedDirection));
            // 사용 반경에서 막 탑승한 적의 접근 오프셋까지 회전하면 발이 땅 아래로 들어간다.
            // 접점 이동분만 적용해 그 여유는 월드 공간에 남겨 둔다.
            return raisedPosition + (CurrentDirection - raisedDirection) * along;
        }

        /// <summary>사다리에서 분리될 때 외형과 겹치지 않는 시작 위치와 바깥쪽 낙하 속도를 반환한다.</summary>
        public bool TryGetFallMotion(Vector3 currentPosition, out Vector3 separatedPosition, out Vector3 outwardVelocity)
        {
            separatedPosition = currentPosition;
            outwardVelocity = Vector3.zero;
            if (world == null || settings == null || !HasWall) return false;
            separatedPosition = ComputeFallSeparation(currentPosition, BasePoint, CurrentDirection, OutwardWorld, settings.LadderFallClearance);
            outwardVelocity = OutwardWorld * settings.LadderFallOutwardSpeed;
            return true;
        }

        /// <summary>현재 사다리 축에서 바깥쪽 법선 방향으로 최소 간격만큼 떨어뜨린 위치를 계산한다.</summary>
        public static Vector3 ComputeFallSeparation(Vector3 position, Vector3 basePoint,
            Vector3 ladderDirection, Vector3 outwardWorld, float minClearance)
        {
            if (minClearance <= 0f) return position;
            Vector3 flatOutward = new Vector3(outwardWorld.x, 0f, outwardWorld.z);
            if (flatOutward.sqrMagnitude < 0.0001f) return position;
            flatOutward.Normalize();

            Vector3 dir = ladderDirection.sqrMagnitude > 0.0001f ? ladderDirection.normalized : Vector3.up;
            float along = Mathf.Max(0f, Vector3.Dot(position - basePoint, dir));
            Vector3 railPoint = basePoint + dir * along;
            float currentOutward = Vector3.Dot(position - railPoint, flatOutward);
            if (currentOutward >= minClearance) return position;
            return position + flatOutward * (minClearance - currentOutward);
        }

        public void Join(SiegeAttackerBrain unit) => crowd.Add(unit);

        public void Leave(SiegeAttackerBrain unit)
        {
            if (unit != null) Leave(unit.Actor);
            crowd.Remove(unit);
            if (raiser == unit) raiser = null;
            if (climber == unit) { climber = null; State.EndClimb(); }
        }

        public bool IsRaiser(SiegeAttackerBrain unit) => raiser == unit && unit != null;

        /// <summary>바닥에 놓인 사다리를 세우기 시작한다. 이미 다른 유닛이 세우고 있으면 실패한다.</summary>
        public bool TryRaise(SiegeAttackerBrain unit)
        {
            if (!HasWall || State.Phase == LadderPhase.Up || State.IsSettling) return false;
            if (Alive(sharedRaiser) && IsNear(sharedRaiser, false)) return false;
            if (raiser != null && raiser != unit && IsNearBase(raiser)) return false;
            raiser = unit;
            return true;
        }

        public bool TryBeginClimb(SiegeAttackerBrain unit)
        {
            if (unit == null || !TryEnter(unit.Actor)) return false;
            climber = unit;
            unit.Actor.SetOnLadder(true);
            return true;
        }

        public bool IsNear(CharacterActor actor, bool upper)
        {
            if (actor == null) return false;
            Vector3 delta = actor.transform.position - (upper ? TopPoint : BasePoint);
            float height = Mathf.Abs(delta.y); delta.y = 0f;
            return height <= settings.LadderHeightTolerance && delta.sqrMagnitude <= settings.LadderUseRadius * settings.LadderUseRadius;
        }

        public bool TryEnter(CharacterActor actor)
        {
            if (!HasWall || !Alive(actor) || State.IsSettling
                || (!IsNear(actor, false) && !IsNear(actor, true))) return false;
            traffic.Join(actor);
            if (!State.CanBoard || State.HasClimber || !traffic.TryEnter(actor)) return false;
            if (State.TryBeginClimb()) return true;
            traffic.Leave(actor);
            return false;
        }

        public void Reserve(CharacterActor actor)
        {
            if (Alive(actor)) traffic.Reserve(actor);
        }

        public void Unreserve(CharacterActor actor) => traffic.Unreserve(actor);

        /// <summary>이 사다리를 점유·대기·접근 예약 중인 인원(<paramref name="actor"/> 본인 제외, BUG-ai-core-defects).</summary>
        public int PlannedCrowdExcluding(CharacterActor actor) => traffic.PlannedLoad(actor);

        public void Leave(CharacterActor actor)
        {
            bool occupied = traffic.Occupant == actor;
            traffic.Leave(actor);
            if (actor != null) actor.SetOnLadder(false);
            if (occupied) State.EndClimb();
            if (sharedRaiser == actor) sharedRaiser = null;
        }

        public bool TryRaise(CharacterActor actor)
        {
            if (!HasWall || !Alive(actor) || !IsNear(actor, false)
                || State.Phase == LadderPhase.Up || State.IsSettling) return false;
            if (raiser != null && IsNearBase(raiser)) return false;
            if (Alive(sharedRaiser) && sharedRaiser != actor && IsNear(sharedRaiser, false)) return false;
            sharedRaiser = actor;
            return true;
        }

        public void StopRaising(CharacterActor actor) { if (sharedRaiser == actor) sharedRaiser = null; }
        static bool Alive(CharacterActor actor) => actor != null && actor.isActiveAndEnabled && actor.Health != null && !actor.Health.IsDead;
        bool FriendlyUse
        {
            get
            {
                if (Alive(traffic.Occupant) && traffic.Occupant.Team == CombatTeam.Allied) return true;
                IReadOnlyList<CharacterActor> waiting = traffic.Waiting;
                for (int i = 0; i < waiting.Count; i++)
                    if (Alive(waiting[i]) && waiting[i].Team == CombatTeam.Allied) return true;
                return false;
            }
        }

        void CleanTraffic()
        {
            removedRequests.Clear();
            foreach (var actor in traffic.Approaching)
                if (!Alive(actor)) removedRequests.Add(actor);
            foreach (var actor in removedRequests) traffic.Unreserve(actor);
            removedRequests.Clear();
            foreach (var actor in traffic.Waiting)
                if (!Alive(actor) || (!IsNear(actor, false) && !IsNear(actor, true))) removedRequests.Add(actor);
            foreach (var actor in removedRequests) Leave(actor);
            if (!ReferenceEquals(traffic.Occupant, null) && !Alive(traffic.Occupant)) Leave(traffic.Occupant);
        }

        bool IsNearBase(SiegeAttackerBrain unit)
        {
            if (unit == null || !unit.isActiveAndEnabled || unit.Actor.Health == null || unit.Actor.Health.IsDead) return false;
            Vector3 offset = unit.transform.position - BasePoint;
            offset.y = 0f;
            return offset.sqrMagnitude <= settings.LadderUseRadius * settings.LadderUseRadius;
        }

        void Update()
        {
            PlayerCanPush = false;
            TickAiPushHandles(Time.deltaTime);
            CleanTraffic();
            if (IsLoose)
            {
                // 운반병이 없어졌으면(풀로 돌아감 등) 마지막 자리에 떨어진 것으로 본다.
                if (carrier != null && (!carrier.isActiveAndEnabled || !Alive(carrier.Actor))) carrier = null;
                TrackCarrier();
                return;
            }
            if (!HasWall)
            {
                // 받치던 성벽이 사라지면 사다리도 쓰러지고 오르던 유닛은 떨어진다.
                State.Topple();
                raiser = null;
                return;
            }
            if (raiser != null && !IsNearBase(raiser)) raiser = null;
            if (!Alive(sharedRaiser) || !IsNear(sharedRaiser, false)) sharedRaiser = null;
            int pushers = 0; bool blocked = false;
            if (State.Phase == LadderPhase.Up) FindPushers(out pushers, out blocked);
            hostileAtTop = blocked;
            State.Tick(Time.deltaTime, raiser != null || sharedRaiser != null, pushers, blocked);
            if (State.Phase == LadderPhase.Up) { raiser = null; sharedRaiser = null; }
            LadderDefenseDirector.Tick(this);
        }

        // ── 성벽 위 사다리 방어(SIEGE-31) ─────────────────

        // 지난 갱신에서 올라온 적이 밀기를 막고 있었는지.
        bool hostileAtTop;

        /// <summary>아군이 밀러 올 만한 사다리인지: 세워져 있고(넘어가는 중이 아님) 받치는 성벽이 있다.</summary>
        public bool IsDefendable => isActiveAndEnabled && world != null && State != null
            && State.Phase == LadderPhase.Up && !State.IsSettling && HasWall;

        /// <summary>
        /// 남는 수비병이 출구를 둘러쌀 때인지: 오르는 적이 사다리 높이의 기준 비율 이상 올라왔거나, 올라온 적이 밀기를 막고 있다.
        /// </summary>
        public bool NeedsChokepoint
        {
            get
            {
                CharacterActor occupant = traffic.Occupant;
                bool hostileClimbing = Alive(occupant) && occupant.Team == CombatTeam.Hostile;
                float fraction = hostileClimbing
                    ? LadderDefenseRules.ClimbFraction(occupant.transform.position.y, BasePoint.y, EdgePoint.y) : 0f;
                return LadderDefenseRules.NeedsChokepoint(hostileClimbing, fraction,
                    settings.LadderChokepointClimbFraction, hostileAtTop);
            }
        }

        /// <summary>배정 계산용 자리를 채운다. NavMesh 위 같은 높이에 있는 밀기 자리·길목 자리만 넣는다.</summary>
        public void FillDefenseSite(LadderDefenseSite site)
        {
            Vector3 top = TopPoint;
            Vector3 outwardWorld = OutwardWorld;
            site.Reset(top, NeedsChokepoint);
            for (int i = 0; i < settings.LadderDefenseMaxPushers; i++)
            {
                Vector3 spot = LadderDefenseRules.PushSpot(top, outwardWorld, i, settings.LadderPushSpotSpacing);
                if (TrySampleWallTop(spot, out Vector3 sampled)
                    && HoldDutyRules.IsNear(sampled, top, settings.LadderPushRadius, settings.LadderHeightTolerance))
                    site.PushSpots.Add(sampled);
            }
            int slots = settings.LadderChokepointSlots;
            for (int i = 0; i < slots; i++)
            {
                Vector3 slot = LadderDefenseRules.ChokepointSlot(top, outwardWorld, settings.LadderChokepointRadius, slots, i);
                if (TrySampleWallTop(slot, out Vector3 sampled)) site.ChokeSpots.Add(sampled);
            }
        }

        const float DefenseSpotSampleDistance = 0.75f;

        int defendersAtTop;
        int defendersAtTopFrame = -1;

        /// <summary>
        /// 위쪽 끝 둘레(막힘 반경, 성벽 높이)에 선 살아 있는 아군 수(SIEGE-34 사다리 고르기). 여러 적이 같은 프레임에 물어도 한 번만 센다.
        /// </summary>
        public int DefendersAtTop
        {
            get
            {
                if (defendersAtTopFrame == Time.frameCount) return defendersAtTop;
                defendersAtTopFrame = Time.frameCount;
                defendersAtTop = 0;
                if (world == null || settings == null) return 0;
                Vector3 top = TopPoint;
                CombatSpatialIndex.QueryTeam(CombatTeam.Allied, top, settings.LadderBlockRadius, nearbyActors);
                for (int i = 0; i < nearbyActors.Count; i++)
                    if (Alive(nearbyActors[i]) && IsAtTop(nearbyActors[i], top, settings.LadderBlockRadius)) defendersAtTop++;
                return defendersAtTop;
            }
        }

        static bool TrySampleWallTop(Vector3 point, out Vector3 sampled)
        {
            sampled = point;
            if (!UnityEngine.AI.NavMesh.SamplePosition(point, out UnityEngine.AI.NavMeshHit hit, DefenseSpotSampleDistance,
                    UnityEngine.AI.NavMesh.AllAreas)
                || Mathf.Abs(hit.position.y - point.y) > DefenseSpotSampleDistance) return false;
            sampled = hit.position;
            return true;
        }

        void TickAiPushHandles(float deltaTime)
        {
            PruneStalePushers();
            foreach (var pair in aiPushHandles)
            {
                pair.Value.SetPushing(false, settings.LadderPushPoise, settings.LadderPushInterruptCooldown);
                pair.Value.Tick(deltaTime);
            }
        }

        // 죽었거나 꺼진(풀로 돌아간) 유닛의 밀기 핸들과 부품 캐시를 놓는다. 두지 않으면 전투가 길수록 계속 쌓인다.
        void PruneStalePushers()
        {
            staleHandles.Clear();
            foreach (var pair in aiPushHandles)
                if (!Alive(pair.Key)) staleHandles.Add(pair.Key);
            foreach (CharacterActor actor in staleHandles)
            {
                aiPushHandles[actor].Dispose();
                aiPushHandles.Remove(actor);
            }
            staleHandles.Clear();
            foreach (var pair in pusherParts)
                if (!Alive(pair.Key)) staleHandles.Add(pair.Key);
            foreach (CharacterActor actor in staleHandles) pusherParts.Remove(actor);
            staleHandles.Clear();
        }

        // 부품은 생성 뒤에 붙기도 한다(플레이어의 LadderTraveller 등). 필요한 부품이 아직 없으면 다시 찾는다.
        PusherParts PartsOf(CharacterActor actor)
        {
            if (!pusherParts.TryGetValue(actor, out PusherParts parts) || !parts.IsComplete)
            {
                parts = new PusherParts(actor);
                pusherParts[actor] = parts;
            }
            return parts;
        }

        /// <summary>위쪽 끝에서 함께 밀 수 있는 아군 수와, 올라온 적 때문에 밀기가 막혔는지 센다.</summary>
        void FindPushers(out int pushers, out bool blocked)
        {
            pushers = 0; blocked = false;
            Vector3 top = TopPoint;
            bool friendlyUse = FriendlyUse;
            // 올라온 적이 있으면 아군은 그 적과 싸우느라 밀지 못한다.
            CombatSpatialIndex.QueryTeam(CombatTeam.Hostile, top, settings.LadderBlockRadius, nearbyActors);
            for (int i = 0; i < nearbyActors.Count && !blocked; i++)
                if (IsAtTop(nearbyActors[i], top, settings.LadderBlockRadius)) blocked = true;
            // 플레이어는 격자 대신 직접 본다. 격자는 충돌체 경계로 자리를 잡아 순간 이동 직후에는 늦을 수 있다.
            // 인터페이스 목록을 foreach로 돌면 열거자가 매번 할당되므로 번호로 돈다.
            IReadOnlyList<PlayerInputController> players = PlayerInputController.Active;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerInputController player = players[i];
                CharacterActor actor = player != null ? player.Actor : null;
                if (!Alive(actor) || actor.Team == CombatTeam.Hostile || !IsAtTop(actor, top, settings.LadderPushRadius)) continue;
                PlayerCanPush = !State.IsSettling;
                LadderTraveller traveller = PartsOf(actor).Traveller;
                if (traveller != null && traveller.IsHoldingTopple(this) && !friendlyUse) pushers++;
            }
            CombatSpatialIndex.QueryTeam(CombatTeam.Allied, top, settings.LadderPushRadius, nearbyActors);
            for (int i = 0; i < nearbyActors.Count; i++)
            {
                CharacterActor actor = nearbyActors[i];
                if (!IsAtTop(actor, top, settings.LadderPushRadius)) continue;
                PusherParts parts = PartsOf(actor);
                if (parts.IsPlayer) continue;
                if (parts.Ai == null || friendlyUse) continue;
                // 성벽 아래처럼 닿지 않거나 먼 대상 때문에 밀기를 멈추지 않는다(SIEGE-31). 출구 둘레 적과 싸우거나 공격 중이면 빠진다.
                CharacterActor aiTarget = parts.Ai.Target;
                bool ranged = actor.Profile != null && actor.Profile.AttackKind == AttackKind.Projectile;
                bool targetAtExit = aiTarget != null && HoldDutyRules.IsNear(aiTarget.transform.position, top,
                    settings.LadderBlockRadius, settings.LadderHeightTolerance);
                bool holding = parts.Ai.Directive == UnitDirective.Hold;
                if (!LadderDefenseRules.CountsAsAiPusher(actor.IsAttacking, aiTarget != null, ranged, holding, targetAtExit))
                    continue;
                if (!aiPushHandles.TryGetValue(actor, out var handle))
                {
                    handle = new LadderPushInterruptHandle(actor);
                    aiPushHandles[actor] = handle;
                }
                if (handle.IsOnCooldown) continue;
                handle.SetPushing(true, settings.LadderPushPoise, settings.LadderPushInterruptCooldown);
                pushers++;
            }
            if (blocked || friendlyUse) PlayerCanPush = false;
        }

        // 위쪽 끝에서 높이 허용치 안, 수평 반경 안에 서 있는 같은 장면의 유닛인지. 오르는 중인 유닛은 빼고 센다.
        bool IsAtTop(CharacterActor actor, Vector3 top, float radius)
        {
            if (actor == null || actor.gameObject.scene != gameObject.scene) return false;
            if (climber != null && actor == climber.Actor) return false;
            Vector3 offset = actor.transform.position - top;
            if (Mathf.Abs(offset.y) > settings.LadderHeightTolerance) return false;
            offset.y = 0f;
            return offset.sqrMagnitude <= radius * radius;
        }

        void OnToppled(bool hadClimber)
        {
            hostileAtTop = false;
            LadderDefenseDirector.Release(this);
            ReleaseOccupant(false);
            traffic.Clear(); sharedRaiser = null;
            raiser = null;
        }

        void OnClimberDislodged() => ReleaseOccupant(true);

        void ReleaseOccupant(bool followTilt)
        {
            CharacterActor occupant = traffic.Occupant;
            traffic.Leave(occupant);
            SiegeAttackerBrain fallen = climber;
            climber = null;
            if (fallen != null)
            {
                if (followTilt) fallen.FollowLadderTilt();
                fallen.OnLadderToppled();
            }
            if (occupant != null)
            {
                occupant.SetOnLadder(false);
                var traveller = occupant.GetComponent<LadderTraveller>();
                if (followTilt) traveller?.FollowLadderTilt();
                traveller?.OnToppled();
            }
        }
    }
}
