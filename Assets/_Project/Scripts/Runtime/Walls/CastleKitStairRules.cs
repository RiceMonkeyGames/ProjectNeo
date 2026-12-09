using System.Collections.Generic;
using UnityEngine;
using static ProjectNeo.Walls.CastleKitRules;
using static ProjectNeo.Walls.CastleKitShapes;

namespace ProjectNeo.Walls
{
    /// <summary>
    /// 성 킷 계단 규칙: 한 층 높은 이웃으로 오르는 통로 계단(직선·골짜기·꺾임), 3층 성벽 칸의 계단 방(SIEGE-27), 계단 조각 자리.
    /// <see cref="CastleKitRules"/>에서 나눴다(TOOL-split-combat-siege-files).
    /// </summary>
    internal static class CastleKitStairRules
    {
        static readonly List<Rect> areas = new List<Rect>();

        /// <summary>
        /// 그 칸 맨 위에서 한 층 높은 이웃(성벽류)으로 오르는 계단. 칸마다 한 번 정한다(사용자 결정 2026-11-22, 방식 A).
        /// <list type="bullet">
        /// <item>골짜기(앞뒤가 모두 한 층 높음): 직선 계단 둘을 통로 폭 양쪽 절반에 나란히, 서로 반대 방향으로 놓아 V자로 만나지 않게 한다.</item>
        /// <item>모서리(뒤쪽은 끊기고 옆 한쪽만 같은 높이로 이어짐): 층참에서 꺾이는 계단을 놓아 들어오는 통로 쪽에서 오르기 시작한다.</item>
        /// <item>높은 줄과 낮은 줄이 나란히 붙은 구간의 가운데 칸(양옆이 같은 높이, 뒤쪽 끊김)에는 놓지 않는다(구간 양 끝에만).</item>
        /// <item>그 밖(직선 통로 끝 등)은 통로 가운데에 직선 계단.</item>
        /// </list>
        /// </summary>
        internal static void AddStairs(BuildLayout layout, BuildGridDefinition grid, ICollection<Vector2Int> outside, ICollection<int> unfinished,
            CastleKitSettings settings, Vector2Int cell, float size, List<CastleKitPlacement> result)
        {
            float low = TopOf(layout, unfinished, cell, out _);
            if (low < 0f) return;
            for (int face = 0; face < 4; face++)
            {
                Vector2Int direction = BattlementRules.Directions[face];
                if (!Higher(layout, unfinished, cell + direction, low)) continue;
                int sideFace = (face + 1) % 4;
                Vector2Int across = BattlementRules.Directions[sideFace];
                if (Higher(layout, unfinished, cell - direction, low))
                {
                    // 골짜기: 같은 옆쪽(+) 거리만큼 비키면 두 계단의 옆 방향이 반대라 서로 다른 절반에 놓인다.
                    float lateral = size * 0.25f;
                    result.Add(Stair(settings, cell, face, size, low, lateral));
                    result.Add(Stair(settings, cell, (face + 2) % 4, size, low, lateral));
                    return;
                }
                bool behind = Same(layout, unfinished, cell - direction, low);
                bool sideA = Same(layout, unfinished, cell + across, low), sideB = Same(layout, unfinished, cell - across, low);
                if (sideA && sideB && !behind) continue;
                if (!behind && sideA != sideB)
                {
                    result.Add(CornerStair(cell, face, sideA ? sideFace : (face + 3) % 4, size, low));
                    return;
                }
                // 같은 높이 통로는 없고 옆 한쪽에서 계단 방 문으로만 들어오는 모서리(2층-1층 모서리-3층, 사용자 보고 2026-11-23):
                // 꺾임 계단을 문 쪽에서 시작하게 두되, 문이 면 가운데라 계단 끝이 아닌 옆으로 올라타도록 옆판 없는 경사 충돌과 길찾기 연결을 둔다.
                bool doorA = DoorInto(layout, cell, cell + across, low), doorB = DoorInto(layout, cell, cell - across, low);
                if (!behind && !sideA && !sideB && doorA != doorB)
                {
                    AddSideEntryCornerStair(settings, cell, face, doorA ? sideFace : (face + 3) % 4, size, low, result);
                    return;
                }
                result.Add(Stair(settings, cell, face, size, low, 0f));
                return;
            }
        }

