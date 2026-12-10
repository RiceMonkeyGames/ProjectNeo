#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectNeo.Walls;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    [Category(PlayModeCategories.Prototype)]
    public class CastleKitRoomSurfacePlayTests
    {
        ConstructionWorld world;
        CastleKitDresser dresser;
        float capture;
        CursorLockMode previousLock;
        bool previousVisible;
        static int cleanup;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 30f;
            previousLock = Cursor.lockState; previousVisible = Cursor.visible;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/SyntyGridSpike.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null;
            world = Object.FindAnyObjectByType<ConstructionWorld>();
            dresser = world.GetComponent<CastleKitDresser>();
            while (world.IsRebuilding) yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Scene empty = SceneManager.CreateScene("CastleKitRoomSurfaceCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
            Time.captureDeltaTime = capture;
            Cursor.lockState = previousLock; Cursor.visible = previousVisible;
        }

        [UnityTest]
        public IEnumerator RoomRamps_StayAboveNativeTreads_AcrossEverySeededFlight()
        {
            yield return null;
            Transform[] stairs = dresser.Container.GetComponentsInChildren<Transform>()
                .Where(t => t.name == CastleKitPiece.RoomStairs.ToString()).ToArray();
            Assert.IsNotEmpty(stairs);
            Mesh source = dresser.Settings.Prefab(CastleKitPiece.RoomStairs).GetComponentInChildren<MeshFilter>().sharedMesh;
            var probe = new GameObject("RoomSurfaceVisualProbe");
            var collider = probe.AddComponent<MeshCollider>(); collider.sharedMesh = source;
            var shift = new Vector3(10000f, 10000f, 10000f);
            try
            {
                foreach (Transform stair in stairs)
                {
                    probe.transform.SetPositionAndRotation(stair.position + shift, stair.rotation);
                    probe.transform.localScale = stair.lossyScale;
                    Physics.SyncTransforms();
                    for (int i = 0; i < 20; i++)
                    {
                        float x = Mathf.Lerp(0.25f, 4.75f, (i + 0.5f) / 20f);
                        Vector3 origin = probe.transform.TransformPoint(new Vector3(x, source.bounds.max.y + 2f, -dresser.Settings.StairWidth * 0.5f));
                        Assert.IsTrue(collider.Raycast(new Ray(origin, Vector3.down), out RaycastHit visual, 30f));
                        Vector3 point = visual.point - shift;
                        RaycastHit[] hits = Physics.RaycastAll(point + Vector3.up * 0.35f, Vector3.down, 0.9f, ~0,
                            QueryTriggerInteraction.Ignore).Where(h => h.collider.name == CastleKitPiece.RoomCollider.ToString()).ToArray();
                        Assert.IsNotEmpty(hits, stair.parent.name + ": missing ramp at " + point);
                        float delta = hits.OrderBy(h => Mathf.Abs(h.point.y - point.y)).First().point.y - point.y;
                        Assert.That(delta, Is.InRange(-0.005f, 0.15f), stair.parent.name + ": feet must not sink into the native tread.");
                    }
                }
            }
            finally { Object.DestroyImmediate(probe); }
        }

        [UnityTest]
        public IEnumerator LiftedRoomRamps_KeepLocalPathsThroughBothFlightsAndTheLanding()
        {
            yield return null;
            var cell = new Vector2Int(4, 3);
            StairRoom room = dresser.Rooms[cell];
            BuildPlacement storey = world.Layout.At(cell, room.BaseLevel);
            CastleKitSettings kit = dresser.Settings;
            StairWell well = StairWell.Create(cell, world.Grid.CellSize, storey.Elevation, storey.Definition.Height,
                room.FootFace, room.FirstFlightFace, kit.RoomWallInset, kit.RoomLandingDepth, kit.RoomHoleOverhang, kit.RoomFlightWidth);
            Vector3 lift = Vector3.up * (kit.RoomStairTreadRise * storey.Definition.Height * 0.5f / kit.ModuleSize);
            Vector3[] points = { Vector3.Lerp(well.FirstBottom, well.FirstTop, 0.15f) + lift,
                Vector3.Lerp(well.FirstBottom, well.FirstTop, 0.85f) + lift, well.LandingFirst, well.LandingSecond,
                Vector3.Lerp(well.SecondBottom, well.SecondTop, 0.15f) + lift,
                Vector3.Lerp(well.SecondBottom, well.SecondTop, 0.85f) + lift };
            for (int i = 1; i < points.Length; i++)
            {
                Assert.IsTrue(NavMesh.SamplePosition(world.transform.TransformPoint(points[i - 1]), out NavMeshHit from, 0.65f, NavMesh.AllAreas));
                Assert.IsTrue(NavMesh.SamplePosition(world.transform.TransformPoint(points[i]), out NavMeshHit to, 0.65f, NavMesh.AllAreas));
                var path = new NavMeshPath();
                Assert.IsTrue(NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path));
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, "Local room segment " + i);
                float length = 0f;
                for (int c = 1; c < path.corners.Length; c++) length += Vector3.Distance(path.corners[c - 1], path.corners[c]);
                Assert.Less(length, 10f, "Must not detour through a different stair room.");
            }
        }
    }
}
#endif
