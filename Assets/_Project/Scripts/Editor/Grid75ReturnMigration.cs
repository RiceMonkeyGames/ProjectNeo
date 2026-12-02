using System;
using System.Linq;
using ProjectNeo.Siege;
using ProjectNeo.Walls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// FLOW-05(사용자 결정 2026-12-01): 성벽 격자를 5m 칸(SIEGE-38)에서 7.5m 칸, 5m 층으로 되돌린다. 킷은 칸에 맞춰 1.5배 늘린다(SIEGE-35 늘림).
    /// 공용 조각 정의(성벽·계단·보루·성문)는 GUID를 지킨 채 값만 바꾸고(<see cref="Grid75Migration.ConfigurePieces"/>), 밸런스는
    /// <see cref="PieceBalanceSetup"/>(한 칸 값 1.5배)를 다시 쓴다. 프로토타입 씬(건설·성벽 지휘·수성전)의 미터 자리는 칸 비율(7.5/5)로 넓힌다.
    /// Game 씬은 <see cref="GameBasinSetup.ApplyGridToGameScene"/>로 북쪽 성벽 격자만 28×8칸으로 다시 맞춘다. 5m 시험 씬(SyntyGridSpike)은 그대로 둔다.
    /// 한 번만 실행한다(이미 7.5m면 멈춘다).
    /// </summary>
    public static class Grid75ReturnMigration
    {
        const float OldCell = Grid5Migration.Cell;
        const float Widen = Grid75Migration.Cell / OldCell;
        const string Construction = "Assets/_Project/Data/ConstructionPrototype/";
        const string Siege = "Assets/_Project/Data/SiegePrototype/";

        [MenuItem("ProjectNeo/Setup/Migrate Wall Grid Back To 7.5m Stretch (FLOW-05)")]
        public static void Migrate()
        {
            if (EditorSceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the active scene first.");
            var constructionGrid = Required<BuildGridDefinition>(Construction + "Grid.asset");
            if (Mathf.Approximately(constructionGrid.CellSize, Grid75Migration.Cell)) throw new InvalidOperationException("Already on the 7.5m grid.");

            Grid75Migration.ConfigurePieces();
            Grid75Migration.ConfigureGate(Required<BuildPieceDefinition>(Siege + "Gate.asset"));
            SetCell(constructionGrid);
            SetCell(Required<BuildGridDefinition>(Siege + "Grid.asset"));
            ScaleCamera(Required<BuildCameraSettings>(Construction + "Camera.asset"));
            ScaleCamera(Required<BuildCameraSettings>(Siege + "Camera.asset"));
            AssetDatabase.SaveAssets();
            PieceBalanceSetup.Apply();
            GameCastleKitSetup.ApplyBattlementCover();

            MigratePrototypeScene(ConstructionPrototypeSetup.ScenePath);
            MigratePrototypeScene(WallCommandSetup.ScenePath);
            MigratePrototypeScene(SiegePrototypeSetup.ScenePath);
            Grid75Migration.RebuildVerificationScenes();
            Debug.Log(GameBasinSetup.ApplyGridToGameScene());
            AssetDatabase.SaveAssets();
        }

        static void SetCell(BuildGridDefinition grid)
        {
            var data = new SerializedObject(grid);
            data.FindProperty("cellSize").floatValue = Grid75Migration.Cell;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(grid);
        }

        // 판이 칸 비율만큼 넓어지므로 건설 화면도 같은 비율로 넓힌다.
        static void ScaleCamera(BuildCameraSettings camera)
        {
            var data = new SerializedObject(camera);
            foreach (string name in new[] { "orthographicSize", "distance", "minZoom", "maxZoom" })
                data.FindProperty(name).floatValue *= Widen;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(camera);
        }

        /// <summary>
        /// 프로토타입 씬 하나를 7.5m 격자에 맞춘다: 성 판·바닥을 격자 크기로 넓히고, 미터로 놓인 루트 오브젝트(유닛·플레이어 등)를
        /// 판 가운데를 기준으로 넓힌다. 칸 좌표로 정한 배치는 그대로다. 층은 5m 그대로라 높이는 바꾸지 않는다.
        /// </summary>
        static void MigratePrototypeScene(string path)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            ConstructionWorld world = Find<ConstructionWorld>(scene);
            BuildGridDefinition grid = world.Grid;
            float width = grid.Width * grid.CellSize, depth = grid.Depth * grid.CellSize;
            world.transform.position = new Vector3(-width * 0.5f, 0f, -depth * 0.5f);
            Transform ground = world.transform.Find("Geometry/Ground");
            ground.localScale = new Vector3(width, 1f, depth);
            ground.localPosition = new Vector3(width * 0.5f, -0.5f, depth * 0.5f);
            EditorUtility.SetDirty(world);

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root == world.gameObject || root.GetComponent<Canvas>() != null || root.GetComponent<Light>() != null
                    || root.GetComponent<Camera>() != null || root.GetComponent<UnityEngine.EventSystems.EventSystem>() != null) continue;
                root.transform.position = Wide(root.transform.position);
                if (PrefabUtility.IsPartOfPrefabInstance(root)) PrefabUtility.RecordPrefabInstancePropertyModifications(root.transform);
            }
            var director = Find<SiegeDirector>(scene, false);
            if (director != null)
            {
                var data = new SerializedObject(director);
                SerializedProperty allies = data.FindProperty("allySpawnPoints");
                for (int i = 0; i < allies.arraySize; i++) allies.GetArrayElementAtIndex(i).vector3Value = Wide(allies.GetArrayElementAtIndex(i).vector3Value);
                SerializedProperty enemy = data.FindProperty("enemySpawnPoint");
                enemy.vector3Value = Wide(enemy.vector3Value);
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(director);
            }
            var orbit = Find<ConstructionCameraController>(scene, false);
            if (orbit != null)
            {
                var settings = (BuildCameraSettings)new SerializedObject(orbit).FindProperty("settings").objectReferenceValue;
                var camera = orbit.GetComponent<Camera>();
                if (settings != null)
                {
                    camera.orthographicSize = settings.OrthographicSize;
                    camera.transform.position = -(camera.transform.forward * settings.Distance);
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static Vector3 Wide(Vector3 point) => new Vector3(point.x * Widen, point.y, point.z * Widen);

        static T Find<T>(Scene scene, bool required = true) where T : Component
        {
            T found = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).FirstOrDefault();
            if (found == null && required) throw new InvalidOperationException(scene.path + " has no " + typeof(T).Name);
            return found;
        }

        static T Required<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path)
            ?? throw new InvalidOperationException("Missing asset: " + path);
    }
}
