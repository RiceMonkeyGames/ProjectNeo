using System.Collections.Generic;
using UnityEngine;

namespace ProjectNeo.Walls
{
    /// <summary>계단 방 폭을 맞출 때 옆 부재는 옮기고 디딤판만 원본 밀도로 잘라 잇는다.</summary>
    public static class CastleKitStairMesh
    {
        public static Mesh Create(Mesh source, float nativeWidth, float width)
        {
            if (source == null || width <= 0f || nativeWidth <= 0f) return null;
            Vector3[] vertices = source.vertices;
            int[] parent = new int[vertices.Length];
            int Root(int i)
            {
                while (parent[i] != i) { parent[i] = parent[parent[i]]; i = parent[i]; }
                return i;
            }
            var positions = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < parent.Length; i++)
            {
                parent[i] = i;
                Vector3Int key = Vector3Int.RoundToInt(vertices[i] * 10000f);
                if (positions.TryGetValue(key, out int other)) parent[Root(i)] = Root(other);
                else positions.Add(key, i);
            }
            var sourceTriangles = new int[source.subMeshCount][];
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                int[] triangles = sourceTriangles[sub] = source.GetTriangles(sub);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    parent[Root(triangles[i + 1])] = Root(triangles[i]);
                    parent[Root(triangles[i + 2])] = Root(triangles[i]);
                }
            }
            var groups = new Dictionary<int, List<int>>();
            for (int i = 0; i < vertices.Length; i++)
            {
                int root = Root(i);
                if (!groups.TryGetValue(root, out List<int> group)) groups.Add(root, group = new List<int>());
                group.Add(i);
            }
            var meshes = new List<Mesh>();
            var offsets = new List<Vector3>();
            var temporary = new List<Mesh>();
            Vector3[] normals = source.normals;
            Vector4[] tangents = source.tangents;
            Vector2[] uv = source.uv, uv2 = source.uv2;
            float extra = width - nativeWidth;
            try
            {
                foreach (List<int> group in groups.Values)
                {
                    var remap = new Dictionary<int, int>();
                    var points = new Vector3[group.Count];
                    var n = new Vector3[group.Count];
                    var t = new Vector4[group.Count];
                    var u = new Vector2[group.Count];
                    var u2 = new Vector2[group.Count];
                    for (int i = 0; i < group.Count; i++)
                    {
                        int index = group[i]; remap.Add(index, i); points[i] = vertices[index];
                        if (normals.Length == vertices.Length) n[i] = normals[index];
                        if (tangents.Length == vertices.Length) t[i] = tangents[index];
                        if (uv.Length == vertices.Length) u[i] = uv[index];
                        if (uv2.Length == vertices.Length) u2[i] = uv2[index];
                    }
                    var part = new Mesh { name = source.name + " Part" };
                    temporary.Add(part);
                    part.vertices = points; part.normals = n; part.tangents = t; part.uv = u;
                    if (uv2.Length == vertices.Length) part.uv2 = u2;
                    part.subMeshCount = source.subMeshCount;
                    for (int sub = 0; sub < source.subMeshCount; sub++)
                    {
                        var indices = new List<int>();
                        int[] triangles = sourceTriangles[sub];
                        for (int i = 0; i < triangles.Length; i += 3)
                        {
                            if (!remap.ContainsKey(triangles[i])) continue;
                            indices.Add(remap[triangles[i]]); indices.Add(remap[triangles[i + 1]]); indices.Add(remap[triangles[i + 2]]);
                        }
                        part.SetTriangles(indices, sub);
                    }
                    part.RecalculateBounds();
                    Vector3 offset = Vector3.zero;
                    Mesh fitted = part;
                    if (part.bounds.size.z > nativeWidth * 0.5f)
                    {
                        float fit = (part.bounds.size.z + extra) / part.bounds.size.z;
                        fitted = CastleKitTiledMesh.Create(part, new Vector3(1f, 1f, fit));
                        temporary.Add(fitted);
                        offset.z = part.bounds.max.z * (1f - fit);
                    }
                    else if (part.bounds.center.z < -nativeWidth * 0.5f) offset.z = -extra;
                    meshes.Add(fitted); offsets.Add(offset);
                }
                var submeshes = new CombineInstance[source.subMeshCount];
                for (int sub = 0; sub < source.subMeshCount; sub++)
                {
                    var combine = new CombineInstance[meshes.Count];
                    for (int i = 0; i < combine.Length; i++)
                        combine[i] = new CombineInstance { mesh = meshes[i], subMeshIndex = sub, transform = Matrix4x4.Translate(offsets[i]) };
                    var mesh = new Mesh(); temporary.Add(mesh);
                    mesh.CombineMeshes(combine, true, true);
                    submeshes[sub] = new CombineInstance { mesh = mesh, transform = Matrix4x4.identity };
                }
                var result = new Mesh { name = source.name + " Native Width Fit" };
                result.CombineMeshes(submeshes, false, false);
                result.RecalculateBounds();
                return result;
            }
            finally { foreach (Mesh mesh in temporary) if (mesh != null) Object.DestroyImmediate(mesh); }
        }
    }
}
