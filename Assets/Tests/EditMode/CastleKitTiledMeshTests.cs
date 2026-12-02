using System.Collections.Generic;
using NUnit.Framework;
using ProjectNeo.Walls;
using UnityEngine;

namespace ProjectNeo.Tests
{
    public class CastleKitTiledMeshTests
    {
        readonly List<Object> created = new List<Object>();
        Mesh source;

        [SetUp]
        public void SetUp()
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            source = Object.Instantiate(cube.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(cube);
            created.Add(source);
            Vector3[] vertices = source.vertices;
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = Vector3.Scale(vertices[i], new Vector3(5f, 0.25f, 5f)) - new Vector3(2.5f, 0.125f, 2.5f);
            source.vertices = vertices; source.RecalculateBounds();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created) if (item != null) Object.DestroyImmediate(item);
            created.Clear();
        }

        [TestCase(0.142f, 0.646f)]
        [TestCase(1.5f, 1.5f)]
        public void NarrowAndWideDecks_PreserveTexelDensityAndFootprint(float x, float z)
        {
            Vector3[] original = source.vertices;
            var fit = new Vector3(x, 1f, z);
            Mesh mesh = CastleKitTiledMesh.Create(source, fit); created.Add(mesh);
            Assert.That(Vector3.Distance(mesh.bounds.min, Vector3.Scale(source.bounds.min, fit)), Is.LessThan(1e-5f));
            Assert.That(Vector3.Distance(mesh.bounds.max, Vector3.Scale(source.bounds.max, fit)), Is.LessThan(1e-5f));
            Vector3[] vertices = mesh.vertices, normals = mesh.normals;
            Vector2[] uv = mesh.uv;
            int[] triangles = mesh.triangles;
            float area = 0f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                if (normals[a].y < 0.99f) continue;
                float worldArea = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]).magnitude * 0.5f;
                Vector2 ab = uv[b] - uv[a], ac = uv[c] - uv[a];
                float uvArea = Mathf.Abs(ab.x * ac.y - ab.y * ac.x) * 0.5f;
                if (worldArea < 1e-7f) continue;
                Assert.That(worldArea / uvArea, Is.EqualTo(25f).Within(1e-3f), "Cut/repeated boards keep source UV density.");
                area += worldArea;
            }
            Assert.That(area, Is.EqualTo(25f * x * z).Within(1e-3f), "No missing/overlapping top area.");
            CollectionAssert.AreEqual(original, source.vertices, "Source mesh must remain untouched.");
        }

        [Test]
        public void CutEdge_StillHasAnEndFace_AndExtendedBeamKeepsItsBounds()
        {
            var fit = new Vector3(0.75f, 3.1f, 1f);
            Mesh mesh = CastleKitTiledMesh.Create(source, fit); created.Add(mesh);
            Assert.That(Vector3.Distance(mesh.bounds.size, Vector3.Scale(source.bounds.size, fit)), Is.LessThan(1e-5f));
            bool hasEnd = false;
            Vector3[] vertices = mesh.vertices, normals = mesh.normals;
            for (int i = 0; i < vertices.Length; i++)
                if (normals[i].x < -0.99f && Mathf.Abs(vertices[i].x - mesh.bounds.min.x) < 1e-5f) hasEnd = true;
            Assert.IsTrue(hasEnd, "Clipping a beam/deck must not leave its cut edge open.");
            Assert.AreEqual(source.subMeshCount, mesh.subMeshCount);
        }

        [Test]
        public void WiderStair_MovesSidePostsAndKeepsTreadTexelDensity()
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh box = cube.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(cube);
            var stair = new Mesh(); created.Add(stair);
            stair.CombineMeshes(new[]
            {
                new CombineInstance { mesh = box, transform = Matrix4x4.TRS(new Vector3(0f, 2.5f, 0f), Quaternion.identity, new Vector3(0.1f, 5f, 0.1f)) },
                new CombineInstance { mesh = box, transform = Matrix4x4.TRS(new Vector3(0f, 2.5f, -2f), Quaternion.identity, new Vector3(0.1f, 5f, 0.1f)) },
                new CombineInstance { mesh = box, transform = Matrix4x4.TRS(new Vector3(0f, 2.5f, -1f), Quaternion.identity, new Vector3(0.3f, 0.1f, 2f)) }
            });
            Mesh mesh = CastleKitStairMesh.Create(stair, 2f, 3f); created.Add(mesh);
            Assert.That(mesh.bounds.size.z, Is.EqualTo(3.1f).Within(1e-4f));
            Assert.That(mesh.bounds.size.y, Is.EqualTo(5f).Within(1e-4f));
            Vector3[] vertices = mesh.vertices, normals = mesh.normals;
            Vector2[] uv = mesh.uv;
            int[] triangles = mesh.triangles;
            float area = 0f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                if (normals[a].y < 0.99f || Mathf.Abs(vertices[a].y - 2.55f) > 1e-4f) continue;
                float physical = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]).magnitude * 0.5f;
                Vector2 ab = uv[b] - uv[a], ac = uv[c] - uv[a];
                float texture = Mathf.Abs(ab.x * ac.y - ab.y * ac.x) * 0.5f;
                if (physical < 1e-7f) continue;
                Assert.That(physical / texture, Is.EqualTo(0.6f).Within(1e-4f));
                area += physical;
            }
            Assert.That(area, Is.EqualTo(0.9f).Within(1e-4f));
        }
    }
}
