using System;
using System.Collections.Generic;
using System.Linq;
using ProjectNeo.Characters;
using ProjectNeo.Flow;
using ProjectNeo.Walls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// SIEGE-40/39: Game 씬을 분지 배치로 바꾼다(사용자 결정 2026-11-27~28). 분지 초안 씬(<see cref="BasinScenePath"/>)의
    /// 데모 마을·성·들판·산과 성벽 끝 탑·기초를 Game으로 옮기고, Game의 성(<see cref="ConstructionWorld"/>, 37곳이 참조한다)은
    /// 그대로 둔 채 분지 격자 자리·크기·시작 배치로 다시 설정한다. 링 시절 안뜰 꾸밈은 걷어 낸다.
    /// 시설 건물은 임시로 성문 안쪽에 줄지어 두고, 데모 집에 연결하는 일은 내성 단계(SIEGE-39)에서 한다.
    /// 분지 초안 씬은 바꾸지 않는다(읽어서 복사만 한다).
    /// </summary>
    public static class GameBasinSetup
    {
        public const string BasinScenePath = "Assets/_Project/Scenes/Preview/FantasyKingdomBasin.unity";
        const string Data = "Assets/_Project/Data/GameFlow";
        const string Pieces = "Assets/_Project/Data/ConstructionPrototype/";
        // 분지 초안과 같은 띠(210m × 60m). FLOW-05(사용자 결정 2026-12-01): 7.5m 칸 28×8칸으로 돌아왔다(SIEGE-40은 5m 칸 42×12칸).
        // 성벽은 맨 안쪽 줄, 19번 칸 성문탑(5m 칸 29번과 거의 같은 자리), 0·27번 칸은 끝 탑 자리.
        public const int Width = 28, Depth = 8, MaxLevels = 4, WallRow = 0, GateX = 19, BlockedSides = 1;
        public const float Cell = 7.5f;
        // 적 출현 가운데 칸: 성벽 바깥면(z 1칸)에서 90m 북쪽(12칸).
        public static readonly Vector2 SpawnCell = new Vector2(GateX, WallRow + 1 + 12);
        // 좌우 출현 자리: 가운데에서 60m(8칸). 5m 칸 시절 StageSetup 간격(12칸)과 같은 미터다.
        const float SideOffsetCells = 8f;
        // 7.5m 칸 계단 방 값(SIEGE-35 시험 씬·GameCastleKitSetup과 같다).
        const float RoomLandingDepth = 2f, RoomFlightWidth = 2.16f;
        // 분지 초안에서 옮겨 올 루트(그 씬의 맨 위 오브젝트 이름).
        static readonly string[] EnvironmentRoots = { "DemoWorld", "ApproachGround", "BasinMountains" };
        // 링 시절 Game 안뜰 꾸밈(GameCourtyardArtSetup). 분지에서는 데모 마을이 대신한다.
        static readonly string[] RingDecor = { "CourtyardGround", "CourtyardDecor", "FieldDecor", "Surroundings" };

        // 시설 → 데모 집(사용자 선택 2026-11-28). 같은 이름이 여럿인 집은 데모 좌표(Game 월드 x·z, m)에 가장 가까운 것.
        static readonly (string facility, string house, Vector2 near)[] FacilityHouses =
        {
            ("Tavern", "Preset_Tavern_01", new Vector2(23f, 46f)),
            ("Shop", "SM_Bld_Preset_House_07_Optimized", new Vector2(-8f, 78f)),
            ("Training", "Preset_Church_01_A", new Vector2(-72f, 98f)),
            ("Smithy", "Preset_Blacksmith_01", new Vector2(-23f, 79f)),
            ("Construction", "SM_Bld_Preset_House_02_A_Optimized", new Vector2(16f, 60f)),
            ("HeroHall", "SM_Bld_Preset_House_02_A_Optimized", new Vector2(-17f, 60f)),
        };

        // 시설 NPC 자리와 방향(사용자가 에디터에서 각 집 문 앞에 직접 놓은 값, 2026-11-28, Game 월드 좌표·y 회전).
        static readonly (string facility, Vector3 position, float yaw)[] NpcSpots =
        {
            ("Tavern", new Vector3(21.00f, -7.87f, 53.03f), 359.3f),
            ("Shop", new Vector3(-2.98f, -16.40f, 79.02f), 46.7f),
            ("Training", new Vector3(-69.98f, -24.88f, 78.03f), 39.0f),
            ("Smithy", new Vector3(-23.00f, -12.87f, 82.00f), 18.2f),
            ("Construction", new Vector3(18.00f, -7.87f, 55.98f), 194.5f),
            ("HeroHall", new Vector3(-12.02f, -7.96f, 53.96f), 212.3f),
        };

        // 주의(2026-12-02): 분지 배경(DemoWorld 등)·끝 탑을 초안에서 다시 복사하므로, Game 씬에서 직접 옮긴 끝 탑과 그 옆에 놓은 돌(DemoWorld/Environment)이 사라진다.
        [MenuItem("ProjectNeo/Setup/Apply Basin To Game Scene (SIEGE-40)")]
        public static string Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            EditorSceneManager.SaveOpenScenes();
            Scene game = EditorSceneManager.OpenScene(GameFlowSetup.GamePath, OpenSceneMode.Single);
            Scene basin = EditorSceneManager.OpenScene(BasinScenePath, OpenSceneMode.Additive);
            try
            {
                return Build(game, basin);
            }
            finally
            {
                // 초안 씬은 저장하지 않고 닫는다(옮긴 오브젝트는 복사본이다).
                EditorSceneManager.CloseScene(basin, true);
            }
        }

        static string Build(Scene game, Scene basin)
        {
            var log = new List<string>();
            ConstructionWorld world = Find<ConstructionWorld>(game);
            ConstructionWorld draft = Find<ConstructionWorld>(basin);
            Transform geometry = world.transform.Find("Geometry");

            // 1~2. 격자, 성 자리, 시작 배치.
            world.transform.SetPositionAndRotation(draft.transform.position, draft.transform.rotation);
            ConfigureGrid(world, geometry);

            // 3. 링 시절 꾸밈을 걷어 내고, 분지 배경·끝 탑·기초를 옮긴다(길찾기에 들도록 Geometry 아래).
            foreach (string name in RingDecor)
            {
                Transform old = geometry.Find(name);
                if (old != null) { Object.DestroyImmediate(old.gameObject); log.Add("removed " + name); }
            }
            // 다시 실행할 때 지난번에 옮긴 것을 지운다(같은 이름이 여럿일 수 있다).
            var stale = new HashSet<string>(EnvironmentRoots.Concat(new[] { "EndTowers", "Foundation" }));
            foreach (Transform parent in new[] { geometry, world.transform })
                foreach (Transform child in parent.Cast<Transform>().ToList())
                    if (stale.Contains(child.name)) Object.DestroyImmediate(child.gameObject);
            // 초안 씬에는 같은 이름의 루트가 여럿 있을 수 있다(들판을 여러 번 깔았다). 보이는 모습 그대로 모두 옮기고, 빈 것은 버린다.
            foreach (string name in EnvironmentRoots)
            {
                var sources = basin.GetRootGameObjects().Where(root => root.name == name && root.GetComponentsInChildren<Renderer>(true).Length > 0).ToList();
                if (sources.Count == 0) { log.Add("missing " + name); continue; }
                foreach (GameObject source in sources)
                {
                    SceneManager.MoveGameObjectToScene(source, game);
                    source.transform.SetParent(geometry, true);
                }
                log.Add("moved " + name + " x" + sources.Count);
            }
            foreach (string name in new[] { "EndTowers", "Foundation" })
            {
                Transform source = draft.transform.Find(name);
                if (source == null) { log.Add("missing " + name); continue; }
                source.SetParent(null, true);
                SceneManager.MoveGameObjectToScene(source.gameObject, game);
                source.SetParent(geometry, true);
                log.Add("moved " + name);
            }
            Transform endTowers = geometry.Find("EndTowers");
            if (endTowers != null) log.Add(AlignEndTowers(world.transform, endTowers, draft));
            log.Add("nav-excluded unreadable colliders x" + ExcludeUnreadableNavSources(geometry));
            log.Add(BuildApproachBridge(world.transform, geometry));
            // 다리가 원래 땅 높이를 잰 다음에 건설 줄의 보이는 풀을 판에 맞춰 누른다(BUG-north-plain-ground).
            log.Add(GameApproachGroundFlattener.Apply(world.transform, geometry));
            log.Add(SealBasinEast(world.transform, geometry));
            // 데모 씬의 해는 끈다(Game의 Sun 하나만 둔다).
            foreach (Light light in geometry.GetComponentsInChildren<Light>(true))
                if (light.type == LightType.Directional) light.gameObject.SetActive(false);

            // 4. 시설은 임시로 성문 안쪽 마을에 줄지어 둔다(내성 단계에서 데모 집에 연결). NPC는 시설 입구 앞으로.
            Transform layout = geometry.Find("CourtyardLayout");
            Vector3 gateInside = world.transform.TransformPoint(new Vector3((GateX + 0.5f) * Cell, 0f, -12f));
            if (layout != null)
            {
                int i = 0;
                foreach (Transform facility in layout)
                {
                    // 링 시절 시설 건물(집 모델과 충돌 상자)은 걷어 낸다. 데모 마을의 집이 시설 건물이 된다(사용자 2026-11-28).
                    // 시설 기능(FacilityStation·ConstructionStation)이 붙은 본체는 NPC가 참조하므로 보이지 않는 기준점으로 남긴다.
                    Transform visual = facility.Find("Visual");
                    if (visual != null) Object.DestroyImmediate(visual.gameObject);
                    foreach (Collider body in facility.GetComponents<Collider>()) body.enabled = false;
                    Vector3 spot = gateInside + new Vector3((i - 2.5f) * 24f, 0f, -20f - (i % 2) * 18f);
                    facility.SetPositionAndRotation(Ground(spot, world.transform), Quaternion.Euler(0f, 180f, 0f));
                    i++;
                }
                foreach (GameObject root in game.GetRootGameObjects())
                {
                    if (root.name != "Town") continue;
                    foreach (Transform npc in root.transform)
                    {
                        if (!npc.name.StartsWith("Npc_")) continue;
                        Transform facility = layout.Find(npc.name.Substring(4));
                        if (facility == null) continue;
                        npc.SetPositionAndRotation(Ground(facility.position + Vector3.forward * 9f, world.transform), Quaternion.Euler(0f, 180f, 0f));
                    }
                }
            }
            // 시설을 고른 데모 집에 붙인다: 기준점은 집 가운데 땅, NPC는 집에서 성문 쪽을 향한 면 바로 앞에서 성문 쪽(다가오는 플레이어)을 본다.
            if (layout != null) PlaceFacilitiesAtHouses(game, geometry, layout, world.transform, gateInside, log);

            // 링 시절 전투 시작 깃발은 걷어 낸다(사용자 2026-11-28). 시민은 데모 마을 길 위에 새로 놓는다(SIEGE-43).
            Transform startStation = geometry.Find("BattleStartStation");
            if (startStation != null) { Object.DestroyImmediate(startStation.gameObject); log.Add("removed BattleStartStation"); }
            log.Add(PlaceCitizens(game, geometry));

            // 5. 부대·플레이어는 성문 안쪽 길에서 성벽(북)을 본다.
            Vector3[] squadPoints = { gateInside + new Vector3(-14f, 0f, 0f), gateInside + new Vector3(14f, 0f, 0f), gateInside + new Vector3(0f, 0f, -6f) };
            foreach (GameObject root in game.GetRootGameObjects())
            {
                for (int squad = 0; squad < squadPoints.Length; squad++)
                    for (int i = 0; i < 4; i++)
                        if (root.name == "Squad" + (squad + 1) + "_" + (i + 1))
                            Place(root.transform, Ground(squadPoints[squad] + new Vector3((i % 2 - 0.5f) * 1.2f, 0f, -(i / 2) * 1.2f), world.transform));
                if (root.name == "Player") Place(root.transform, Ground(gateInside + new Vector3(0f, 0f, -16f), world.transform));
            }

            // 6. 적 출현 칸, 건설 카메라, 사다리.
            ApplySpawnCells();
            var cameraSettings = Required<BuildCameraSettings>(Data + "/BuildCamera.asset");
            var cameraData = new SerializedObject(cameraSettings);
            cameraData.FindProperty("orthographicSize").floatValue = 70f;
            cameraData.FindProperty("distance").floatValue = 320f;
            cameraData.FindProperty("initialFocus").vector2Value = new Vector2(0.5f, 0.35f);
            cameraData.FindProperty("minZoom").floatValue = 15f;
            cameraData.FindProperty("maxZoom").floatValue = 220f;
            cameraData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(cameraSettings);
            var orbit = Find<ConstructionCameraController>(game);
            orbit.Configure(world, cameraSettings);
            var buildCamera = orbit.GetComponent<Camera>();
            buildCamera.orthographicSize = cameraSettings.OrthographicSize;
            buildCamera.farClipPlane = 2500f;
            buildCamera.transform.rotation = Quaternion.Euler(cameraSettings.Pitch, cameraSettings.InitialYaw, 0f);
            buildCamera.transform.position = world.transform.TransformPoint(new Vector3(Width * Cell * 0.5f, 0f, Depth * Cell * 0.35f))
                - buildCamera.transform.forward * cameraSettings.Distance;
            EditorUtility.SetDirty(orbit);
            Find<FirstPersonCamera>(game).GetComponent<Camera>().farClipPlane = 2500f;
            GameBattleSetup.ConfigureScene(game);
            // 길찾기 메시는 걸을 수 있는 곳에만 만든다(PERF-playmode-game-scene).
            log.Add(GameNavVolumeSetup.Apply(game));
            // 성 안쪽에서 성벽으로 오르는 고정 계단(SIEGE-44).
            log.Add(GameAccessStairSetup.Apply(game));

            EditorSceneManager.MarkSceneDirty(game);
            EditorSceneManager.SaveScene(game);
            AssetDatabase.SaveAssets();
            int renderers = game.GetRootGameObjects().Sum(root => root.GetComponentsInChildren<Renderer>(true).Length);
            log.Add("Game renderers=" + renderers);
            return string.Join("\n", log);
        }

        /// <summary>
        /// FLOW-05: 이미 분지로 꾸민 Game 씬의 북쪽 성벽 격자만 지금 값(7.5m 칸 28×8칸)으로 다시 맞춘다. 분지 배경·마을·시설은 건드리지 않는다.
        /// 격자·시작 배치·건설 판·킷 계단 방 값, 적 출현 칸, 동쪽 막이, 길찾기 범위, 고정 계단을 다시 쓴다. 여러 번 실행해도 결과가 같다.
        /// </summary>
        [MenuItem("ProjectNeo/Setup/Apply North Wall Grid To Game Scene (FLOW-05)")]
        public static string ApplyGridToGameScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            EditorSceneManager.SaveOpenScenes();
            Scene game = EditorSceneManager.OpenScene(GameFlowSetup.GamePath, OpenSceneMode.Single);
            ConstructionWorld world = Find<ConstructionWorld>(game);
            Transform geometry = world.transform.Find("Geometry");
            var log = new List<string>();
            ConfigureGrid(world, geometry);
            ApplySpawnCells();
            // 끝 탑과 그 옆 돌은 사용자가 Game 씬에서 직접 맞춰 놓았다(2026-12-02). 여기서는 옮기지 않고, 동쪽 막이·길찾기 범위만 지금 탑 자리에 맞춘다.
            // 초안 자리에서 다시 맞추려면 메뉴 "Align End Towers To North Wall Grid (FLOW-05)"를 따로 실행한다.
            log.Add(SealBasinEast(world.transform, geometry));
            log.Add(GameNavVolumeSetup.Apply(game));
            log.Add(GameAccessStairSetup.Apply(game));
            EditorSceneManager.MarkSceneDirty(game);
            EditorSceneManager.SaveScene(game);
            AssetDatabase.SaveAssets();
            log.Add("grid " + Width + "x" + Depth + " cells of " + Cell + "m, gate column " + GateX);
            return string.Join("\n", log);
        }

        /// <summary>
        /// FLOW-05: 끝 탑(EndTowers 아래 탑들)을 성벽 줄 끝에 맞춘다. 분지 초안 씬의 탑 자리(성 기준 좌표)에서, 초안 격자의 성벽 끝과
        /// 지금 격자의 성벽 끝이 벌어진 만큼만 x로 옮긴다(5m 칸 → 7.5m 칸이면 양쪽 2.5m씩 안쪽). 초안을 읽어 정하므로 다시 실행해도 같다.
        /// </summary>
        [MenuItem("ProjectNeo/Setup/Align End Towers To North Wall Grid (FLOW-05)")]
        public static string AlignEndTowersInGameScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            if (!EditorUtility.DisplayDialog("Align End Towers", "끝 탑을 초안 자리 기준으로 다시 옮깁니다. Game 씬에서 직접 옮긴 탑 자리는 사라집니다.", "옮기기", "취소"))
                return "cancelled";
            EditorSceneManager.SaveOpenScenes();
            Scene game = EditorSceneManager.OpenScene(GameFlowSetup.GamePath, OpenSceneMode.Single);
            ConstructionWorld world = Find<ConstructionWorld>(game);
            Transform geometry = world.transform.Find("Geometry");
            string result = AlignEndTowers(world.transform, geometry) + "\n" + SealBasinEast(world.transform, geometry) + "\n" + GameNavVolumeSetup.Apply(game);
            EditorSceneManager.MarkSceneDirty(game);
            EditorSceneManager.SaveScene(game);
            return result;
        }

        static string AlignEndTowers(Transform worldRoot, Transform geometry)
        {
            Transform towers = geometry.Find("EndTowers");
            if (towers == null) return "end towers: none";
            Scene basin = EditorSceneManager.OpenScene(BasinScenePath, OpenSceneMode.Additive);
            try
            {
                return AlignEndTowers(worldRoot, towers, Find<ConstructionWorld>(basin));
            }
            finally
            {
                EditorSceneManager.CloseScene(basin, true);
            }
        }

        static string AlignEndTowers(Transform worldRoot, Transform towers, ConstructionWorld draft)
        {
            // 전체 다시 만들기(Build)에서는 탑을 초안에서 막 옮겨 왔으므로 초안에 없고, 지금 자리가 곧 초안 자리다.
            Transform draftTowers = draft.transform.Find("EndTowers");
            float draftCell = draft.Grid.CellSize, draftWidth = draft.Grid.Width * draftCell;
            int draftBlocked = draft.Grid.BlockedSideCells;
            float westShift = BlockedSides * Cell - draftBlocked * draftCell;
            float eastShift = (Width - BlockedSides) * Cell - (draft.Grid.Width - draftBlocked) * draftCell;
            var moved = new List<string>();
            foreach (Transform tower in towers)
            {
                Transform source = draftTowers != null ? draftTowers.Find(tower.name) : tower;
                if (source == null) continue;
                Transform frame = draftTowers != null ? draft.transform : worldRoot;
                Vector3 local = frame.InverseTransformPoint(source.position);
                // 탑 프리팹의 기준점은 탑에서 멀리 떨어져 있어 서·동은 보이는 몸통 가운데로 가른다.
                Renderer[] parts = source.GetComponentsInChildren<Renderer>(true);
                if (parts.Length == 0) continue;
                Bounds body = parts[0].bounds;
                foreach (Renderer part in parts) body.Encapsulate(part.bounds);
                float shift = frame.InverseTransformPoint(body.center).x < draftWidth * 0.5f ? westShift : eastShift;
                tower.position = worldRoot.TransformPoint(local + Vector3.right * shift);
                EditorUtility.SetDirty(tower);
                moved.Add(tower.name + " " + shift.ToString("+0.0;-0.0") + "m");
            }
            return "end towers: " + string.Join(", ", moved);
        }

        /// <summary>Game 전용 격자 에셋 값(GUID는 그대로), 시작 배치, 건설 판 크기, 킷 꾸밈의 닫힌 끝 칸·계단 방 값을 쓴다.</summary>
        static void ConfigureGrid(ConstructionWorld world, Transform geometry)
        {
            var grid = world.Grid;
            var gridData = new SerializedObject(grid);
            gridData.FindProperty("width").intValue = Width;
            gridData.FindProperty("depth").intValue = Depth;
            gridData.FindProperty("cellSize").floatValue = Cell;
            gridData.FindProperty("maxLevels").intValue = MaxLevels;
            gridData.FindProperty("forbidValleys").boolValue = true;
            gridData.FindProperty("groundStairsOnly").boolValue = true;
            gridData.FindProperty("castleBehindSouthEdge").boolValue = true;
            gridData.FindProperty("blockedSideCells").intValue = BlockedSides;
            gridData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(grid);

            var wall = Required<BuildPieceDefinition>(Pieces + "Wall.asset");
            var gate = Required<BuildPieceDefinition>(Pieces + "Gate.asset");
            world.Configure(grid, geometry, geometry.GetComponent<Unity.AI.Navigation.NavMeshSurface>(), Seeds(wall, gate));
            EditorUtility.SetDirty(world);
            Transform ground = geometry.Find("Ground");
            ground.localScale = new Vector3(Width * Cell, 1f, Depth * Cell);
            ground.localPosition = new Vector3(Width * Cell * 0.5f, -0.5f, Depth * Cell * 0.5f);
            ground.GetComponent<Renderer>().enabled = false;
            var dresser = world.GetComponent<CastleKitDresser>();
            if (dresser != null)
            {
                var dresserData = new SerializedObject(dresser);
                dresserData.FindProperty("closedSideCells").intValue = BlockedSides;
                dresserData.FindProperty("look").enumValueIndex = (int)CastleKitLook.Stretch;
                dresserData.ApplyModifiedPropertiesWithoutUndo();
                var kit = (CastleKitSettings)dresserData.FindProperty("settings").objectReferenceValue;
                if (kit != null)
                {
                    var kitData = new SerializedObject(kit);
                    kitData.FindProperty("roomLandingDepth").floatValue = RoomLandingDepth;
                    kitData.FindProperty("roomFlightWidth").floatValue = RoomFlightWidth;
                    kitData.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(kit);
                }
                EditorUtility.SetDirty(dresser);
            }
            if (world.GetComponent<ConstructionEditPreview>() == null) world.gameObject.AddComponent<ConstructionEditPreview>();
        }

        [MenuItem("ProjectNeo/Setup/Exclude Unreadable NavMesh Sources In Game Scene (BUG-curtain-navmesh-read)")]
        public static string ApplyNavSourceExclusion()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            EditorSceneManager.SaveOpenScenes();
            Scene game = EditorSceneManager.OpenScene(GameFlowSetup.GamePath, OpenSceneMode.Single);
            Transform geometry = Find<ConstructionWorld>(game).transform.Find("Geometry");
            int count = ExcludeUnreadableNavSources(geometry);
            EditorSceneManager.MarkSceneDirty(game);
            EditorSceneManager.SaveScene(game);
            return "nav-excluded unreadable colliders x" + count;
        }

        /// <summary>
        /// BUG-curtain-navmesh-read: 실행 중 NavMesh 굽기(<see cref="ConstructionWorld"/>, 물리 충돌체 수집)는 MeshCollider의
        /// 메시를 읽는다. Read/Write가 꺼진 라이선스 메시(커튼·그림 같은 꾸밈)는 오류를 내고 플레이어 빌드에서는 빠진다.
        /// 첫 굽기는 <c>ConstructionWorld.Awake</c>에서 돌아 다른 오브젝트의 NavMeshModifier가 아직 켜지기 전이므로 제외 표시로는 막을 수 없다.
        /// 그래서 그 MeshCollider는 끄고, 메시 경계에 맞춘 BoxCollider로 바꾼다(원래 켜져 있던 것만 켠다).
        /// 에셋 가져오기 설정(서브모듈)은 건드리지 않는다. 다시 실행해도 같은 결과다.
        /// </summary>
        public static int ExcludeUnreadableNavSources(Transform geometry)
        {
            int count = 0;
            foreach (MeshCollider collider in geometry.GetComponentsInChildren<MeshCollider>(true))
            {
                if (collider.sharedMesh == null || collider.sharedMesh.isReadable) continue;
                GameObject owner = collider.gameObject;
                bool wasEnabled = collider.enabled;
                if (owner.TryGetComponent(out Unity.AI.Navigation.NavMeshModifier modifier)) Object.DestroyImmediate(modifier);
                if (!owner.TryGetComponent(out BoxCollider box))
                {
                    box = owner.AddComponent<BoxCollider>();
                    box.center = collider.sharedMesh.bounds.center;
                    box.size = collider.sharedMesh.bounds.size;
                    box.isTrigger = collider.isTrigger;
                    box.sharedMaterial = collider.sharedMaterial;
                    box.enabled = wasEnabled;
                }
                collider.enabled = false;
                EditorUtility.SetDirty(owner);
                count++;
            }
            return count;
        }

        [MenuItem("ProjectNeo/Setup/Build Approach Bridge And East Seal In Game Scene (BUG-approach-navmesh-gap)")]
        public static string ApplyApproachBridge()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            EditorSceneManager.SaveOpenScenes();
            Scene game = EditorSceneManager.OpenScene(GameFlowSetup.GamePath, OpenSceneMode.Single);
            ConstructionWorld world = Find<ConstructionWorld>(game);
            Transform geometry = world.transform.Find("Geometry");
            string result = BuildApproachBridge(world.transform, geometry) + "\n" + SealBasinEast(world.transform, geometry);
            EditorSceneManager.MarkSceneDirty(game);
            EditorSceneManager.SaveScene(game);
            AssetDatabase.SaveAssets();
            return result;
        }

        /// <summary>
        /// BUG-approach-navmesh-gap: 숨은 평평한 건설 판(Ground)은 건설 줄(12칸)까지만 깔리고, 그 북쪽 들판 조각(ApproachGround)은
        /// 가까운 것일수록 충돌체가 꺼져 있어 적 출현 들판과 건설 줄 사이에 충돌면이 없다(길찾기 메시가 둘로 갈린다).
        /// 건설 줄 북쪽 끝에서 <see cref="BridgeLength"/>m 북쪽까지, 보이는 들판 높이를 따라가는 숨은 충돌 전용 메시를 깐다.
        /// 건설 줄 끝에서는 건설 판 높이에서 시작해 보이는 땅 높이로 부드럽게 이어진다(<see cref="GameApproachGroundFlattener.KeepWeight"/>,
        /// 눌린 풀과 같은 무게).
        /// 건설 줄과 들판 조각의 충돌체 설정은 바꾸지 않는다. 다시 실행해도 같은 결과다(메시 에셋 GUID 유지).
        /// </summary>
        public static string BuildApproachBridge(Transform worldRoot, Transform geometry)
        {
            const string bridgeName = "ApproachBridge";
            Transform old = geometry.Find(bridgeName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var bridge = new GameObject(bridgeName);
            bridge.transform.SetParent(geometry, false);
            Transform slab = geometry.Find("Ground");
            if (slab != null) bridge.layer = slab.gameObject.layer;

            // 보이는 땅 높이: 들판 조각의 꺼진 충돌체를 잠깐 켜고 위에서 쏘아 가장 높은 면을 잰 뒤 되돌린다.
            var approach = geometry.Cast<Transform>().Where(t => t.name == "ApproachGround").ToList();
            var colliders = approach.SelectMany(t => t.GetComponentsInChildren<MeshCollider>(true)).ToList();
            var wasEnabled = colliders.Select(c => c.enabled).ToList();
            var approachSet = new HashSet<Collider>(colliders);
            var collisionSet = new HashSet<Collider>(colliders.Where(c => c.enabled));
            int columns = Mathf.RoundToInt(Width * Cell / BridgeStep) + 1, rows = Mathf.RoundToInt(BridgeLength / BridgeStep) + 1;
            float bandEdge = Depth * Cell;
            var vertices = new Vector3[columns * rows];
            int misses = 0;
            try
            {
                foreach (MeshCollider collider in colliders) collider.enabled = true;
                Physics.SyncTransforms();
                for (int row = 0; row < rows; row++)
                    for (int column = 0; column < columns; column++)
                    {
                        float x = column * BridgeStep, z = bandEdge + row * BridgeStep;
                        Vector3 top = worldRoot.TransformPoint(new Vector3(x, 0f, z));
                        float best = float.NegativeInfinity, collision = float.NegativeInfinity;
                        foreach (RaycastHit hit in Physics.RaycastAll(top + Vector3.up * 200f, Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore))
                        {
                            if (approachSet.Contains(hit.collider)) best = Mathf.Max(best, hit.point.y);
                            if (collisionSet.Contains(hit.collider)) collision = Mathf.Max(collision, hit.point.y);
                        }
                        // 원래 충돌체가 켜진 들판 조각은 보이는 땅보다 최대 3m쯤 낮은 곳이 있다. 다리가 그보다 너무 높으면
                        // 그 사이에 걸을 수 있는 빈 층(따로 떨어진 길찾기 섬)이 남는다. 에이전트 키보다 낮은 틈만 남겨 메시에서 빠지게 한다.
                        if (!float.IsNegativeInfinity(collision)) best = Mathf.Min(best, collision + BridgeMaxAboveCollision);
                        float visible = 0f;
                        if (float.IsNegativeInfinity(best)) misses++;
                        else visible = worldRoot.InverseTransformPoint(new Vector3(top.x, best, top.z)).y;
                        // 보이는 풀을 누른 것과 같은 무게로 판 높이에서 보이는 땅 높이로 이어진다(BUG-north-plain-ground).
                        float blend = GameApproachGroundFlattener.KeepWeight(x, z, Width * Cell, Depth * Cell, Cell);
                        Vector3 local = new Vector3(x, Mathf.Lerp(0f, visible, blend), z);
                        vertices[row * columns + column] = bridge.transform.InverseTransformPoint(worldRoot.TransformPoint(local));
                    }
            }
            finally
            {
                for (int i = 0; i < colliders.Count; i++) colliders[i].enabled = wasEnabled[i];
                Physics.SyncTransforms();
            }

            var triangles = new List<int>((columns - 1) * (rows - 1) * 6);
            for (int row = 0; row < rows - 1; row++)
                for (int column = 0; column < columns - 1; column++)
                {
                    int a = row * columns + column, b = a + columns, c = b + 1, d = a + 1;
                    // 위(+y)를 보는 면: (a, b, c), (a, c, d). a=(x,z), b=(x,z+1), c=(x+1,z+1), d=(x+1,z).
                    triangles.AddRange(new[] { a, b, c, a, c, d });
                }
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(BridgeMeshPath);
            bool created = mesh == null;
            if (created) mesh = new Mesh();
            mesh.Clear();
            mesh.name = bridgeName;
            mesh.vertices = vertices;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (created) AssetDatabase.CreateAsset(mesh, BridgeMeshPath);
            else EditorUtility.SetDirty(mesh);
            bridge.AddComponent<MeshCollider>().sharedMesh = mesh;
            EditorUtility.SetDirty(bridge);
            return "approach bridge " + columns + "x" + rows + " verts, ground misses=" + misses;
        }

        /// <summary>
        /// BUG-approach-navmesh-gap: 동쪽 끝 탑 바깥은 데모 산(<c>SM_Generic_Mountains_Grass_01</c>)이 낮고 완만해서 걸어 넘을 수 있다.
        /// 들판과 성벽 앞이 이어지자 적의 길이 성벽을 거치지 않고 그 언덕으로 분지 안에 들어갔다(분지는 북쪽 성벽으로만 열린다, SIEGE-40).
        /// 성벽 줄을 동쪽 끝 탑에서 <see cref="EastSealLength"/>m 더 이어 주는 숨은 높은 막이를 둔다(충돌 전용, 보이지 않는다).
        /// 서쪽은 산이 가팔라 이미 막혀 있다(2026-11-28 확인). 다시 실행해도 같은 결과다.
        /// </summary>
        public static string SealBasinEast(Transform worldRoot, Transform geometry)
        {
            const string sealName = "BasinSealEast";
            Transform old = geometry.Find(sealName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            // 끝 탑 동쪽 면에서 조금 겹치게 시작한다. 탑이 없으면 격자 동쪽 끝.
            float start = Width * Cell;
            Transform tower = geometry.Find("EndTowers/Tower_East");
            Collider[] parts = tower != null ? tower.GetComponentsInChildren<Collider>() : new Collider[0];
            if (parts.Length > 0)
            {
                Bounds bounds = parts[0].bounds;
                foreach (Collider part in parts) bounds.Encapsulate(part.bounds);
                start = worldRoot.InverseTransformPoint(bounds.max).x - 0.5f;
            }
            var seal = new GameObject(sealName);
            seal.transform.SetParent(geometry, false);
            seal.transform.position = worldRoot.position;
            seal.transform.rotation = worldRoot.rotation;
            Transform slab = geometry.Find("Ground");
            if (slab != null) seal.layer = slab.gameObject.layer;
            var box = seal.AddComponent<BoxCollider>();
            // 성벽 줄(0번 줄) 두께 안, 산을 넘을 수 없을 만큼 높게.
            box.center = new Vector3(start + EastSealLength * 0.5f, 50f, Cell * 0.5f);
            box.size = new Vector3(EastSealLength, 200f, Cell);
            EditorUtility.SetDirty(seal);
            return "basin east seal from local x " + start.ToString("0.0") + " length " + EastSealLength;
        }

        // 200m에서 막히는 것을 확인했다(150m는 그 너머 언덕으로 돌아 들어간다). 여유를 둔다.
        const float EastSealLength = 240f;

        const string BridgeMeshPath = Data + "/ApproachBridge.asset";
        // 건설 줄 북쪽 끝부터 이 길이만큼 덮는다(적 출현 칸은 90m 북쪽, 들판 충돌체는 그 너머까지 이어진다).
        // BridgeMaxAboveCollision: 길찾기 에이전트 키(2m)보다 작아야 다리 밑 빈 층이 메시에서 빠진다.
        const float BridgeLength = 70f, BridgeStep = 2.5f, BridgeMaxAboveCollision = 1.5f;

        static void PlaceFacilitiesAtHouses(Scene game, Transform geometry, Transform layout, Transform worldRoot, Vector3 gateInside, List<string> log)
        {
            Transform demo = geometry.Find("DemoWorld");
            if (demo == null) { log.Add("no DemoWorld for facilities"); return; }
            Transform town = game.GetRootGameObjects().FirstOrDefault(root => root.name == "Town")?.transform;
            foreach ((string facilityName, string houseName, Vector2 near) in FacilityHouses)
            {
                Transform facility = layout.Find(facilityName);
                Transform house = demo.GetComponentsInChildren<Transform>(true)
                    .Where(t => t.name == houseName && t.GetComponentsInChildren<Renderer>(true).Length > 0)
                    .OrderBy(t => (new Vector2(t.position.x, t.position.z) - near).sqrMagnitude).FirstOrDefault();
                if (facility == null || house == null) { log.Add("missing house for " + facilityName); continue; }
                Renderer[] parts = house.GetComponentsInChildren<Renderer>(true);
                Bounds bounds = parts[0].bounds;
                foreach (Renderer part in parts) bounds.Encapsulate(part.bounds);
                Vector3 centre = new Vector3(bounds.center.x, 0f, bounds.center.z);
                facility.SetPositionAndRotation(Ground(centre, worldRoot), Quaternion.identity);
                // 성문 쪽 방향의 집 가장자리 바깥 2.5m에 NPC.
                Vector3 toGate = gateInside - centre; toGate.y = 0f; toGate.Normalize();
                float reach = Mathf.Abs(toGate.x) * bounds.extents.x + Mathf.Abs(toGate.z) * bounds.extents.z + 2.5f;
                Transform npc = town != null ? town.Find("Npc_" + facilityName) : null;
                if (npc != null)
                {
                    // 사용자가 문 앞에 놓은 자리가 있으면 그대로, 없으면 성문 쪽 면 앞(임시).
                    int spot = Array.FindIndex(NpcSpots, s => s.facility == facilityName);
                    if (spot >= 0) npc.SetPositionAndRotation(NpcSpots[spot].position, Quaternion.Euler(0f, NpcSpots[spot].yaw, 0f));
                    else npc.SetPositionAndRotation(Ground(centre + toGate * reach, worldRoot), Quaternion.LookRotation(toGate));
                    // Play 때 NPC는 기억한 집 자리로 돌아간다(TownResident.ShowAtHome). 링 시절 값을 지금 자리로 바꾼다.
                    var resident = npc.GetComponent<ProjectNeo.Town.TownResident>();
                    if (resident != null)
                    {
                        var residentData = new SerializedObject(resident);
                        residentData.FindProperty("homePosition").vector3Value = npc.position;
                        residentData.FindProperty("homeYaw").floatValue = npc.eulerAngles.y;
                        residentData.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(resident);
                    }
                }
                log.Add(facilityName + " -> " + houseName + " at (" + centre.x.ToString("0") + ", " + centre.z.ToString("0") + ")");
            }
            // 링 시절 걷기 지점(주민용)과 피난처(전투 때 숨는 곳)는 들판 쪽이다. 걷기 지점은 비우고(시민을 놓을 때 마을 길로 다시 채운다),
            // 피난처는 각 NPC 자리(자기 집 문 앞)로 둔다.
            var director = town != null ? town.GetComponent<ProjectNeo.Town.TownDirector>() : null;
            if (director != null)
            {
                var data = new SerializedObject(director);
                data.FindProperty("wanderPoints").arraySize = 0;
                SerializedProperty shelters = data.FindProperty("shelters");
                var spots = town.Cast<Transform>().Where(t => t.name.StartsWith("Npc_")).Select(t => t.position).ToList();
                shelters.arraySize = spots.Count;
                for (int i = 0; i < spots.Count; i++) shelters.GetArrayElementAtIndex(i).vector3Value = spots[i];
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(director);
            }
        }

        [MenuItem("ProjectNeo/Setup/Place Citizens On Basin Town Paths (SIEGE-43)")]
        public static string ApplyCitizens()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            EditorSceneManager.SaveOpenScenes();
            Scene game = EditorSceneManager.OpenScene(GameFlowSetup.GamePath, OpenSceneMode.Single);
            string result = PlaceCitizens(game, Find<ConstructionWorld>(game).transform.Find("Geometry"));
            EditorSceneManager.MarkSceneDirty(game);
            EditorSceneManager.SaveScene(game);
            AssetDatabase.SaveAssets();
            return result;
        }

        /// <summary>
        /// SIEGE-43: 데모 마을 길(벽돌 길 조각)을 <see cref="WalkCell"/>m 칸으로 묶어 조각이 <see cref="WalkMinPieces"/>개 이상인 칸의
        /// 가운데 맨 위 땅(길 조각 높이와 <see cref="WalkMaxStep"/>m 안)을 산책 지점으로 삼고, 서로 가장 멀리 떨어지게 <see cref="WalkPointCount"/>곳을 고른다(성벽 줄 남쪽만).
        /// 지난 시민을 지우고 링 시절과 같은 시민 여덟 명을 그 지점에 새로 놓는다. 피난처(NPC 문 앞)는 바꾸지 않는다. 다시 실행해도 같은 결과다.
        /// </summary>
        public static string PlaceCitizens(Scene game, Transform geometry)
        {
            Transform town = game.GetRootGameObjects().FirstOrDefault(root => root.name == "Town")?.transform;
            var director = town != null ? town.GetComponent<ProjectNeo.Town.TownDirector>() : null;
            Transform demo = geometry.Find("DemoWorld");
            if (director == null || demo == null) return "no Town director or DemoWorld for citizens";

            // 성벽 줄(성 루트 z) 안쪽 여유를 두고 남쪽의 길 조각만.
            float wallZ = geometry.parent.position.z - WalkWallMargin;
            var cells = new Dictionary<Vector2Int, List<Vector3>>();
            foreach (Transform piece in demo.GetComponentsInChildren<Transform>(false))
            {
                if (!piece.name.StartsWith("SM_Prop_Path_Brick", StringComparison.Ordinal) || piece.position.z > wallZ) continue;
                var key = new Vector2Int(Mathf.FloorToInt(piece.position.x / WalkCell), Mathf.FloorToInt(piece.position.z / WalkCell));
                if (!cells.TryGetValue(key, out var list)) cells[key] = list = new List<Vector3>();
                list.Add(piece.position);
            }
            // 칸 가운데의 맨 위 땅이 길 조각 높이와 다르면(절벽·돋운 길 밑, 지붕 아래) 길찾기 메시가 그 자리에 없으니 버린다.
            var candidates = new List<Vector3>();
            foreach (var cell in cells.Where(c => c.Value.Count >= WalkMinPieces).OrderBy(c => c.Key.y).ThenBy(c => c.Key.x))
            {
                Vector3 centre = cell.Value.Aggregate(Vector3.zero, (sum, p) => sum + p) / cell.Value.Count;
                Vector3 top = Ground(centre, geometry.parent);
                if (Mathf.Abs(top.y - centre.y) <= WalkMaxStep) candidates.Add(top);
            }
            var points = SpreadOut(candidates, WalkPointCount);

            // 지난 시민을 지운다.
            int removed = 0;
            foreach (Transform child in town.Cast<Transform>().ToList())
                if (child.name.StartsWith(GameTownSetup.CitizenPrefix, StringComparison.Ordinal)) { Object.DestroyImmediate(child.gameObject); removed++; }
            var data = new SerializedObject(director);
            SerializedProperty residents = data.FindProperty("residents");
            var keep = new List<Object>();
            for (int r = 0; r < residents.arraySize; r++)
            {
                Object resident = residents.GetArrayElementAtIndex(r).objectReferenceValue;
                if (resident != null) keep.Add(resident);
            }

            var citizens = GameTownSetup.AddCitizens(town, points, new Dictionary<Material, Material>());
            keep.AddRange(citizens);
            residents.arraySize = keep.Count;
            for (int r = 0; r < keep.Count; r++) residents.GetArrayElementAtIndex(r).objectReferenceValue = keep[r];
            SerializedProperty wander = data.FindProperty("wanderPoints");
            wander.arraySize = points.Count;
            for (int i = 0; i < points.Count; i++) wander.GetArrayElementAtIndex(i).vector3Value = points[i];
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(director);
            return "citizens x" + citizens.Count + " (removed " + removed + "), walk points x" + points.Count + " of " + candidates.Count + " path cells";
        }

        /// <summary>첫 점(가장 남서쪽)에서 시작해 이미 고른 점들과 가장 먼 점을 차례로 고른다.</summary>
        static List<Vector3> SpreadOut(List<Vector3> candidates, int count)
        {
            var picked = new List<Vector3>();
            if (candidates.Count == 0) return picked;
            picked.Add(candidates[0]);
            while (picked.Count < count && picked.Count < candidates.Count)
            {
                Vector3 best = candidates[0];
                float bestDistance = -1f;
                foreach (Vector3 candidate in candidates)
                {
                    float nearest = picked.Min(p => (p - candidate).sqrMagnitude);
                    if (nearest > bestDistance) { bestDistance = nearest; best = candidate; }
                }
                if (bestDistance <= 0f) break;
                picked.Add(best);
            }
            return picked;
        }

        // 산책 지점: 길 조각 묶음 칸(m), 칸마다 최소 조각 수, 고를 지점 수, 성벽 줄에서 안쪽으로 뺄 거리(m).
        // WalkMaxStep: 칸 가운데 맨 위 땅과 길 조각 평균 높이의 최대 차이(m).
        const float WalkCell = 10f, WalkWallMargin = 8f, WalkMaxStep = 1f;
        const int WalkMinPieces = 4, WalkPointCount = 14;

        /// <summary>시작 배치: 성벽 줄의 양 끝 탑 칸을 뺀 칸(1~26번), 성문 칸(19번)은 고정 성문 위에 고정 성벽 한 층(2층 성문탑).</summary>
        static InitialBuildPiece[] Seeds(BuildPieceDefinition wall, BuildPieceDefinition gate)
        {
            var seeds = new List<InitialBuildPiece>();
            for (int x = BlockedSides; x < Width - BlockedSides; x++)
                if (x != GateX) seeds.Add(new InitialBuildPiece { definition = wall, cell = new Vector2Int(x, WallRow) });
            seeds.Add(new InitialBuildPiece { definition = gate, cell = new Vector2Int(GateX, WallRow), fixedGate = true });
            seeds.Add(new InitialBuildPiece { definition = wall, cell = new Vector2Int(GateX, WallRow), fixedGate = true });
            return seeds.ToArray();
        }

        static void ApplySpawnCells()
        {
            var battle = AssetDatabase.LoadAssetAtPath<GameBattleSettings>(Data + "/Battle.asset");
            if (battle != null) SetVector2(battle, "spawnCell", SpawnCell);
            (string asset, float offset)[] points = { ("SpawnLeft", -SideOffsetCells), ("SpawnCenter", 0f), ("SpawnRight", SideOffsetCells) };
            foreach ((string asset, float offset) in points)
            {
                var point = AssetDatabase.LoadAssetAtPath<ProjectNeo.Stages.SpawnPointDefinition>(StageSetup.Folder + "/" + asset + ".asset");
                if (point != null) SetVector2(point, "cell", SpawnCell + Vector2.right * offset);
            }
        }

        static void SetVector2(Object target, string property, Vector2 value)
        {
            var data = new SerializedObject(target);
            data.FindProperty(property).vector2Value = value;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        // 그 자리의 땅 높이(성·유닛·주민은 빼고 가장 높은 충돌면).
        static Vector3 Ground(Vector3 point, Transform world)
        {
            Physics.SyncTransforms();
            float best = float.NegativeInfinity;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(point.x, point.y + 400f, point.z), Vector3.down, 800f))
            {
                if (hit.collider.GetComponentInParent<ProjectNeo.Combat.CharacterActor>() != null) continue;
                if (hit.collider.GetComponentInParent<PlacedStructure>() != null) continue;
                if (hit.collider.GetComponentInParent<ProjectNeo.Town.TownResident>() != null) continue;
                best = Mathf.Max(best, hit.point.y);
            }
            return new Vector3(point.x, float.IsNegativeInfinity(best) ? world.position.y : best + 0.05f, point.z);
        }

        static void Place(Transform target, Vector3 position)
        {
            target.SetPositionAndRotation(position, Quaternion.identity);
            if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }

        static T Find<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).FirstOrDefault()
            ?? throw new InvalidOperationException(scene.path + " has no " + typeof(T).Name);

        static T Required<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path)
            ?? throw new InvalidOperationException("Missing asset: " + path);
    }
}
