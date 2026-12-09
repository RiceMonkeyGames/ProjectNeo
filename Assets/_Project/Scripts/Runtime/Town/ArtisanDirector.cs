using System.Collections.Generic;
using ProjectNeo.Flow;
using ProjectNeo.Run;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Town
{
    /// <summary>ART-09: 런 장인 수와 작업 큐를 주민 표시로 옮긴다. 주문 진행·유닛 집계는 바꾸지 않는다.</summary>
    public sealed class ArtisanDirector : MonoBehaviour
    {
        [SerializeField] TownDirector town;
        [SerializeField] ArtisanSettings settings;
        [SerializeField] GameBuildEconomy economy;
        [SerializeField] ConstructionWorld world;
        [SerializeField] Vector3 gatheringPoint;
        readonly List<TownResident> artisans = new List<TownResident>();
        readonly List<WorkOrder> orders = new List<WorkOrder>();
        readonly List<WorkOrder> assignments = new List<WorkOrder>();
        readonly List<WorkOrder> travellingTo = new List<WorkOrder>();
        readonly List<int> revisions = new List<int>();
        GameFlow flow;
        RunState subscribed;
        float retry;

        public IReadOnlyList<TownResident> Artisans => artisans;
        public IReadOnlyList<WorkOrder> Assignments => assignments;
        public ArtisanSettings Settings => settings;
        public Vector3 GatheringPoint => gatheringPoint;

        public void Configure(TownDirector residents, ArtisanSettings config, GameBuildEconomy build,
            ConstructionWorld castle, Vector3 home)
        { town = residents; settings = config; economy = build; world = castle; gatheringPoint = home; }

        void OnEnable()
        {
            flow = GameSession.Flow;
            flow.PhaseChanged += Apply;
        }

        void OnDisable()
        {
            if (flow != null) flow.PhaseChanged -= Apply;
            if (subscribed != null) subscribed.Changed -= OnRunChanged;
            subscribed = null;
            foreach (TownResident artisan in artisans) if (artisan != null) artisan.Hide();
        }

        void OnRunChanged() { SyncRoster(); retry = 0f; }

        void SyncRoster()
        {
            RunState state = economy != null && economy.Work != null ? economy.Work.Run : null;
            if (!ReferenceEquals(state, subscribed))
            {
                if (subscribed != null) subscribed.Changed -= OnRunChanged;
                subscribed = state;
                if (subscribed != null) subscribed.Changed += OnRunChanged;
            }
            if (settings == null || settings.Prefab == null || town == null || town.Settings == null) return;
            int count = state != null ? state.EffectiveArtisanCount : 0;
            while (artisans.Count > count)
            {
                int last = artisans.Count - 1;
                if (artisans[last] != null) { artisans[last].Hide(); Destroy(artisans[last].gameObject); }
                artisans.RemoveAt(last); travellingTo.RemoveAt(last); revisions.RemoveAt(last);
            }
            while (artisans.Count < count)
            {
                int index = artisans.Count;
                TownResident artisan = Instantiate(settings.Prefab, transform);
                artisan.name = "Artisan_" + (index + 1);
                Vector3 home = gatheringPoint + transform.right * (index * settings.HomeSpacing);
                artisan.Configure(artisan.Agent, artisan.GetComponentInChildren<Animator>(true), true, home, transform.eulerAngles.y);
                artisans.Add(artisan); travellingTo.Add(null); revisions.Add(-1);
                if (flow.Phase == GamePhase.Preparation) artisan.ShowAtHome(0f);
                else artisan.Hide();
            }
        }

        void Start() { SyncRoster(); Apply(flow.Phase); }

        void Apply(GamePhase phase)
        {
            SyncRoster();
            for (int i = 0; i < artisans.Count; i++)
            {
                TownResident artisan = artisans[i];
                travellingTo[i] = null; revisions[i] = -1;
                if (phase == GamePhase.Preparation) artisan.ShowAtHome(0f);
                else if (phase == GamePhase.Battle)
                {
                    int shelter = TownRules.NearestShelter(artisan.transform.position, town.Shelters);
                    if (shelter < 0 || !artisan.MoveTo(town.Shelters[shelter], town.Settings.RunSpeed, TownResidentState.Fleeing)) artisan.Hide();
                    else artisan.Timer = town.Settings.HideTimeout;
                }
                else artisan.Hide();
            }
            retry = 0f;
        }

        void Update()
        {
            SyncRoster();
            if (settings == null || town == null || town.Settings == null || world == null) return;
            if (flow.Phase == GamePhase.Battle)
            {
                foreach (TownResident artisan in artisans)
                    if (artisan.State == TownResidentState.Fleeing)
                    {
                        artisan.Timer -= Time.deltaTime;
                        if (artisan.HasArrived(town.Settings.ArriveDistance) || artisan.Timer <= 0f) artisan.Hide();
                    }
                return;
            }
            if (flow.Phase != GamePhase.Preparation || economy == null || economy.Work == null) return;
            retry -= Time.deltaTime;
            if (retry <= 0f)
            {
                retry = settings.RetrySeconds;
                economy.Work.PendingOrders(orders);
                ArtisanAssignmentRules.Reconcile(orders, artisans.Count, assignments);
                for (int i = 0; i < artisans.Count; i++) RefreshAssignment(i);
            }
            for (int i = 0; i < artisans.Count && i < assignments.Count; i++)
            {
                if (assignments[i] != null && travellingTo[i] == assignments[i]
                    && artisans[i].State == TownResidentState.Walking && artisans[i].HasArrived(settings.WorkArriveDistance))
                {
                    Component target = economy.Work.TargetOf(assignments[i]);
                    if (target != null) artisans[i].WorkFacing(target.transform.position);
                }
                else if (assignments[i] == null && artisans[i].State == TownResidentState.Walking
                    && artisans[i].HasArrived(town.Settings.ArriveDistance)) artisans[i].Rest(0f);
            }
        }

        void RefreshAssignment(int index)
        {
            TownResident artisan = artisans[index];
            if (!artisan.gameObject.activeSelf || artisan.Agent == null || !artisan.Agent.enabled || !artisan.Agent.isOnNavMesh)
                if (!artisan.ShowAtHome(0f)) return;
            WorkOrder order = assignments[index];
            Component target = economy.Work.TargetOf(order);
            if (target == null)
            {
                if (travellingTo[index] != null
                    && !artisan.MoveTo(artisan.HomePosition, town.Settings.WalkSpeed, TownResidentState.Walking)) artisan.ShowAtHome(0f);
                travellingTo[index] = null;
                return;
            }
            if (travellingTo[index] == order && revisions[index] == world.NavigationRevision
                && artisan.Agent.pathStatus != NavMeshPathStatus.PathPartial) return;
            if (world.IsRebuilding || world.RebuildPending) return;
            if (ArtisanWorksite.TryFind(artisan, target, world, settings, out Vector3 stand)
                && artisan.MoveTo(stand, town.Settings.WalkSpeed, TownResidentState.Walking))
            { travellingTo[index] = order; revisions[index] = world.NavigationRevision; }
            else
            {
                artisan.ShowAtHome(0f);
                travellingTo[index] = null;
            }
        }
    }
}
