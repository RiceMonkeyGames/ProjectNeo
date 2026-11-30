using System;
using System.Collections.Generic;
using ProjectNeo.Stages;
using ProjectNeo.Walls;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// PERF-playmode-game-scene: Game 길찾기 메시를 걸을 수 있는 곳(성벽 띠·접근 들판·적 출현 자리·마을)에만 만든다.
    /// 전에는 먼 산·언덕까지 약 2.2km 넓이를 씬 시작마다 통째로 구워 한 번에 약 5초가 걸렸다(이 범위로 약 0.3초).
    /// NavMeshSurface를 Volume 수집으로 바꾸고 범위를 이 값들로 정한다. 여러 번 실행해도 결과가 같다.
    /// </summary>
    public static class GameNavVolumeSetup
    {
        // 걸어 다니는 곳의 바닥 루트(Geometry 아래)와 마을 건물·꾸밈(Geometry/DemoWorld 아래).
        static readonly string[] PlayRoots = { "Ground", "ApproachBridge", "Foundation", "EndTowers" };
        static readonly string[] TownRoots = { "Building", "Preset_Buildings_Group", "Castle_Exterior_Dressing", "Castle_Interior_Dressing", "Props" };
        // 가장자리 여유: 끝에 선 유닛·사다리·출현 무리가 메시 밖으로 나가지 않게 한다.
        const float HorizontalMargin = 25f, VerticalMargin = 15f;
        const string SpawnFolder = "Assets/_Project/Data/GameFlow/Stages";

        [MenuItem("ProjectNeo/Setup/Limit Game NavMesh To Play Area (PERF-playmode-game-scene)")]
        public static string ApplyToGameScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            EditorSceneManager.SaveOpenScenes();
            Scene game = EditorSceneManager.OpenScene(GameFlowSetup.GamePath, OpenSceneMode.Single);
            string result = Apply(game);
            EditorSceneManager.MarkSceneDirty(game);
            EditorSceneManager.SaveScene(game);
            return result;
        }

        /// <summary>열린 Game 씬의 길찾기 표면을 걸을 수 있는 범위로 줄인다. 저장은 부르는 쪽이 한다.</summary>
        internal static string Apply(Scene game)
        {
            ConstructionWorld world = null; Transform town = null;
            foreach (GameObject root in game.GetRootGameObjects())
            {
                if (world == null) world = root.GetComponentInChildren<ConstructionWorld>(true);
                if (root.name == "Town") town = root.transform;
            }
            if (world == null) throw new InvalidOperationException("Game scene has no ConstructionWorld.");
            Transform geometry = world.transform.Find("Geometry");
            NavMeshSurface surface = geometry != null ? geometry.GetComponent<NavMeshSurface>() : null;
            if (surface == null) throw new InvalidOperationException("Game Geometry has no NavMeshSurface.");

            var area = new Bounds(); bool any = false;
            void Add(Bounds bounds) { if (!any) { area = bounds; any = true; } else area.Encapsulate(bounds); }
            foreach (string name in PlayRoots)
            {
                Transform part = geometry.Find(name);
                if (part != null) foreach (Collider collider in part.GetComponentsInChildren<Collider>(true)) Add(collider.bounds);
            }
            Transform demo = geometry.Find("DemoWorld");
            if (demo != null)
                foreach (string name in TownRoots)
                {
                    Transform part = demo.Find(name);
                    if (part != null) foreach (Collider collider in part.GetComponentsInChildren<Collider>(true)) Add(collider.bounds);
                }
            if (town != null) foreach (Renderer renderer in town.GetComponentsInChildren<Renderer>(true)) Add(renderer.bounds);
            float cell = world.Grid.CellSize;
            foreach (string guid in AssetDatabase.FindAssets("t:SpawnPointDefinition", new[] { SpawnFolder }))
            {
                var point = AssetDatabase.LoadAssetAtPath<SpawnPointDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (point == null) continue;
                Vector3 local = new Vector3(point.Cell.x * cell, 0f, point.Cell.y * cell);
                Add(new Bounds(world.transform.TransformPoint(local), Vector3.one * cell));
            }
            if (!any) throw new InvalidOperationException("No play-area geometry found under Game Geometry.");
            area.Expand(new Vector3(HorizontalMargin * 2f, VerticalMargin * 2f, HorizontalMargin * 2f));

            surface.collectObjects = CollectObjects.Volume;
            surface.center = surface.transform.InverseTransformPoint(area.center);
            surface.size = area.size;
            EditorUtility.SetDirty(surface);
            return "Game NavMesh volume center=" + area.center + " size=" + area.size;
        }
    }
}