        // 꺾임 계단 모델(Stairs_Wood_Corner_01, 모듈 기준 로컬 좌표): 아래 계단은 x 4.08(바닥) → 1.8(반 층), z 0 ~ −1.9 띠,
        // 층참은 x 0 ~ 1.8 · z 0 ~ −1.9, 위 계단은 x 0 ~ 1.8 띠를 z −1.9(반 층) → −5(한 층).
        const float CornerLowerStart = 4.08f, CornerLowerEnd = 1.8f, CornerBand = 1.9f, CornerTopEnd = 5f;

        /// <summary>
        /// 옆으로 올라타는 꺾임 계단: 외형은 같은 모델(충돌체 없음), 충돌은 옆판 없는 경사 판 둘과 층참 판(<see cref="CastleKitPiece.RoomCollider"/>),
        /// 문 앞 바닥에서 아래 계단 시작부로 길찾기 연결 하나.
        /// </summary>
        static void AddSideEntryCornerStair(CastleKitSettings settings, Vector2Int cell, int face, int armFace, float size, float low,
            List<CastleKitPlacement> result)
        {
            CastleKitPlacement visual = CornerStair(cell, face, armFace, size, low);
            result.Add(new CastleKitPlacement(CastleKitPiece.CornerStairsOpen, cell, visual.Position, visual.Yaw, visual.MirrorZ));
            float s = settings.CornerStairStretch;
            Quaternion turn = Quaternion.Euler(0f, visual.Yaw, 0f);
            Vector3 Local(float x, float y, float z) => visual.Position + turn * new Vector3(x * s, y, (visual.MirrorZ ? -z : z) * s);
            float half = 2.5f, ramp = settings.RoomRampThickness;
            float midBand = -CornerBand * 0.5f;
            result.Add(Ramp(cell, Local(CornerLowerStart, 0f, midBand), Local(CornerLowerEnd, half, midBand), CornerBand * s, ramp));
            // 모델 위 끝은 늘린 만큼 높은 칸 위로 약 0.6m 걸치지만, 경사 판은 칸 경계에서 높은 칸 윗면 높이가 되게 한다(높은 칸 옆면에 걸리지 않게).
            float edge = CornerTopEnd / settings.CornerStairStretch;
            result.Add(Ramp(cell, Local(CornerLowerEnd * 0.5f, half, -CornerBand), Local(CornerLowerEnd * 0.5f, CornerTopEnd, -edge),
                CornerLowerEnd * s, ramp));
            Vector3 a = Local(0f, half, 0f), b = Local(CornerLowerEnd, half, -CornerBand);
            result.Add(Slab(cell, Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)),
                low + half, settings.RoomSlabThickness));
            // 문 앞 바닥(아래 계단 띠 바깥)에서 아래 계단 시작부 위로.
            const float boardX = 3.6f;
            float boardY = half * (CornerLowerStart - boardX) / (CornerLowerStart - CornerLowerEnd);
            result.Add(Link(cell, Local(boardX, 0f, -CornerBand - 1f), Local(boardX, boardY, midBand), 0f));
        }

        // next가 이 칸을 향해 height 높이에 문이 난 계단 방인지.
        static bool DoorInto(BuildLayout layout, Vector2Int cell, Vector2Int next, float height)
        {
            if (!RoomCells.TryGetValue(next, out StairRoom room)) return false;
            Vector2Int back = cell - next;
            for (int face = 0; face < 4; face++)
            {
                if (BattlementRules.Directions[face] != back) continue;
                for (int level = room.BaseLevel; level <= room.TopLevel; level++)
                {
                    BuildPlacement storey = layout.At(next, level);
                    if (storey != null && Mathf.Abs(storey.Elevation - height) <= HeightTolerance) return room.HasDoor(level, face);
                }
            }
            return false;
        }

        static bool Same(BuildLayout layout, ICollection<int> unfinished, Vector2Int cell, float height) =>
            Mathf.Abs(TopOf(layout, unfinished, cell, out _) - height) <= HeightTolerance;

        // 그 칸 맨 위가 성벽류이고 정확히 한 층 높은지. 망루는 안쪽 계단·문으로 오르므로 통로에 계단을 두지 않는다.
        // 3층 이상 성벽 칸으로도 바깥 계단을 두지 않는다(계단 방이 맡는다). 바깥 계단은 1층↔2층만이다(SIEGE-27).
        static bool Higher(BuildLayout layout, ICollection<int> unfinished, Vector2Int cell, float low)
        {
            float high = TopOf(layout, unfinished, cell, out BuildPlacement upper);
            return high >= 0f && upper.Definition.Kind != BuildPieceKind.Tower && !StairRoomRules.IsTallWall(layout, unfinished, cell)
                && Mathf.Abs(high - low - upper.Definition.Height) <= HeightTolerance;
        }

        /// <summary>
        /// 3층 성벽 칸의 계단 방(SIEGE-27). 방 층마다 같은 꺾인 계단(<see cref="StairWell"/>)을 쌓는다:
        /// 반 층 계단 둘(외형)과 경사 충돌, 층참(바닥 조각 + 판), 천장(위층 바닥·지붕 통로)은 둘째 계단 위를 뚫은 바닥 조각 + 판.
        /// 맨 아래 방 층 바닥은 그 아래 꽉 찬 층의 윗면이라 바닥 조각만 둔다. 벽·문은 <see cref="CastleKitRules"/>의 AddPanels가 둔다.
        /// </summary>
        internal static void AddRoom(BuildLayout layout, CastleKitSettings settings, Vector2Int cell, StairRoom room, float size,
            List<CastleKitPlacement> result)
        {
            float slab = settings.RoomSlabThickness, ramp = settings.RoomRampThickness;
            for (int level = room.BaseLevel; level <= room.TopLevel; level++)
            {
                BuildPlacement storey = layout.At(cell, level);
                float floor = storey.Elevation, height = storey.Definition.Height;
                StairWell well = StairWell.Create(cell, size, floor, height, room.FootFace, room.FirstFlightFace,
                    settings.RoomWallInset, settings.RoomLandingDepth, settings.RoomHoleOverhang, settings.RoomFlightWidth);
                if (level == room.BaseLevel) FloorCell(cell, size, floor, result);
                result.Add(RoomStairs(settings, cell, well.FirstBottom, well.FirstTop, well.FlightWidth));
                CastleKitPlacement second = RoomStairs(settings, cell, well.SecondBottom, well.SecondTop, well.FlightWidth);
                result.Add(second);
                // 둘째 계단 모델의 기둥은 층참 높이까지만 내려온다. 바닥까지 나무 기둥으로 잇는다(사용자 보고 2026-11-23, 공중에 뜬 기둥).
                AddPost(settings, cell, second, settings.StairPostNear, floor, well.LandingHeight, result);
                AddPost(settings, cell, second, settings.StairPostFar, floor, well.LandingHeight, result);
                // 계단 방만 원본 디딤판의 윗선을 따른다. 잔해 경사·기존 진입 계단 충돌은 별도 규칙이다.
                Vector3 tread = Vector3.up * (settings.RoomStairTreadRise * height * 0.5f / settings.ModuleSize);
                AddLiftedRamp(cell, well.FirstBottom, well.FirstTop, well.FlightWidth, ramp, tread, result);
                AddLiftedRamp(cell, well.SecondBottom, well.SecondTop, well.FlightWidth, ramp, tread, result);
                result.Add(FloorArea(cell, well.Landing, well.LandingHeight));
                result.Add(Slab(cell, well.Landing, well.LandingHeight, slab));
                // 꺾이는 곳은 벽과 계단 사이 낭떠러지에 끼어 길찾기 메시가 끊길 수 있어 연결로 잇는다(맨 아래 방 층 발치는 바닥이 꽉 차 있다).
                result.Add(Link(cell, well.LandingFirst, well.LandingSecond, 0f));
                if (level > room.BaseLevel) result.Add(Link(cell, well.FootFirst, well.FootSecond, 0f));
                areas.Clear();
                well.CeilingAreas(areas);
                foreach (Rect area in areas)
                {
                    result.Add(FloorArea(cell, area, well.Ceiling));
                    result.Add(Slab(cell, area, well.Ceiling, slab));
                }
            }
        }

        // 디딤판 높이만큼 올린 경사는 끝에서 층참 높이로 내려와 닿는다(BUG-room-stair-headroom).
        // 끝까지 올려 두면 지붕 아래 맨 윗 방 층참 앞의 머리 위 공간이 줄어 길찾기 메시가 끊긴다.
        const float RampLiftEnd = 0.95f;

        static void AddLiftedRamp(Vector2Int cell, Vector3 bottom, Vector3 top, float width, float thickness, Vector3 lift,
            List<CastleKitPlacement> result)
        {
            Vector3 bend = Vector3.Lerp(bottom, top, RampLiftEnd) + lift;
            result.Add(Ramp(cell, bottom + lift, bend, width, thickness));
            result.Add(Ramp(cell, bend, top, width, thickness));
        }

        // 계단 모델(Stairs_Wood_Straight_01)은 기준점이 꼭대기이고 로컬 +x로 내려가며(한 칸 길이) 로컬 −z로 폭이 펼쳐진다.
        // 그래서 기준점을 높은 이웃과 맞닿은 칸 끝에 두고 로컬 +x가 높은 이웃의 반대쪽을 보게 한다.
        // 기본은 통로 폭 가운데(사용자 요청 2026-11-22), <paramref name="lateral"/>만큼 계단 옆 방향(로컬 +z 쪽)으로 비킨다.
        internal static CastleKitPlacement Stair(CastleKitSettings settings, Vector2Int cell, int face, float size, float y, float lateral, float back = 0f)
        {
            Vector2Int direction = BattlementRules.Directions[face];
            float yaw = FaceYaw(face) + 90f;
            Vector3 side = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            // 계단은 모듈 크기(한 층을 45°로 한 모듈 길이)라, 칸이 더 넓으면 발치 앞에 바닥이 남는다(SIEGE-35).
            float width = settings.StairWidth;
            var center = new Vector3((cell.x + 0.5f) * size, y, (cell.y + 0.5f) * size);
            // back: 꼭대기를 칸 끝에서 안쪽으로 띄우는 거리(망루 안 계단, 벽에 막히지 않고 바닥 높이까지 오르게).
            Vector3 pivot = center + new Vector3(direction.x, 0f, direction.y) * (size * 0.5f - back) + side * (width * 0.5f + lateral);
            return new CastleKitPlacement(CastleKitPiece.WallStairs, cell, pivot, yaw);
        }

        /// <summary>
        /// 모서리 칸의 꺾임 계단(Stairs_Wood_Corner_01). 모델(모듈 기준): 기준점은 칸 한 모서리, 아래 계단은 로컬 +x 끝(x≈4)에서
        /// 시작해 −x로 오르고(z 0~−1.9 띠), x 0~1.8의 2.5m 층참에서 꺾여 위 계단이 −z로 올라 z=−5 끝에서 5m에 닿는다.
        /// 그래서 로컬 +x를 들어오는 통로 쪽(<paramref name="armFace"/>), 로컬 −z를 높은 이웃 쪽(<paramref name="face"/>)으로 돌린다.
        /// 회전만으로 두 축을 맞출 수 없으면 로컬 z를 뒤집는다. 기준점은 통로 반대쪽·높은 이웃 반대쪽 모서리(바깥 모서리)다.
        /// </summary>
        static CastleKitPlacement CornerStair(Vector2Int cell, int face, int armFace, float size, float y)
        {
            Vector2Int d = BattlementRules.Directions[face], a = BattlementRules.Directions[armFace];
            var arm = new Vector3(a.x, 0f, a.y);
            var up = new Vector3(d.x, 0f, d.y);
            float yaw = Mathf.Atan2(-arm.z, arm.x) * Mathf.Rad2Deg;
            Vector3 localZ = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            bool mirror = Vector3.Dot(localZ, up) > 0f;
            float half = size * 0.5f;
            var center = new Vector3((cell.x + 0.5f) * size, y, (cell.y + 0.5f) * size);
            // 위 계단 끝이 높은 이웃 칸 끝에 닿도록 기준점을 높은 쪽 칸 끝에서 한 모듈 뒤에 둔다(칸이 모듈과 같으면 바깥 모서리).
            // 칸이 더 넓으면 바깥쪽 뒤와 들어오는 통로 쪽(아래 계단 발치 앞)에 바닥이 남는다(SIEGE-35).
            return new CastleKitPlacement(CastleKitPiece.CornerStairs, cell, center - arm * half + up * (half - Module), yaw, mirror);
        }
    }
}
