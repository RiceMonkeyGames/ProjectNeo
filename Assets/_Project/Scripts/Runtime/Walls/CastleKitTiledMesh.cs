using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectNeo.Walls
{
    /// <summary>상자형 바닥·지지대 외형을 원본 UV 밀도로 잘라 잇는다. 통로·충돌 치수는 배치 규칙이 계속 맡는다.</summary>
    public static class CastleKitTiledMesh
    {
        struct Vertex
        {
            public Vector3 Position, Normal;
            public Vector4 Tangent;
            public Vector2 Uv, Uv2;

            public static Vertex Lerp(Vertex a, Vertex b, float t) => new Vertex
            {
                Position = Vector3.LerpUnclamped(a.Position, b.Position, t),
                Normal = Vector3.LerpUnclamped(a.Normal, b.Normal, t).normalized,
                Tangent = Vector4.LerpUnclamped(a.Tangent, b.Tangent, t),
                Uv = Vector2.LerpUnclamped(a.Uv, b.Uv, t),
                Uv2 = Vector2.LerpUnclamped(a.Uv2, b.Uv2, t)
            };
        }

        public static Mesh Create(Mesh source, Vector3 fit)
        {
            if (source == null || fit.x <= 0f || fit.y <= 0f || fit.z <= 0f) return null;
            Vector3 native = source.bounds.size, size = Vector3.Scale(native, fit);
            if (native.x <= 0f || native.y <= 0f || native.z <= 0f) return null;
            Vector3 origin = source.bounds.max, targetOrigin = Vector3.Scale(origin, fit);
            Vector3[] vertices = source.vertices, normals = source.normals;
            Vector4[] tangents = source.tangents;
            Vector2[] uv = source.uv, uv2 = source.uv2;
            var positions = new List<Vector3>();
            var outputNormals = new List<Vector3>();
            var outputTangents = new List<Vector4>();
            var outputUv = new List<Vector2>();
            var outputUv2 = new List<Vector2>();
            var polygon = new List<Vertex>(8);
            var clipped = new List<Vertex>(8);
            var triangles = new List<int>[source.subMeshCount];
            for (int sub = 0; sub < source.subMeshCount; sub++) triangles[sub] = new List<int>();
            int nx = Mathf.CeilToInt(fit.x), ny = Mathf.CeilToInt(fit.y), nz = Mathf.CeilToInt(fit.z);
            for (int x = 0; x < nx; x++)
                for (int y = 0; y < ny; y++)
                for (int z = 0; z < nz; z++)
                {
                    var tile = new Vector3(Mathf.Min(native.x, size.x - x * native.x),
                        Mathf.Min(native.y, size.y - y * native.y), Mathf.Min(native.z, size.z - z * native.z));
                    var offset = new Vector3(-x * native.x, -y * native.y, -z * native.z);
                    for (int sub = 0; sub < source.subMeshCount; sub++)
                    {
                        int[] indices = source.GetTriangles(sub);
                        for (int i = 0; i < indices.Length; i += 3)
                        {
                            Vector3 face = Vector3.Cross(vertices[indices[i + 1]] - vertices[indices[i]],
                                vertices[indices[i + 2]] - vertices[indices[i]]).normalized;
                            // 잘린 가장자리를 열어 두지 않는다. 원본 끝판은 새 절단면으로 옮기고,
                            // 그 끝판의 나머지 방향 UV는 같은 밀도로 자른다.
                            Vector3 cap = new Vector3(face.x < -0.5f ? native.x - tile.x : 0f,
                                face.y < -0.5f ? native.y - tile.y : 0f, face.z < -0.5f ? native.z - tile.z : 0f);
                            polygon.Clear();
                            for (int k = 0; k < 3; k++)
                            {
                                int index = indices[i + k];
                                polygon.Add(new Vertex
                                {
                                    Position = vertices[index] - origin + cap,
                                    Normal = normals.Length == vertices.Length ? normals[index] : face,
                                    Tangent = tangents.Length == vertices.Length ? tangents[index] : new Vector4(1f, 0f, 0f, 1f),
                                    Uv = uv.Length == vertices.Length ? uv[index] : Vector2.zero,
                                    Uv2 = uv2.Length == vertices.Length ? uv2[index] : Vector2.zero
                                });
                            }
                            Clip(polygon, clipped, 0, -tile.x);
                            Clip(polygon, clipped, 1, -tile.y);
                            Clip(polygon, clipped, 2, -tile.z);
                            if (polygon.Count < 3) continue;
                            int first = positions.Count;
                            foreach (Vertex v in polygon)
                            {
                                positions.Add(v.Position + offset + targetOrigin); outputNormals.Add(v.Normal);
                                outputTangents.Add(v.Tangent); outputUv.Add(v.Uv); outputUv2.Add(v.Uv2);
                            }
                            for (int k = 1; k + 1 < polygon.Count; k++)
                            {
                                triangles[sub].Add(first); triangles[sub].Add(first + k); triangles[sub].Add(first + k + 1);
                            }
                        }
                    }
                }
            var mesh = new Mesh { name = source.name + " Tiled Fit" };
            if (positions.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(positions); mesh.SetNormals(outputNormals); mesh.SetTangents(outputTangents);
            mesh.SetUVs(0, outputUv);
            if (uv2.Length == vertices.Length) mesh.SetUVs(1, outputUv2);
            mesh.subMeshCount = source.subMeshCount;
            for (int sub = 0; sub < triangles.Length; sub++) mesh.SetTriangles(triangles[sub], sub);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Clip(List<Vertex> polygon, List<Vertex> output, int axis, float edge)
        {
            if (polygon.Count == 0) return;
            output.Clear();
            Vertex previous = polygon[polygon.Count - 1];
            float a = previous.Position[axis] - edge;
            bool previousInside = a >= 0f;
            foreach (Vertex current in polygon)
            {
                float b = current.Position[axis] - edge;
                bool inside = b >= 0f;
                if (inside != previousInside) output.Add(Vertex.Lerp(previous, current, a / (a - b)));
                if (inside) output.Add(current);
                previous = current; a = b; previousInside = inside;
            }
            polygon.Clear(); polygon.AddRange(output);
        }
    }
}
