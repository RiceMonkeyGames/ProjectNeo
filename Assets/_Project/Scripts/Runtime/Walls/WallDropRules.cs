using System.Collections.Generic;
using UnityEngine;

namespace ProjectNeo.Walls
{
    /// <summary>성벽 통로에서 성 안쪽 땅으로 뛰어내릴 수 있는 칸 가장자리 하나(SIEGE-44).</summary>
    public readonly struct WallDropEdge
    {
        public readonly Vector2Int Cell;
        /// <summary>뛰어내리는 면(0 북, 1 동, 2 남, 3 서).</summary>
        public readonly int Face;
        /// <summary>통로 높이(성 좌표 m).</summary>
        public readonly float Top;

        public WallDropEdge(Vector2Int cell, int face, float top) { Cell = cell; Face = face; Top = top; }
    }

    /// <summary>
    /// 성벽 위 아군이 내려갈 계단이 없을 때 뛰어내릴 가장자리(SIEGE-44, 사용자 결정 2026-11-30). 씬을 알지 않는다.
    /// 다 지은 성벽·보루·성문 맨 위가 땅에서 <see cref="MinHeight"/> 이상인 칸의 면 가운데, 그 앞이 성 안쪽 빈 땅인 면만 고른다:
    /// 격자 안이면 아무것도 없고 성 바깥(<paramref name="outside"/>)이 아닌 칸, 격자 밖이면 성이 격자 남쪽 끝 뒤에 있는 격자(분지 성벽)의 남쪽 면.
    /// 망루 지붕은 뛰어내리는 곳으로 쓰지 않는다.
    /// </summary>
    public static class WallDropRules
    {
        public const float MinHeight = 1f;
        const int South = 2;

        public static void Collect(BuildLayout layout, BuildGridDefinition grid, ICollection<Vector2Int> outside, ICollection<int> unfinished,
            List<WallDropEdge> result)
        {
            result.Clear();
            if (layout == null || grid == null) return;
            var seen = new HashSet<Vector2Int>();
            foreach (BuildPlacement placement in layout.Placements)
                for (int x = 0; x < placement.Size.x; x++)
                    for (int z = 0; z < placement.Size.y; z++)
                    {
                        Vector2Int cell = placement.Cell + new Vector2Int(x, z);
                        if (!seen.Add(cell)) continue;
                        BuildPlacement top = layout.Top(cell);
                        if (top == null || (unfinished != null && unfinished.Contains(top.Id))) continue;
                        BuildPieceKind kind = top.Definition.Kind;
                        if (kind != BuildPieceKind.Wall && kind != BuildPieceKind.Bastion && kind != BuildPieceKind.Gate) continue;
                        float height = top.Elevation + top.Definition.Height;
                        if (height < MinHeight) continue;
                        for (int face = 0; face < 4; face++)
                            if (IsInsideGround(layout, grid, outside, cell + BattlementRules.Directions[face], face))
                                result.Add(new WallDropEdge(cell, face, height));
                    }
        }

        static bool IsInsideGround(BuildLayout layout, BuildGridDefinition grid, ICollection<Vector2Int> outside, Vector2Int next, int face)
        {
            bool inGrid = next.x >= 0 && next.y >= 0 && next.x < grid.Width && next.y < grid.Depth;
            if (!inGrid) return grid.CastleBehindSouthEdge && face == South && next.y < 0;
            return layout.ColumnHeight(next) == 0 && (outside == null || !outside.Contains(next));
        }
    }
}
