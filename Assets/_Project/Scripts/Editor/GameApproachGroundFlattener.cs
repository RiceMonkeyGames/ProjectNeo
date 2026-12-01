using System;
using System.Collections.Generic;
using System.Linq;
using ProjectNeo.Walls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ProjectNeo.Editor
{
    /// <summary>
    /// BUG-north-plain-ground / SIEGE-42: 성벽 북쪽 건설 줄(42×12칸)에서 플레이어·부대·길찾기는 숨은 평평한 판(Ground, 윗면 = 성 루트 y)을 딛는데,
    /// 보이는 들판 조각(FK <c>SM_Generic_Ground_*</c>)은 그보다 최대 1.4m 높거나 1m 낮아 발이 묻히거나 뜨고, 건설 격자선이 풀에 묻혔다.
    /// 사용자 결정(2026-12-01): 보이는 풀을 판에 맞춰 눌러 편다. 들판 조각마다 메시 복사본을 만들어 건설 줄 안의 꼭짓점 높이를
    /// 판 바로 아래 얇은 층(<see cref="Squash"/>, -<see cref="LayerDepth"/>~0m)으로 누르고, 건설 줄 밖으로 <see cref="Blend"/>m 동안
    /// 원래 높이로 되돌린다(가장자리에서 <see cref="EdgeMargin"/>m 바깥부터, ApproachBridge도 같은 무게). 성벽 줄 안쪽(남쪽, 마을)은 바꾸지 않고 성벽 칸 밑(안쪽 절반)에서 이어 준다.
    /// 누르는 함수는 높이 순서를 지키므로(단조 증가) 겹친 조각 가운데 원래 위에 보이던 것(풀·흙길·진흙)이 그대로 위에 보인다.
    /// 풀은 판 윗면보다 높지 않아 격자선(판 위 0.02m)이 가려지지 않는다. 게임 판(충돌·길찾기·배치)은 바꾸지 않는다.
    /// 켜진 충돌체(데모 마을의 옛 들판 조각)는 같은 눌린 메시로 바꿔 판 위 혹을 없앤다. 꺼진 충돌체(ApproachGround)는 원래 메시를 두어
    /// ApproachBridge가 원래 보이는 땅 높이를 다시 잴 수 있게 한다. 원본 메시를 이름으로 다시 찾아 쓰므로 다시 실행해도 같은 결과다.
    /// </summary>
    public static class GameApproachGroundFlattener
    {
        public const string MeshFolder = "Assets/_Project/Data/GameFlow/FlatGround";
        public const string GroundMeshPrefix = "SM_Generic_Ground";
        // 저장한 메시 에셋 이름은 파일 이름을 따른다. "<원본 메시 이름>_Flat_<번호>"로 원본을 다시 찾는다.
        const string FlatTag = "_Flat_";
        // 건설 줄 밖에서 원래 높이로 돌아가는 거리(m). ApproachBridge도 같은 무게(KeepWeight)로 이어진다.
        public const float Blend = 10f;
        // 되돌림은 건설 줄 가장자리에서 이만큼 바깥부터 시작한다(m). 낮은 다각형 땅의 큰 삼각형이 줄 안쪽까지 솟지 않게.
        public const float EdgeMargin = 5f;
        // 눌린 풀 층의 두께(m). 판 윗면(0)에서 이만큼 아래까지.
        public const float LayerDepth = 0.14f;
        // 원래 높이 차이를 얼마나 부드럽게 누를지(m). 판 높이 근처 ±이 값 안의 높낮이 순서를 가장 잘 나눈다.
        const float SquashSoftness = 1.5f;

        [MenuItem("ProjectNeo/Setup/Flatten Build Band Ground In Game Scene (BUG-north-plain-ground)")]
        public static string ApplyToGameScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            EditorSceneManager.SaveOpenScenes();
            Scene game = EditorSceneManager.OpenScene(GameFlowSetup.GamePath, OpenSceneMode.Single);
            ConstructionWorld world = game.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ConstructionWorld>(true)).First();
            Transform geometry = world.transform.Find("Geometry");
            // 다리는 원래 땅(꺼진 ApproachGround 충돌체)을 재고 같은 무게로 이어지므로 함께 다시 만든다.
            string result = GameBasinSetup.BuildApproachBridge(world.transform, geometry) + "\n" + Apply(world.transform, geometry);
            EditorSceneManager.MarkSceneDirty(game);
            EditorSceneManager.SaveScene(game);
            AssetDatabase.SaveAssets();
            return result;
        }

        /// <summary>판 높이를 0으로 둔 성 루트 기준 높이를 얇은 층으로 누른다(단조 증가, 값은 -<see cref="LayerDepth"/> ~ 0).</summary>
        public static float Squash(float height) => LayerDepth * 0.5f * ((float)Math.Tanh(height / SquashSoftness) - 1f);

        /// <summary>
        /// 성 루트 기준 (x, z)에서 원래 높이를 얼마나 남길지(0 = 완전히 누름, 1 = 원래 높이).
        /// 건설 줄 북·동·서쪽은 줄 가장자리에서의 거리로, 남쪽은 성벽 칸(0~cell m) 안에서 마을 쪽으로 되돌린다.
        /// </summary>
        public static float KeepWeight(float x, float z, float width, float depth, float cell)
        {
            float dx = Mathf.Max(0f, Mathf.Max(-x - EdgeMargin, x - width - EdgeMargin));
            float dz = Mathf.Max(0f, z - depth - EdgeMargin);
            float outside = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sqrt(dx * dx + dz * dz) / Blend));
            // 성벽 칸(0~cell m) 안쪽 절반에서만 되돌린다. 큰 삼각형이 성벽 바깥면(cell m) 앞까지 꺼지지 않게.
            float half = cell * 0.5f;
            float south = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((half - z) / half));
            return Mathf.Max(outside, south);
        }

        public static string Apply(Transform worldRoot, Transform geometry)
        {
            var grid = worldRoot.GetComponent<ConstructionWorld>().Grid;
            float width = grid.Width * grid.CellSize, depth = grid.Depth * grid.CellSize, cell = grid.CellSize;
            if (!AssetDatabase.IsValidFolder(MeshFolder))
                AssetDatabase.CreateFolder(MeshFolder.Substring(0, MeshFolder.LastIndexOf('/')), MeshFolder.Substring(MeshFolder.LastIndexOf('/') + 1));

            var originals = new Dictionary<string, Mesh>();
            int index = 0, swappedColliders = 0, vertices = 0;
            var written = new HashSet<string>();
            foreach (MeshFilter filter in geometry.GetComponentsInChildren<MeshFilter>(false))
            {
                Mesh current = filter.sharedMesh;
                if (current == null) continue;
                Mesh source = Original(current, originals);
                if (source == null || !source.name.StartsWith(GroundMeshPrefix, StringComparison.Ordinal)) continue;
                if (!Touches(filter.GetComponent<Renderer>(), worldRoot, width, depth)) continue;

                Transform tile = filter.transform;
                Vector3[] points = source.vertices;
                bool changed = false;
                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 local = worldRoot.InverseTransformPoint(tile.TransformPoint(points[i]));
                    float keep = KeepWeight(local.x, local.z, width, depth, cell);
                    if (keep >= 1f) continue;
                    local.y = Mathf.Lerp(Squash(local.y), local.y, keep);
                    points[i] = tile.InverseTransformPoint(worldRoot.TransformPoint(local));
                    changed = true;
                }
                if (!changed) continue;

                string path = MeshFolder + "/" + source.name + FlatTag + index.ToString("000") + ".asset";
                index++;
                written.Add(path);
                Mesh flat = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                bool created = flat == null;
                if (created) flat = new Mesh();
                flat.Clear();
                EditorUtility.CopySerialized(source, flat);
                flat.name = System.IO.Path.GetFileNameWithoutExtension(path);
                flat.vertices = points;
                flat.RecalculateNormals();
                if (source.tangents.Length > 0) flat.RecalculateTangents();
                flat.RecalculateBounds();
                if (created) AssetDatabase.CreateAsset(flat, path);
                else EditorUtility.SetDirty(flat);
                // 다시 실행할 때 원본을 찾도록 원본 메시 ID를 가져오기 설정에 적어 둔다(같은 이름의 메시가 여러 팩에 있다).
                AssetImporter importer = AssetImporter.GetAtPath(path);
                string sourceId = GlobalObjectId.GetGlobalObjectIdSlow(source).ToString();
                if (importer.userData != sourceId)
                {
                    AssetDatabase.SaveAssetIfDirty(flat);
                    importer.userData = sourceId;
                    importer.SaveAndReimport();
                    flat = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                }
                vertices += points.Length;

                filter.sharedMesh = flat;
                EditorUtility.SetDirty(filter);
                // 켜진 충돌체만 같은 눌린 메시로(판 위 혹 제거). 꺼진 충돌체는 원래 메시로 둔다(ApproachBridge가 원래 땅을 잰다).
                foreach (MeshCollider collider in filter.GetComponents<MeshCollider>())
                {
                    Mesh wanted = collider.enabled ? flat : source;
                    if (collider.sharedMesh == wanted) continue;
                    collider.sharedMesh = wanted;
                    EditorUtility.SetDirty(collider);
                    if (collider.enabled) swappedColliders++;
                }
            }
            // 이번에 쓰지 않은 지난 메시 에셋을 지운다.
            foreach (string stale in AssetDatabase.FindAssets("t:Mesh", new[] { MeshFolder }).Select(AssetDatabase.GUIDToAssetPath)
                         .Where(p => !written.Contains(p)).ToList())
                AssetDatabase.DeleteAsset(stale);
            return "flattened ground tiles x" + index + " (" + vertices + " verts), enabled colliders swapped x" + swappedColliders;
        }

        // 건설 줄과 그 바깥 되돌림 띠에 걸치는지(성벽 줄 남쪽만 걸치는 마을 땅은 뺀다).
        static bool Touches(Renderer renderer, Transform worldRoot, float width, float depth)
        {
            if (renderer == null) return false;
            Bounds bounds = renderer.bounds;
            Vector3 a = worldRoot.InverseTransformPoint(bounds.min), b = worldRoot.InverseTransformPoint(bounds.max);
            float minX = Mathf.Min(a.x, b.x), maxX = Mathf.Max(a.x, b.x), minZ = Mathf.Min(a.z, b.z), maxZ = Mathf.Max(a.z, b.z);
            float reach = EdgeMargin + Blend;
            return maxX > -reach && minX < width + reach && maxZ > 0f && minZ < depth + reach;
        }

        // 이미 눌린 메시(이 폴더의 에셋)면 가져오기 설정에 적어 둔 원본 메시를 찾는다.
        static Mesh Original(Mesh mesh, Dictionary<string, Mesh> cache)
        {
            string path = AssetDatabase.GetAssetPath(mesh);
            if (!path.StartsWith(MeshFolder + "/", StringComparison.Ordinal)) return mesh;
            string sourceId = AssetImporter.GetAtPath(path).userData;
            if (cache.TryGetValue(sourceId, out Mesh found)) return found;
            if (!GlobalObjectId.TryParse(sourceId, out GlobalObjectId id) || !(GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) is Mesh source))
                throw new InvalidOperationException("Original mesh of " + path + " not found (" + sourceId + ")");
            cache[sourceId] = source;
            return source;
        }
    }
}
