using UnityEngine;

namespace ProjectNeo.Walls
{
    /// <summary>
    /// 성 킷 규칙이 같이 쓰는 기본 조각 자리(나무 바닥 사각형, 길찾기 연결, 판·경사 충돌, 반 층 계단, 계단 기둥).
    /// <see cref="CastleKitRules"/>에서 나눴다(TOOL-split-combat-siege-files). 모듈 크기는 <see cref="CastleKitRules.Module"/>를 따른다.
    /// </summary>
    internal static class CastleKitShapes
    {
        // 계단 모델 로컬 (x, z)의 기둥 아래에 floor → top 높이의 나무 기둥(기준점 바닥 가운데).
        internal static void AddPost(CastleKitSettings settings, Vector2Int cell, CastleKitPlacement stairs, Vector2 post, float floor, float top,
            System.Collections.Generic.List<CastleKitPlacement> result)
        {
            // 폭을 맞춘 계단 옆 부재는 늘리는 대신 옮긴다. 연장 기둥도 그 부재 아래에 둔다(SIEGE-46).
            float side = post.y * stairs.ScaleY;
            if (post.y < -settings.StairWidth * 0.5f) side -= settings.StairWidth * (stairs.StretchZ - stairs.ScaleY);
            Vector3 local = new Vector3(post.x * stairs.StretchX, 0f, side);
            Vector3 point = stairs.Position + Quaternion.Euler(0f, stairs.Yaw, 0f) * local;
            point.y = floor;
            // 계단 모델 기둥과 같은 굵기로(계단을 줄인 만큼 가로·세로로 줄인다).
            result.Add(new CastleKitPlacement(CastleKitPiece.RoomPost, cell, point, stairs.Yaw, false,
                (top - floor) / settings.RoomPostHeight, stairs.StretchX * settings.RoomPostThickness, stairs.StretchZ * settings.RoomPostThickness));
        }

        // 나무 바닥(Floor_Wood_01: 기준점 +x·+z 모서리에서 −x·−z로 한 모듈)을 사각형에 맞춰 늘린다.
        internal static CastleKitPlacement FloorArea(Vector2Int cell, Rect area, float y) =>
            new CastleKitPlacement(CastleKitPiece.Floor, cell, new Vector3(area.xMax, y, area.yMax), 0f,
                stretchX: area.width / CastleKitRules.Module, stretchZ: area.height / CastleKitRules.Module);

        // a ↔ b 양방향 길찾기 연결(평평한 곳을 가로지른다). 폭은 a → b와 직각 방향이다.
        internal static CastleKitPlacement Link(Vector2Int cell, Vector3 a, Vector3 b, float width)
        {
            Vector3 flat = b - a;
            flat.y = 0f;
            float length = flat.magnitude;
            Vector3 along = flat / Mathf.Max(1e-4f, length);
            float yaw = Mathf.Atan2(-along.z, along.x) * Mathf.Rad2Deg;
            return new CastleKitPlacement(CastleKitPiece.RoomLink, cell, (a + b) * 0.5f, yaw, stretchX: length, stretchZ: width);
        }

        // 윗면이 top 높이인 판 충돌.
        internal static CastleKitPlacement Slab(Vector2Int cell, Rect area, float top, float thickness) =>
            new CastleKitPlacement(CastleKitPiece.RoomCollider, cell, new Vector3(area.center.x, top - thickness * 0.5f, area.center.y), 0f,
                scaleY: thickness, stretchX: area.width, stretchZ: area.height);

        // 디딤면 가운데 선(bottom → top) 아래에 붙인 경사 판 충돌. 로컬 +x가 오르는 쪽, 로컬 z축으로 기울인다.
        internal static CastleKitPlacement Ramp(Vector2Int cell, Vector3 bottom, Vector3 top, float width, float thickness)
        {
            Vector3 flat = top - bottom;
            float rise = flat.y;
            flat.y = 0f;
            float run = flat.magnitude;
            Vector3 along = flat / Mathf.Max(1e-4f, run);
            float yaw = Mathf.Atan2(-along.z, along.x) * Mathf.Rad2Deg;
            float tilt = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            Vector3 normal = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, tilt) * Vector3.up;
            Vector3 center = (bottom + top) * 0.5f - normal * (thickness * 0.5f);
            return new CastleKitPlacement(CastleKitPiece.RoomCollider, cell, center, yaw, false, thickness,
                Mathf.Sqrt(run * run + rise * rise), width, tilt);
        }

        // 반 층 계단 외형(Stairs_Wood_Straight_01: 기준점은 높은 끝·낮은 높이, 로컬 +x로 한 모듈 내려가고 한 모듈 오르며, 로컬 −z로 폭).
        internal static CastleKitPlacement RoomStairs(CastleKitSettings settings, Vector2Int cell, Vector3 bottom, Vector3 top, float width)
        {
            Vector3 down = bottom - top;
            down.y = 0f;
            float run = down.magnitude;
            down /= Mathf.Max(1e-4f, run);
            float yaw = Mathf.Atan2(-down.z, down.x) * Mathf.Rad2Deg;
            Vector3 side = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 pivot = new Vector3(top.x, bottom.y, top.z) + side * (width * 0.5f);
            float module = CastleKitRules.Module;
            return new CastleKitPlacement(CastleKitPiece.RoomStairs, cell, pivot, yaw, false, (top.y - bottom.y) / module,
                run / module, width / settings.StairWidth);
        }
    }
}
