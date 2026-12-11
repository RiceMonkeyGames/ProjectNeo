using System.Collections.Generic;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Facilities;
using ProjectNeo.Run;
using ProjectNeo.Squads;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 준비 중에 런에 들어온 잡졸을 Game 씬에 만든다(D-0b, Q-36). 시설 앞에 나타나 소속 부대 쪽으로 걸어가고,
    /// 그 뒤로는 기존 부대원처럼 지휘·전투·결과 집계에 들어간다. 병영 팝업(D-4)이 <see cref="RecruitAtBarracks"/>를 부른다.
    /// D-0b의 F9 확인용 키는 병영 UI가 생겨 지웠다(D-4). <see cref="DebugSoldier"/>는 테스트가 쓰는 기본 잡졸이다.
    /// </summary>
    public sealed class GameUnitSpawner : MonoBehaviour
    {
        [SerializeField] GameBattleController battle;
        [SerializeField] SquadCommandCenter squads;
        [SerializeField] ConstructionWorld world;
        [SerializeField] UnitAISettings aiSettings;
        [SerializeField] FallSettings fallSettings;
        [Tooltip("시설 건물 정면 바깥면(충돌 상자 끝)에서 유닛이 나타나는 곳까지의 거리(m). 정면은 시설 루트의 앞(+z) 방향이다.")]
        [SerializeField, Min(0f)] float facilityFrontDistance = 6f;
        [Tooltip("시설 NPC 앞에서 유닛이 나타나는 곳까지의 거리(m). NPC가 있으면 건물 정면 대신 이 자리를 쓴다.")]
        [SerializeField, Min(0f)] float npcFrontDistance = 3f;
        [Tooltip("나타날 곳을 걸을 수 있는 지점으로 붙일 때 찾는 반경(m).")]
        [SerializeField, Min(0.1f)] float navigationSnapDistance = 4f;
        [Tooltip("부대가 모인 곳 주변에서 새 부대원이 설 자리를 흩뜨리는 반경(m).")]
        [SerializeField, Min(0f)] float gatherScatter = 1.5f;
        [SerializeField] SoldierDefinition debugSoldier;
        readonly Dictionary<FacilityType, FacilityStation> stations = new Dictionary<FacilityType, FacilityStation>();
        Transform unitRoot;
        int spawned;

        public SoldierDefinition DebugSoldier => debugSoldier;

        public void Configure(GameBattleController battleController, SquadCommandCenter commandCenter, ConstructionWorld castle,
            UnitAISettings ai, FallSettings falling, SoldierDefinition debugRecruit)
        {
            battle = battleController; squads = commandCenter; world = castle;
            aiSettings = ai; fallSettings = falling; debugSoldier = debugRecruit;
        }

        void Awake()
        {
            unitRoot = new GameObject("RecruitedUnits").transform;
            unitRoot.SetParent(transform, false);
            foreach (FacilityStation station in FindObjectsByType<FacilityStation>(FindObjectsInactive.Include))
                if (station.gameObject.scene == gameObject.scene && !stations.ContainsKey(station.Type))
                    stations.Add(station.Type, station);
        }

        /// <summary>
        /// 잡졸을 모집해 <paramref name="facility"/> 앞에 만든다. 새 잡졸은 보관 병사라 만든 뒤 바로 숨기고(UI-07),
        /// 편성 화면에서 부대에 넣으면 그 자리에서 나타나 부대 쪽으로 걸어간다. 준비 단계가 아니면 null. 비용은 받지 않는다(테스트·연출용).
        /// 병영 모집은 <see cref="RecruitAtBarracks"/>를 쓴다.
        /// </summary>
        public UnitCombatAI Recruit(SoldierDefinition definition, FacilityType facility)
            => Recruit(definition, facility, false);

        /// <summary>
        /// 병영 규칙으로 잡졸을 모집한다(D-4): 지금 병영 레벨에서 모집할 수 있는 종류여야 하고 모집 비용을 런 지갑에서 낸다.
        /// 보관 병사가 되어 훈련 보너스를 받은 채 숨겨진다(UI-07). 못 하면 null.
        /// </summary>
        public UnitCombatAI RecruitAtBarracks(SoldierDefinition definition)
            => Recruit(definition, FacilityType.TrainingGround, true);

        UnitCombatAI Recruit(SoldierDefinition definition, FacilityType facility, bool pay)
        {
            if (definition == null || battle == null) return null;
            if (definition.UnitPrefab == null)
            {
                Debug.LogWarning("잡졸 정의에 씬 유닛 프리팹이 없다: " + definition.Id, definition);
                return null;
            }
            Vector3 origin = stations.TryGetValue(facility, out FacilityStation station) ? station.transform.position
                : battle.transform.position;
            UnitCombatAI unit = battle.RunLink.TryRecruit(definition, def => Create(def, origin), pay);
            if (unit == null) return null;

            Vector3 toward = origin + (station != null ? station.transform.forward : Vector3.forward);
            Vector3 spawnPoint = SlotNear(FrontOf(origin, toward, station));
            Place(unit, spawnPoint, spawnPoint + (toward - origin));
            unit.name = definition.Id + "_Recruit" + (++spawned);
            // 켜야 능력치·체력이 생긴다. 훈련·퍽을 붙인 뒤 보관 병사로 숨긴다.
            unit.gameObject.SetActive(true);
            battle.RunLink.ApplyTraining();
            battle.RunLink.ApplyPerks();
            var agent = unit.GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled) agent.Warp(spawnPoint);
            unit.SetDirective(UnitDirective.Hold);
            battle.RunLink.HideStoredSoldiers();
            return unit;
        }

        /// <summary>
        /// 주점에서 영웅을 고용해 주점 앞에 만든다(D-3). <paramref name="captainOf"/>가 0 이상이면 그 부대 대장으로 부대 쪽으로 걸어가고,
        /// -1이면 대기 영웅으로 주점 앞에 선다. 비용을 낸다. 못 하면 null이고 이유는 <paramref name="check"/>.
        /// </summary>
        public UnitCombatAI HireAtTavern(HeroDefinition hero, int captainOf, out HireCheck check)
        {
            check = HireCheck.NotOffered;
            if (hero == null || battle == null) return null;
            if (hero.UnitPrefab == null)
            {
                Debug.LogWarning("영웅 정의에 씬 몸체 프리팹이 없다: " + hero.Id, hero);
                return null;
            }
            Vector3 origin = stations.TryGetValue(FacilityType.Tavern, out FacilityStation station) ? station.transform.position
                : battle.transform.position;
            Vector3 toward = origin + (station != null ? station.transform.forward : Vector3.forward);
            // 주점 앞 한 점에 겹쳐 서지 않게 고용할 때마다 그 주변의 다른 자리에 세운다(잡졸 모집·복원 영웅과 같은 규칙).
            spawned++;
            Vector3 spawnPoint = SlotNear(FrontOf(origin, toward, station));
            check = battle.RunLink.TryHire(hero, captainOf, def => CreateHero(def, spawnPoint, toward),
                out UnitCombatAI unit, out Vector3 gather, out bool hasGather);
            if (unit == null) return null;
            unit.name = hero.Id + "_Hero" + spawned + (captainOf >= 0 ? "_Captain" + (captainOf + 1) : "_Reserve");
            battle.RunLink.ApplyPerks();
            if (hasGather) unit.SetDirective(UnitDirective.Move, SlotNear(gather));
            else unit.SetDirective(UnitDirective.Hold);
            return unit;
        }

        /// <summary>
        /// 저장된 런의 잡졸을 씬에 다시 만든다(FLOW-02). 런·부대에 넣는 일은 부르는 쪽이 한다.
        /// <paramref name="gather"/>(부대가 모인 곳)가 있으면 그 주변에, 없으면 병영 앞에 서서 자리를 지킨다. 못 만들면 null.
        /// </summary>
        public UnitCombatAI SpawnRestoredSoldier(SoldierDefinition definition, Vector3? gather)
        {
            if (definition == null || definition.UnitPrefab == null) return null;
            Vector3 origin = RestoreOrigin(FacilityType.TrainingGround, out Vector3 toward, out FacilityStation station);
            UnitCombatAI unit = Create(definition, origin);
            if (unit == null) return null;
            spawned++;
            Vector3 point = SlotNear(gather ?? FrontOf(origin, toward, station));
            Place(unit, point, point + (toward - origin));
            unit.name = definition.Id + "_Restored" + spawned;
            unit.gameObject.SetActive(true);
            var agent = unit.GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled) agent.Warp(point);
            unit.SetDirective(UnitDirective.Hold);
            return unit;
        }

        /// <summary>
        /// 저장된 런의 고용 영웅을 씬에 다시 만든다(FLOW-02). 대장이면 부대가 모인 곳 주변에, 대기 영웅이면 주점 앞에 선다.
        /// 켜진 채로 돌려주므로 영웅 캐릭터가 이미 있다. 못 만들면 null.
        /// </summary>
        public UnitCombatAI SpawnRestoredHero(HeroDefinition hero, Vector3? gather)
        {
            if (hero == null || hero.UnitPrefab == null) return null;
            Vector3 origin = RestoreOrigin(FacilityType.Tavern, out Vector3 toward, out FacilityStation station);
            spawned++;
            Vector3 point = SlotNear(gather ?? FrontOf(origin, toward, station));
            UnitCombatAI unit = CreateHero(hero, point, point + (toward - origin));
            if (unit == null) return null;
            unit.name = hero.Id + "_RestoredHero" + spawned;
            unit.SetDirective(UnitDirective.Hold);
            return unit;
        }

        Vector3 RestoreOrigin(FacilityType facility, out Vector3 toward, out FacilityStation station)
        {
            bool found = stations.TryGetValue(facility, out station);
            Vector3 origin = found ? station.transform.position : transform.position;
            toward = origin + (found ? station.transform.forward : Vector3.forward);
            return origin;
        }

        // 영웅 몸체를 꺼진 채 만들어 영웅 정의·AI·낙하 설정을 넣고, 제자리에 놓은 뒤 켠다. 켜야 영웅 캐릭터가 생긴다.
        UnitCombatAI CreateHero(HeroDefinition hero, Vector3 at, Vector3 lookAt)
        {
            var holder = new GameObject("HeroHolder");
            holder.SetActive(false);
            GameObject instance = Instantiate(hero.UnitPrefab, at, Quaternion.identity, holder.transform);
            var unit = instance.GetComponent<UnitCombatAI>();
            var actor = instance.GetComponent<CharacterActor>();
            if (unit == null || actor == null || actor.Profile == null)
            {
                Debug.LogError("영웅 몸체 프리팹에 UnitCombatAI와 전투 프로필이 있는 CharacterActor가 있어야 한다: " + hero.Id, hero);
                Destroy(holder);
                return null;
            }
            actor.Configure(hero, actor.Profile, CombatTeam.Allied);
            if (aiSettings != null) unit.Configure(aiSettings);
            var fall = instance.GetComponent<UnitFallController>();
            if (fall == null) fall = instance.AddComponent<UnitFallController>();
            fall.Configure(world, fallSettings);
            instance.SetActive(false);
            instance.transform.SetParent(unitRoot, true);
            Destroy(holder);
            Place(unit, at, lookAt);
            unit.gameObject.SetActive(true);
            var agent = unit.GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled) agent.Warp(at);
            return unit;
        }

        // 비활성 상태로 만들어 AI·낙하 설정을 넣은 뒤 켠다. 프리팹 에셋은 바꾸지 않는다.
        UnitCombatAI Create(SoldierDefinition definition, Vector3 at)
        {
            var holder = new GameObject("RecruitHolder");
            holder.SetActive(false);
            GameObject instance = Instantiate(definition.UnitPrefab, at, Quaternion.identity, holder.transform);
            var unit = instance.GetComponent<UnitCombatAI>();
            var actor = instance.GetComponent<CharacterActor>();
            if (unit == null || actor == null || actor.SoldierDefinition != definition)
            {
                Debug.LogError("잡졸 프리팹에 UnitCombatAI와 같은 정의의 CharacterActor가 있어야 한다: " + definition.Id, definition);
                Destroy(holder);
                return null;
            }
            actor.SetTeam(CombatTeam.Allied);
            if (aiSettings != null) unit.Configure(aiSettings);
            var fall = instance.GetComponent<UnitFallController>();
            if (fall == null) fall = instance.AddComponent<UnitFallController>();
            fall.Configure(world, fallSettings);
            instance.SetActive(false);
            instance.transform.SetParent(unitRoot, true);
            Destroy(holder);
            return unit;
        }

        // 시설 NPC가 있으면 그 앞(문 앞, SIEGE-36)에 나타난다. 분지 맵(SIEGE-40)의 시설 루트는 집 지붕 높이에 있고
        // 정면이 문을 향하지 않아 건물 앞이 허공이나 막힌 곳이 되므로 NPC 자리를 쓴다(QA-basin-deploy-tests).
        // NPC가 없으면 건물 정면 바깥면에서 facilityFrontDistance 앞. 건물이 커도(모델 크기 충돌 상자) 건물 안에 나타나지 않는다.
        Vector3 FrontOf(Vector3 building, Vector3 toward, FacilityStation station)
        {
            if (station != null && station.Npc != null)
            {
                Transform npc = station.Npc.transform;
                Vector3 front = npc.position + npc.forward * npcFrontDistance;
                if (NavMesh.SamplePosition(front, out NavMeshHit near, navigationSnapDistance, NavMesh.AllAreas)) return near.position;
                if (NavMesh.SamplePosition(npc.position, out NavMeshHit atNpc, navigationSnapDistance, NavMesh.AllAreas)) return atNpc.position;
            }
            Vector3 direction = toward - building;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) direction = Vector3.forward;
            direction.Normalize();
            float reach = facilityFrontDistance;
            // 건물이 비스듬히 돌아 있어도(SIEGE-36) 건물 축 기준 상자 크기로 잰다. 세계 축 경계 상자로 재면 너무 멀어진다.
            if (station != null && station.TryGetComponent(out BoxCollider box) && box.enabled)
            {
                Vector3 local = station.transform.InverseTransformDirection(direction);
                Vector3 half = Vector3.Scale(box.size, station.transform.lossyScale) * 0.5f;
                reach += Mathf.Abs(local.x) * half.x + Mathf.Abs(local.z) * half.z;
            }
            Vector3 candidate = building + direction * reach;
            return NavMesh.SamplePosition(candidate, out NavMeshHit hit, navigationSnapDistance, NavMesh.AllAreas)
                ? hit.position : candidate;
        }

        static void Place(UnitCombatAI unit, Vector3 position, Vector3 lookAt)
        {
            Vector3 facing = lookAt - position;
            facing.y = 0f;
            unit.transform.SetPositionAndRotation(position,
                facing.sqrMagnitude > 0.01f ? Quaternion.LookRotation(facing) : Quaternion.identity);
        }

        // 모집 순번으로 정한 해바라기 배치라 같은 자리에 겹치지 않고, 무작위를 쓰지 않는다.
        Vector3 SlotNear(Vector3 gather)
        {
            float angle = spawned * 137.5f * Mathf.Deg2Rad;
            float radius = gatherScatter * Mathf.Sqrt((spawned % 8 + 1) / 8f);
            Vector3 candidate = gather + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            return NavMesh.SamplePosition(candidate, out NavMeshHit hit, navigationSnapDistance, NavMesh.AllAreas)
                && Mathf.Abs(hit.position.y - gather.y) <= 1f ? hit.position : gather;
        }
    }
}
