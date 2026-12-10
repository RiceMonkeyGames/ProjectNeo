using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProjectNeo.Flow;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>
    /// BUG-north-plain-ground / SIEGE-42: Game 씬 성벽 북쪽 건설 줄에서 보이는 들판(FK 땅 조각 렌더러)과 실제로 딛는 면(충돌)이
    /// 거의 같은 높이인지 10m×5m 간격으로 잰다. 보이는 면은 땅 조각 메시에 임시 충돌체를 붙여 위에서 쏘아 잰다.
    /// 보이는 풀이 격자선(판 위 0.02m)보다 높지 않아야 건설 화면에서 칸이 보인다.
    /// </summary>
    [Category(PlayModeCategories.GameScene)]
    public class GameBuildBandGroundPlayTests
    {
        const float Tolerance = 0.15f, GridLineHeight = 0.02f;
        static int cleanup;
        readonly List<GameObject> probes = new List<GameObject>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Reset();
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (GameObject probe in probes) if (probe != null) Object.Destroy(probe);
            probes.Clear();
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("GameBuildBandGroundCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
            GameSession.Reset();
        }

        [UnityTest]
        public IEnumerator BuildBand_VisibleGroundMatchesWalkSurface()
        {
            ConstructionWorld world = Object.FindAnyObjectByType<ConstructionWorld>();
            Transform root = world.transform, geometry = root.Find("Geometry");
            float width = world.Grid.Width * world.Grid.CellSize, depth = world.Grid.Depth * world.Grid.CellSize, cell = world.Grid.CellSize;

            // 보이는 땅: 켜진 FK 땅 조각 렌더러의 메시에 임시 충돌체(꺼진 원래 충돌체와 별개).
            var visible = new HashSet<Collider>();
            foreach (MeshRenderer renderer in geometry.GetComponentsInChildren<MeshRenderer>(false))
            {
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                if (!renderer.enabled || filter == null || filter.sharedMesh == null || !filter.sharedMesh.name.StartsWith("SM_Generic_Ground")) continue;
                var probe = new GameObject("VisibleGroundProbe");
                probe.transform.SetParent(filter.transform, false);
                var collider = probe.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                visible.Add(collider);
                probes.Add(probe);
            }
            Assert.Greater(visible.Count, 0, "건설 줄에 보이는 땅 조각이 있어야 한다.");
            yield return new WaitForFixedUpdate();
            Physics.SyncTransforms();

            var failures = new List<string>();
            int samples = 0;
            // 성벽 줄(0번 줄)과 양 끝 탑 칸은 건물이 덮는다. 그 밖의 칸 가운데를 잰다.
            for (float z = cell * 1.5f; z < depth; z += 5f)
                for (float x = cell * 1.5f; x < width - cell; x += 10f)
                {
                    Vector3 point = root.TransformPoint(new Vector3(x, 0f, z));
                    float seen = float.NegativeInfinity, walk = float.NegativeInfinity;
                    foreach (RaycastHit hit in Physics.RaycastAll(point + Vector3.up * 100f, Vector3.down, 200f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (visible.Contains(hit.collider)) { seen = Mathf.Max(seen, hit.point.y); continue; }
                        if (!hit.collider.transform.IsChildOf(geometry) || hit.collider.GetComponentInParent<PlacedStructure>() != null) continue;
                        walk = Mathf.Max(walk, hit.point.y);
                    }
                    samples++;
                    float seenLocal = root.InverseTransformPoint(new Vector3(point.x, seen, point.z)).y;
                    float walkLocal = root.InverseTransformPoint(new Vector3(point.x, walk, point.z)).y;
                    if (float.IsNegativeInfinity(seen) || float.IsNegativeInfinity(walk)
                        || Mathf.Abs(seenLocal - walkLocal) > Tolerance || seenLocal > GridLineHeight)
                        failures.Add("(" + x + ", " + z + ") visible=" + seenLocal.ToString("0.00") + " walk=" + walkLocal.ToString("0.00"));
                }
            // 7.5m 칸 28×8칸 띠(210m × 60m)에서 표본은 약 200개다(FLOW-05).
            Assert.Greater(samples, 150);
            Assert.IsEmpty(failures, failures.Count + "/" + samples + " samples off:\n" + string.Join("\n", failures.Take(20)));
        }
    }
}
