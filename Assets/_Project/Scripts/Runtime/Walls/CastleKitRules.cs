using System.Collections.Generic;
using UnityEngine;
using static ProjectNeo.Walls.CastleKitRuinRules;
using static ProjectNeo.Walls.CastleKitShapes;
using static ProjectNeo.Walls.CastleKitStairRules;

namespace ProjectNeo.Walls
{
    /// <summary>
    /// 성 킷 조립 규칙(SIEGE-14 시험). 씬을 알지 않는다. PolygonFantasyKingdom 데모 성벽의 짜임을 따른다:
    /// 성벽·보루 칸 한 층마다, 같은 층에 이어진 조각이 없는 면에 벽판(바깥 면은 격자 간격마다 장식 벽판), 벽판 이음새(칸 모서리)마다 돌기둥,
    /// 맨 위에 나무 통로 바닥, 성가퀴 면(<see cref="BattlementRules.Faces"/>)에 흉벽과 모서리 기둥 머리,
    /// 성문 칸에 바깥 틀(문 포함)과 안쪽 틀, 맨 위 높이가 한 층 다른 이웃 사이에 계단.
    /// 무너진 칸(<c>breaches</c>: 칸 → 무너진 가장 낮은 층)의 이웃은 온전하게 두고, 무너진 칸 안에 V자 잔해를 놓는다.
    /// 무너진 보루·망루 칸(<c>rubble</c>: 칸 → 무너지기 전 윗면 높이)에는 돌무더기와 낮은 밑동을 두고, 맞붙은 성벽 면에 찢긴 흔적을
    /// 그 칸 조각으로 기대어 둔다(성벽 칸의 벽판·체력은 그대로, SIEGE-30).
    /// 조각은 킷 모듈(<see cref="CastleKitSettings.ModuleSize"/>, 5m) 크기 그대로 놓고, 층 높이는 모듈과 같다고 본다.
    /// 칸이 모듈보다 넓으면(SIEGE-35 7.5m 시험) 면을 덮는 조각을 <see cref="CastleKitLook"/>에 따라 면 방향으로만 늘리거나 반 모듈 조각으로 짠다.
    /// </summary>
    public static class CastleKitRules
    {
        // 이음새 기둥 하나를 여러 칸이 공유하므로 이음새(면 위 점, 층)로 한 번만 놓는다. 값: (주인 칸, 자리).
        static readonly Dictionary<Vector3Int, (Vector2Int owner, Vector3 point)> pillars = new Dictionary<Vector3Int, (Vector2Int, Vector3)>();
        static readonly Dictionary<Vector3Int, (Vector2Int owner, Vector3 point)> caps = new Dictionary<Vector3Int, (Vector2Int, Vector3)>();
        static float module = 5f;
        static CastleKitLook look;
        static System.Func<Vector2Int, int, bool> crenellated;
        static readonly HashSet<Vector2Int> columns = new HashSet<Vector2Int>();
        static readonly Dictionary<Vector2Int, StairRoom> roomCells = new Dictionary<Vector2Int, StairRoom>();
        internal const float HeightTolerance = 0.01f;

        /// <summary>킷 모듈 크기(m). 나눈 규칙(<see cref="CastleKitShapes"/> 등)이 같이 쓴다.</summary>
        internal static float Module => module;

        /// <summary>이번 <see cref="Collect"/>의 계단 방 칸.</summary>
        internal static IReadOnlyDictionary<Vector2Int, StairRoom> RoomCells => roomCells;

        /// <summary>킷 모듈 크기를 정한다. <see cref="Collect"/> 밖에서 조각 자리를 만드는 규칙(성벽 뒤 고정 계단, SIEGE-44)이 먼저 부른다.</summary>
        internal static void UseModule(CastleKitSettings settings) { if (settings != null) module = settings.ModuleSize; }

        /// <summary>면 <paramref name="face"/>(0 북, 1 동, 2 남, 3 서)가 바깥을 보도록 돌리는 각도(°).</summary>
        public static float FaceYaw(int face)
        {
            Vector2Int direction = BattlementRules.Directions[face];
            return Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
        }

        /// <summary>킷으로 꾸미는 성벽류(통로가 있는 조각)인지.</summary>
        public static bool IsWallLike(BuildPieceKind kind) =>
            kind == BuildPieceKind.Wall || kind == BuildPieceKind.Bastion || kind == BuildPieceKind.Gate || kind == BuildPieceKind.Tower;

        /// <param name="fallenTops">무너진 칸 → 무너지기 전 윗면 높이. 그 칸을 향한 계단 방 문을 트인 문으로 남긴다(SIEGE-27).</param>
        /// <param name="rooms">있으면 계단 방 칸(<see cref="StairRoomRules"/>)을 담아 준다(충돌 상자를 끄는 쪽이 쓴다).</param>
        /// <param name="kitLook">칸이 모듈보다 넓을 때 면을 덮는 방식(SIEGE-35).</param>
        /// <param name="crenellatedFace">칸·면(0 북, 1 동, 2 남, 3 서)이 성가퀴(Lv2)면 true. 그 면에는 <see cref="CastleKitPiece.Crenellation"/>을,
        /// 아니면(Lv1 난간·포구) <see cref="CastleKitPiece.Battlement"/>을 놓는다(SIEGE-20). 없으면 늘 <see cref="CastleKitPiece.Battlement"/>이다.</param>
        public static void Collect(BuildLayout layout, BuildGridDefinition grid, ICollection<Vector2Int> outside,
            ICollection<int> unfinished, IReadOnlyDictionary<Vector2Int, int> breaches, CastleKitSettings settings,
            List<CastleKitPlacement> result, IReadOnlyDictionary<Vector2Int, float> rubble = null,
            IReadOnlyDictionary<Vector2Int, float> fallenTops = null, IDictionary<Vector2Int, StairRoom> rooms = null,
            CastleKitLook kitLook = CastleKitLook.Stretch, System.Func<Vector2Int, int, bool> crenellatedFace = null,
            int closedSideCells = 0)
        {
            look = kitLook;
            crenellated = crenellatedFace;
            closedSides = Mathf.Max(0, closedSideCells);
            closedGrid = grid;
            if (settings != null) module = settings.ModuleSize;
            result.Clear();
            pillars.Clear();
            caps.Clear();
            columns.Clear();
            roomCells.Clear();
            rooms?.Clear();
            if (layout == null || grid == null || outside == null || settings == null) return;
            float size = grid.CellSize;
            StairRoomRules.Collect(layout, unfinished, fallenTops, roomCells);
            if (rooms != null) foreach (KeyValuePair<Vector2Int, StairRoom> entry in roomCells) rooms[entry.Key] = entry.Value;
            foreach (BuildPlacement placement in layout.Placements)
            {
                if (!IsWallLike(placement.Definition.Kind) || Unfinished(unfinished, placement)) continue;
                if (placement.Definition.Kind == BuildPieceKind.Tower)
                {
                    AddTower(layout, grid, outside, unfinished, breaches, settings, placement, size, result);
                    continue;
                }
                for (int x = 0; x < placement.Size.x; x++)
                    for (int z = 0; z < placement.Size.y; z++)
                    {
                        Vector2Int cell = placement.Cell + new Vector2Int(x, z);
                        columns.Add(cell);
                        if (placement.Definition.Kind == BuildPieceKind.Gate) AddGate(layout, placement, cell, size, result);
                        else AddPanels(layout, grid, outside, unfinished, breaches, settings, placement, cell, size, result);
                        if (layout.Top(cell) == placement) AddTop(layout, grid, outside, breaches, rubble, placement, cell, size, result);
                        else if (placement.Definition.Kind != BuildPieceKind.Gate && !roomCells.ContainsKey(cell)
                            && TopFinished(layout, unfinished, cell) == placement)
                            FloorCell(cell, size, placement.Elevation + placement.Definition.Height, result);
                    }
            }
            foreach (KeyValuePair<Vector2Int, StairRoom> entry in roomCells) AddRoom(layout, settings, entry.Key, entry.Value, size, result);
            foreach (Vector2Int cell in columns) AddStairs(layout, grid, outside, unfinished, settings, cell, size, result);
            if (breaches != null)
                foreach (KeyValuePair<Vector2Int, int> breach in breaches) AddBreach(layout, unfinished, settings, breach.Key, size, result);
            if (rubble != null)
                foreach (KeyValuePair<Vector2Int, float> entry in rubble)
                    AddRubble(layout, unfinished, settings, rubble, entry.Key, entry.Value, size, result);
            foreach (KeyValuePair<Vector3Int, (Vector2Int owner, Vector3 point)> entry in pillars)
                result.Add(new CastleKitPlacement(CastleKitPiece.Pillar, entry.Value.owner, entry.Value.point, 0f));
            foreach (KeyValuePair<Vector3Int, (Vector2Int owner, Vector3 point)> entry in caps)
                result.Add(new CastleKitPlacement(CastleKitPiece.BattlementCap, entry.Value.owner, entry.Value.point, 0f));
        }

        static int closedSides;
        static BuildGridDefinition closedGrid;

        // 격자 동·서 끝 칸이 막혀 있을 때(CastleKitDresser.closedSideCells) 그 칸이나 격자 밖을 향한 면인지. 그 면에는 꾸밈을 두지 않는다(SIEGE-40).
        static bool ClosedSide(Vector2Int next) =>
            closedSides > 0 && closedGrid != null && (next.x < closedSides || next.x >= closedGrid.Width - closedSides);

        // 면 하나의 흉벽 조각: 성가퀴(Lv2) 면이면 Battlements_03, 아니면(Lv1 난간·포구) Battlements_01(SIEGE-20).
        static CastleKitPiece TopPiece(Vector2Int cell, int face, bool half)
        {
            bool high = crenellated != null && crenellated(cell, face);
            if (high) return half ? CastleKitPiece.CrenellationHalf : CastleKitPiece.Crenellation;
            return half ? CastleKitPiece.BattlementHalf : CastleKitPiece.Battlement;
        }

        // 칸이 모듈보다 넓은지(면을 늘리거나 짜야 하는지).
        static bool Wide(float size) => size - module > HeightTolerance;

        static bool IsHalf(CastleKitPiece piece) => piece == CastleKitPiece.PanelHalf || piece == CastleKitPiece.BattlementHalf
            || piece == CastleKitPiece.CrenellationHalf
            || piece == CastleKitPiece.RoomPanelHalf || piece == CastleKitPiece.FloorHalf;

        /// <summary>
        /// 면 하나(<paramref name="face"/>의 양 끝)를 덮는 조각. 모델은 기준점에서 로컬 −x로 한 모듈 펼쳐진다.
        /// 칸이 모듈과 같거나 늘림(<see cref="CastleKitLook.Stretch"/>)이면 한 조각을 면 길이에 맞춰 늘린다.
        /// 짜맞춤이면 면의 작은 좌표 끝부터 모듈 한 장, 나머지를 <paramref name="half"/>(반 모듈 조각이면 그 길이 기준, 아니면 같은 조각을 줄여)로 채운다.
        /// <paramref name="half"/>가 없으면 모듈 한 장만 둔다(돋을새김 띠). <paramref name="centred"/>면 모듈을 면 가운데에 두고 양옆을 채운다(성문·문).
        /// <paramref name="joints"/>가 있으면 조각 사이 이음새(칸 모서리 제외)에 기둥을 둔다. <paramref name="facing"/>은 조각이 보는 면(기본 <paramref name="face"/>).
        /// </summary>
        static void FacePieces(CastleKitPiece piece, CastleKitPiece? half, Vector2Int cell, int face, float size, float y,
            List<CastleKitPlacement> result, bool centred = false, Dictionary<Vector3Int, (Vector2Int owner, Vector3 point)> joints = null,
            int level = 0, int facing = -1, Vector3 offset = default, bool keepModule = false)
        {
            if (facing < 0) facing = face;
            float yaw = FaceYaw(facing);
            FaceEnds(cell, face, size, out Vector3 start, out Vector3 end);
            // keepModule: 늘림에서도 늘리지 않고 짜맞춤처럼 둔다(성문 틀, 사용자 요청 2026-11-23).
            if (!Wide(size) || (look == CastleKitLook.Stretch && !keepModule))
            {
                result.Add(new CastleKitPlacement(piece, cell, Pivot(facing, start, end, y) + offset, yaw, stretchX: size / module));
                return;
            }
            Vector3 along = (end - start) / size;
            void Segment(CastleKitPiece kind, float from, float to, float modelLength)
            {
                if (to - from <= HeightTolerance) return;
                Vector3 pivot = Pivot(facing, start + along * from, start + along * to, y) + offset;
                result.Add(new CastleKitPlacement(kind, cell, pivot, yaw, stretchX: (to - from) / modelLength));
            }
            void Joint(float at)
            {
                if (joints == null) return;
                Vector3 point = start + along * at;
                Claim(joints, point, point, level, cell, y);
            }
            float Length(CastleKitPiece kind) => IsHalf(kind) ? module * 0.5f : module;
            if (centred)
            {
                float side = (size - module) * 0.5f;
                Segment(piece, side, side + module, module);
                if (half == null) return;
                Segment(half.Value, 0f, side, Length(half.Value));
                Segment(half.Value, side + module, size, Length(half.Value));
                Joint(side);
                Joint(side + module);
                return;
            }
            Segment(piece, 0f, module, module);
            if (half == null) return;
            Segment(half.Value, module, size, Length(half.Value));
            Joint(module);
        }

        /// <summary>
        /// 칸 하나를 덮는 나무 바닥(Floor_Wood_01: 기준점 +x·+z 모서리에서 −x·−z로 한 모듈) 윗면 <paramref name="y"/>.
        /// 늘림이면 한 장을 칸에 맞추고, 짜맞춤이면 +x·+z 모서리에 한 장, 남는 띠 둘과 모서리를 반 바닥(Floor_Wood_03)으로 채운다.
        /// </summary>
        internal static void FloorCell(Vector2Int cell, float size, float y, List<CastleKitPlacement> result)
        {
            float x1 = (cell.x + 1) * size, z1 = (cell.y + 1) * size;
            if (!Wide(size) || look == CastleKitLook.Stretch)
            {
                result.Add(new CastleKitPlacement(CastleKitPiece.Floor, cell, new Vector3(x1, y, z1), 0f,
                    stretchX: size / module, stretchZ: size / module));
                return;
            }
            float x0 = cell.x * size, z0 = cell.y * size, extra = size - module, s = extra / (module * 0.5f);
            result.Add(new CastleKitPlacement(CastleKitPiece.Floor, cell, new Vector3(x1, y, z1), 0f));
            // 서쪽 띠(x0 ~ x0+extra, z1−모듈 ~ z1): 반 바닥 그대로(로컬 −x가 서쪽).
            result.Add(new CastleKitPlacement(CastleKitPiece.FloorHalf, cell, new Vector3(x0 + extra, y, z1), 0f, stretchX: s));
            // 남쪽 띠(x1−모듈 ~ x1, z0 ~ z0+extra): 90° 돌리면 로컬 −x가 북쪽, 로컬 −z가 서쪽이다.
            result.Add(new CastleKitPlacement(CastleKitPiece.FloorHalf, cell, new Vector3(x1, y, z0), 90f, stretchX: s));
            // 남서 모서리(extra × extra).
            result.Add(new CastleKitPlacement(CastleKitPiece.FloorHalf, cell, new Vector3(x0 + extra, y, z0 + extra), 0f,
                stretchX: s, stretchZ: extra / module));
        }

        internal static bool Unfinished(ICollection<int> unfinished, BuildPlacement placement) =>
            unfinished != null && unfinished.Contains(placement.Id);

        static BuildPlacement TopFinished(BuildLayout layout, ICollection<int> unfinished, Vector2Int cell)
        {
            for (int level = layout.ColumnHeight(cell) - 1; level >= 0; level--)
            {
                BuildPlacement candidate = layout.At(cell, level);
                if (candidate != null && !Unfinished(unfinished, candidate)) return candidate;
            }
            return null;
        }

        /// <summary>
        /// 그 칸·층 쪽 면을 비워 둘지: 같은 층에 다 지은 조각(계단 제외)이 붙어 있거나, 그 칸이 그 층 이상에서 무너졌다.
        /// </summary>
        public static bool Covered(BuildLayout layout, ICollection<int> unfinished, IReadOnlyDictionary<Vector2Int, int> breaches,
            Vector2Int next, int level)
        {
            BuildPlacement neighbour = layout.At(next, level);
            if (neighbour != null && neighbour.Definition.Kind != BuildPieceKind.Stairs && !Unfinished(unfinished, neighbour)) return true;
            return breaches != null && breaches.TryGetValue(next, out int from) && level >= from;
        }

        static void AddPanels(BuildLayout layout, BuildGridDefinition grid, ICollection<Vector2Int> outside, ICollection<int> unfinished,
            IReadOnlyDictionary<Vector2Int, int> breaches, CastleKitSettings settings, BuildPlacement placement, Vector2Int cell,
            float size, List<CastleKitPlacement> result)
        {
            float y = placement.Elevation;
            // 계단 방 층(SIEGE-27)은 조각 상자 대신 킷 벽판이 벽 충돌을 맡는다: 같은 모양의 충돌체 벽판, 통로 쪽 문, 이웃과 맞붙은 면의 안벽.
            bool room = roomCells.TryGetValue(cell, out StairRoom stairRoom) && stairRoom.Contains(placement.Level);
            for (int face = 0; face < 4; face++)
            {
                Vector2Int next = cell + BattlementRules.Directions[face];
                if (ClosedSide(next)) continue;
                // 무너진 칸을 향한 면도 비운다. 그 칸에 놓이는 V자 잔해가 이 면을 덮고, 이 칸은 온전하게 남는다.
                if (Covered(layout, unfinished, breaches, next, placement.Level))
                {
                    // 맞붙은 면에는 안벽을 둔다. 이웃도 같은 층이 계단 방이면 앞선 칸만 둔다(같은 자리에 두 장 겹치지 않게).
                    if (room && layout.At(next, placement.Level) != null
                        && (!roomCells.TryGetValue(next, out StairRoom other) || !other.Contains(placement.Level) || Before(cell, next)))
                        FacePieces(CastleKitPiece.TowerPanel, CastleKitPiece.RoomPanelHalf, cell, face, size, y, result);
                    continue;
                }
                bool outer = BattlementRules.IsOutside(grid, outside, next);
                int along = face % 2 == 0 ? cell.x : cell.y;
                bool door = room && stairRoom.HasDoor(placement.Level, face);
                CastleKitPiece piece = outer && Mod(along, settings.AccentSpacingCells) == 0 ? CastleKitPiece.PanelAccent : CastleKitPiece.Panel;
                if (door) piece = CastleKitPiece.TowerDoor;
                else if (room && piece == CastleKitPiece.Panel) piece = CastleKitPiece.TowerPanel;
                // 계단 방 벽은 반 조각도 충돌체가 있어야 한다(조각 상자 충돌을 끈다).
                CastleKitPiece half = room ? CastleKitPiece.RoomPanelHalf : CastleKitPiece.PanelHalf;
                FaceEnds(cell, face, size, out Vector3 start, out Vector3 end);
                Claim(pillars, start, end, placement.Level, cell, y);
                FacePieces(piece, half, cell, face, size, y, result, door, pillars, placement.Level);
                if (piece == CastleKitPiece.PanelAccent && placement.Definition.Kind == BuildPieceKind.Wall
                    && placement.Level >= settings.WallBannerMinLevel && layout.Top(cell) == placement)
                    AddWallBanner(settings, cell, face, size, y + placement.Definition.Height, result);
                // 성 안쪽 면 맨 윗층에는 데모처럼 돋을새김 띠(Wall_Panel_Stone_02)를 덧댄다. 문 위에는 두지 않는다.
                if (!outer && !door && layout.Top(cell) == placement)
                {
                    float top = y + placement.Definition.Height;
                    FacePieces(CastleKitPiece.InnerRelief, null, cell, face, size, top - settings.InnerReliefDrop, result);
                }
            }
        }

        /// <summary>
        /// 3층 성벽 바깥 장식 벽판 가운데에 거는 깃발(ART-08, 사용자 결정 2026-11-30: 장식 벽판 칸만, 맨 윗층, 버팀벽 사이 홈에 맞게 고르게 줄여 벽면에 붙인다).
        /// 장식 벽판은 늘림이면 면 전체, 짜맞춤이면 면의 작은 좌표 끝부터 한 모듈을 덮으므로(<see cref="FacePieces"/>) 그 가운데에 맞춘다.
        /// </summary>
        static void AddWallBanner(CastleKitSettings settings, Vector2Int cell, int face, float size, float top,
            List<CastleKitPlacement> result)
        {
            FaceEnds(cell, face, size, out Vector3 start, out Vector3 end);
            float middle = !Wide(size) || look == CastleKitLook.Stretch ? size * 0.5f : module * 0.5f;
            Vector2Int d = BattlementRules.Directions[face];
            Vector3 point = start + (end - start) / size * middle + new Vector3(d.x, 0f, d.y) * settings.WallBannerOutset;
            point.y = top - settings.WallBannerDrop;
            float scale = settings.WallBannerScale;
            result.Add(new CastleKitPlacement(CastleKitPiece.WallBanner, cell, point, FaceYaw(face), scaleY: scale, stretchX: scale, stretchZ: scale));
        }

        // 성문: 회전 방향(0 북, 1 동…)이 성 바깥 쪽이다. 바깥 면에 문이 든 틀, 맞은편 면에 문 없는 틀,
        // 두 틀 사이 통로 양옆에는 통로 쪽을 보는 벽판을 세워 이웃 성벽 속(바깥 벽판과 안쪽 벽판 사이 빈 곳)이 보이지 않게 한다.
        static void AddGate(BuildLayout layout, BuildPlacement placement, Vector2Int cell, float size, List<CastleKitPlacement> result)
        {
            int outer = (placement.Rotation % 4 + 4) % 4, inner = (outer + 2) % 4;
            float y = placement.Elevation;
            // 위층이 얹혀 있으면(기본 2층 성문) 통로 천장으로 나무 바닥을 둔다. 맨 위면 AddTop이 통로 바닥을 둔다.
            if (layout.Top(cell) != placement) FloorCell(cell, size, y + placement.Definition.Height, result);
            // 칸이 모듈보다 넓으면 성문 틀은 두 모양 모두 늘리지 않고 칸 가운데에 두며, 양옆을 반 벽판을 줄여 채운다
            // (늘린 문짝·쇠창살이 어색해 보인다, 사용자 요청 2026-11-23).
            FacePieces(CastleKitPiece.GateOuter, CastleKitPiece.PanelHalf, cell, outer, size, y, result, centred: true, keepModule: true);
            FacePieces(CastleKitPiece.GateInner, CastleKitPiece.PanelHalf, cell, inner, size, y, result, centred: true, keepModule: true);
            foreach (int side in new[] { (outer + 1) % 4, (outer + 3) % 4 })
                FacePieces(CastleKitPiece.Panel, CastleKitPiece.PanelHalf, cell, side, size, y, result, facing: (side + 2) % 4);
        }

        static void AddTop(BuildLayout layout, BuildGridDefinition grid, ICollection<Vector2Int> outside,
            IReadOnlyDictionary<Vector2Int, int> breaches, IReadOnlyDictionary<Vector2Int, float> rubble, BuildPlacement placement,
            Vector2Int cell, float size, List<CastleKitPlacement> result)
        {
            float top = placement.Elevation + placement.Definition.Height;
            // 나무 바닥 기준점은 칸의 +x·+z 모서리다(모듈이 −x·−z 쪽으로 펼쳐진다). 계단 방 칸의 통로 바닥은 AddRoom이 구멍을 뚫어 둔다.
            if (!roomCells.ContainsKey(cell)) FloorCell(cell, size, top, result);
            int faces = BattlementRules.Faces(layout, grid, outside, cell);
            for (int face = 0; face < 4; face++)
            {
                if ((faces & (1 << face)) == 0) continue;
                // 무너진 칸을 향한 면에는 흉벽을 세우지 않는다(그 칸의 V자 잔해가 이어진다).
                Vector2Int next = cell + BattlementRules.Directions[face];
                if (ClosedSide(next)) continue;
                if (breaches != null && breaches.ContainsKey(next)) continue;
                // 이 높이까지 맞붙어 있던 보루·망루가 무너진 면도 세우지 않는다(그 칸의 가파른 잔해가 이어진다, SIEGE-30).
                // 보루가 낮아 원래 성가퀴가 서 있던 면은 그대로 둔다.
                if (rubble != null && layout.Top(next) == null && rubble.TryGetValue(next, out float fallen)
                    && fallen >= top - HeightTolerance) continue;
                FaceEnds(cell, face, size, out Vector3 start, out Vector3 end);
                Claim(caps, start, end, placement.Level, cell, top);
                FacePieces(TopPiece(cell, face, false), TopPiece(cell, face, true), cell, face, size, top, result,
                    joints: caps, level: placement.Level);
            }
            if (placement.Definition.Kind == BuildPieceKind.Wall) AddCornerTurrets(layout, grid, outside, placement, cell, size, top, result);
        }

        /// <summary>내닫이 망루의 기준점이 성벽 윗면보다 낮은 거리(m, 모델 Wall_Tower_M_01: 몸통이 윗면 아래, 지붕이 윗면 위).</summary>
        public const float CornerTurretDrop = 2.5f;

        /// <summary>
        /// 성 바깥 모서리(볼록)의 내닫이 망루(SIEGE-19, 사용자 결정 2026-11-23). 맨 윗층 성벽 칸의 이웃한 두 면이 모두 성 바깥을 보고
        /// 그 층에 이어진 조각이 없으면, 두 면이 만나는 꼭짓점 윗부분에 하나 둔다. 층이 높아져도 맨 위에만 둔다. 외형 전용이다.
        /// </summary>
        static void AddCornerTurrets(BuildLayout layout, BuildGridDefinition grid, ICollection<Vector2Int> outside, BuildPlacement placement,
            Vector2Int cell, float size, float top, List<CastleKitPlacement> result)
        {
            for (int face = 0; face < 4; face++)
            {
                int next = (face + 1) % 4;
                Vector2Int a = BattlementRules.Directions[face], b = BattlementRules.Directions[next];
                if (ClosedSide(cell + a) || ClosedSide(cell + b)) continue;
                if (!OpenOutside(layout, grid, outside, cell + a, placement.Level) || !OpenOutside(layout, grid, outside, cell + b, placement.Level)) continue;
                Vector2 corner = (new Vector2(cell.x + 0.5f, cell.y + 0.5f) + 0.5f * (Vector2)(a + b)) * size;
                result.Add(new CastleKitPlacement(CastleKitPiece.CornerTurret, cell, new Vector3(corner.x, top - CornerTurretDrop, corner.y),
                    FaceYaw(face)));
            }
        }

        // 그 칸이 성 바깥이고 그 층에 조각이 없는지.
        static bool OpenOutside(BuildLayout layout, BuildGridDefinition grid, ICollection<Vector2Int> outside, Vector2Int next, int level) =>
            BattlementRules.IsOutside(grid, outside, next) && layout.At(next, level) == null;

        internal static float TopOf(BuildLayout layout, ICollection<int> unfinished, Vector2Int cell, out BuildPlacement top)
        {
            top = layout.Top(cell);
            if (top == null || !IsWallLike(top.Definition.Kind) || Unfinished(unfinished, top)) return -1f;
            return top.Elevation + top.Definition.Height;
        }

        /// <summary>
        /// 망루(데모 탑과 같은 짜임, 사용자 결정 2026-11-23). 층마다 드러난 면에 벽판(이음새 기둥은 망루 네 모서리에만),
        /// 맨 윗층은 통로 높이의 방: 통로 쪽 면 한 칸에 문, 그 옆 칸에 통로 쪽 벽을 따라 지붕으로 오르는 계단, 나머지 면은 화살 구멍 벽판.
        /// 지붕은 나무 바닥(계단 위는 반 바닥으로 뚫는다), 둘레에 내민 받침과 바깥으로 내민 흉벽, 모서리에 높은 흉벽 기둥.
        /// 맨 윗층 벽판·계단은 충돌체가 있고, 지붕 충돌은 쓰는 쪽(<see cref="CastleKitDresser"/>)이 조각 위에 판으로 둔다.
        /// </summary>
        static void AddTower(BuildLayout layout, BuildGridDefinition grid, ICollection<Vector2Int> outside, ICollection<int> unfinished,
            IReadOnlyDictionary<Vector2Int, int> breaches, CastleKitSettings settings, BuildPlacement placement, float size,
            List<CastleKitPlacement> result)
        {
            bool topTier = layout.Top(placement.Cell) == placement;
            // 가장 낮은 통로 바닥부터 위로 모든 층이 방이다(SIEGE-29).
            TowerRules.Interior room = TowerRules.RoomOf(layout, grid, placement);
            float y = placement.Elevation;
            for (int x = 0; x < placement.Size.x; x++)
                for (int z = 0; z < placement.Size.y; z++)
                {
                    Vector2Int cell = placement.Cell + new Vector2Int(x, z);
                    for (int face = 0; face < 4; face++)
                    {
                        Vector2Int next = cell + BattlementRules.Directions[face];
                        if (Covered(layout, unfinished, breaches, next, placement.Level))
                        {
                            // 방 층이 같은 층 이웃(성벽 등)과 맞붙은 면에는 안벽을 둔다(SIEGE-24, 사용자 보고 2026-11-27: 2층 성벽과 맞닿은 망루 방 면이 비었다).
                            // 이웃은 이 면을 덮였다고 보고 벽판을 두지 않는다. 이웃이 계단 방이면 그쪽이 안벽을 두고, 이웃도 망루 방이면 앞선 칸만 둔다.
                            BuildPlacement neighbour = layout.At(next, placement.Level);
                            if (room.HasRoom && neighbour != null && neighbour != placement
                                && !(roomCells.TryGetValue(next, out StairRoom beside) && beside.Contains(placement.Level))
                                && (neighbour.Definition.Kind != BuildPieceKind.Tower || Before(cell, next)))
                                FacePieces(CastleKitPiece.TowerPanel, CastleKitPiece.RoomPanelHalf, cell, face, size, y, result);
                            continue;
                        }
                        CastleKitPiece piece = CastleKitPiece.Panel;
                        if (room.HasRoom)
                        {
                            // 통로와 닿은 면은 벽판(문 칸만 문), 나머지 바깥 면은 화살 구멍.
                            if (room.MeetsWalkway(face))
                                piece = room.HasDoor(face) && TowerRules.FaceDoorCell(layout, grid, placement, room.StairCell, face, out Vector2Int door)
                                    && door == cell ? CastleKitPiece.TowerDoor : CastleKitPiece.TowerPanel;
                            else piece = CastleKitPiece.TowerArrowslit;
                        }
                        FaceEnds(cell, face, size, out Vector3 start, out Vector3 end);
                        foreach (Vector3 joint in new[] { start, end })
                            if (IsCorner(placement, joint, size)) Claim(pillars, joint, joint, placement.Level, cell, y);
                        // 방 층은 벽판이 충돌을 맡으므로 반 조각도 충돌체가 있는 것을 쓴다.
                        FacePieces(piece, room.HasRoom ? CastleKitPiece.RoomPanelHalf : CastleKitPiece.PanelHalf, cell, face, size, y, result,
                            centred: piece == CastleKitPiece.TowerDoor);
                    }
                }
            if (room.HasRoom) AddTowerRoom(settings, placement, room, size, result);
            if (topTier) AddTowerTop(layout, settings, placement, room, size, result);
        }

        // 방 층의 바닥(가장 낮은 방 층만)과 천장, 위로 오르는 계단. 천장은 위층 바닥(또는 지붕)이고 계단 칸은 통로 쪽 절반을 뚫는다.
        // 모든 방 층이 같은 계단 칸·오르는 면을 쌓는다(SIEGE-29, 계단 한 줄이 층마다 같은 자리에서 시작한다).
        static void AddTowerRoom(CastleKitSettings settings, BuildPlacement placement, TowerRules.Interior room, float size,
            List<CastleKitPlacement> result)
        {
            float floor = placement.Elevation, top = floor + placement.Definition.Height;
            for (int x = 0; x < placement.Size.x; x++)
                for (int z = 0; z < placement.Size.y; z++)
                {
                    Vector2Int cell = placement.Cell + new Vector2Int(x, z);
                    if (Mathf.Abs(floor - room.FirstFloor) <= HeightTolerance) FloorCell(cell, size, floor, result);
                    // 구멍은 통로 쪽 벽에서 계단 폭까지, 계단 발치부터 꼭대기 뒤 여유까지만이다(그 밖은 바닥). 그래서 계단 꼭대기에서
                    // 바로 옆 바닥으로, 위층 계단 발치로는 바닥에서 곧장 걸어 나간다.
                    float holeStart = settings.TowerHoleStart(size), holeEnd = settings.TowerHoleEnd(size);
                    if (cell == room.StairCell) AddCeilingWithOpening(settings, cell, room, size, top, holeStart, holeEnd, result);
                    // 계단 꼭대기를 문 칸 쪽으로 넘겼으면(SIEGE-44) 문 칸 위층 바닥도 그만큼 뚫는다. 문 칸 좌표로 옮겨 잰다.
                    else if (cell == room.StairCell + BattlementRules.Directions[room.RiseFace] && holeEnd > size * 0.5f + 0.05f)
                        AddCeilingWithOpening(settings, cell, room, size, top, holeStart - size, holeEnd - size, result);
                    else FloorCell(cell, size, top, result);
                }
            // 방 안 계단: 계단 칸의 바깥벽 쪽 끝에서 문 칸 쪽으로 오르고, 통로 쪽 벽을 따라 붙인다(벽 두께 안쪽).
            float width = settings.StairWidth;
            float yaw = FaceYaw(room.RiseFace) + 90f;
            Vector3 side = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector2Int inner = BattlementRules.Directions[room.InnerFace];
            float lateral = size * 0.5f - settings.TowerStairInset - width * 0.5f;
            if (Vector3.Dot(side, new Vector3(inner.x, 0f, inner.y)) < 0f) lateral = -lateral;
            result.Add(Stair(settings, room.StairCell, room.RiseFace, size, floor, lateral, settings.TowerStairBack));

            // 길찾기 메시는 구멍 가장자리와 벽에서 유닛 반경만큼 깎여, 구멍 옆 바닥과 계단 사이가 끊긴다. 계단 꼭대기(옆 바닥으로)와
            // 위층 계단 발치(구멍 위, 가장 낮은 방 층은 바닥에 붙어 있어 필요 없다)를 연결로 잇는다(SIEGE-29, SIEGE-27 층참과 같은 방식).
            Vector2Int d = BattlementRules.Directions[room.InnerFace], r = BattlementRules.Directions[room.RiseFace];
            var center = new Vector3((room.StairCell.x + 0.5f) * size, 0f, (room.StairCell.y + 0.5f) * size);
            Vector3 At(float along, float run, float y) =>
                new Vector3(center.x + d.x * along + r.x * run, y, center.z + d.y * along + r.y * run);
            float floorSide = size * 0.5f - settings.TowerOpeningDepth - 0.6f;
            float stairSide = size * 0.5f - settings.TowerStairInset - width * 0.5f - 0.3f;
            float topRun = settings.TowerStairTop(size) - 0.5f;
            result.Add(Link(room.StairCell, At(floorSide, topRun, top), At(stairSide, topRun, top - 0.5f), 0f));
            if (Mathf.Abs(floor - room.FirstFloor) > HeightTolerance)
            {
                float footRun = settings.TowerHoleStart(size) + 0.4f;
                result.Add(Link(room.StairCell, At(floorSide, footRun, floor), At(stairSide, footRun, floor + 0.4f), 0f));
            }
        }

        static void AddTowerTop(BuildLayout layout, CastleKitSettings settings, BuildPlacement placement, TowerRules.Interior room,
            float size, List<CastleKitPlacement> result)
        {
            float top = placement.Elevation + placement.Definition.Height;
            for (int x = 0; x < placement.Size.x; x++)
                for (int z = 0; z < placement.Size.y; z++)
                {
                    Vector2Int cell = placement.Cell + new Vector2Int(x, z);
                    // 방이면 바닥·천장(계단 칸 지붕은 통로 쪽 절반을 비운다)은 AddTowerRoom이 둔다.
                    if (!room.HasRoom) FloorCell(cell, size, top, result);
                    for (int face = 0; face < 4; face++)
                    {
                        Vector2Int next = cell + BattlementRules.Directions[face];
                        if (Inside(placement, next)) continue;
                        // 지붕보다 낮은 쪽 둘레에만(데모처럼 성벽 쪽 면도 포함).
                        BuildPlacement other = layout.Top(next);
                        if (other != null && other.Elevation + other.Definition.Height >= top - HeightTolerance) continue;
                        Vector2Int d = BattlementRules.Directions[face];
                        Vector3 outward = new Vector3(d.x, 0f, d.y) * settings.TowerOverhang;
                        // 받침은 반 모듈 모델이 없어 짜맞춤에서도 같은 모델을 줄여 채운다.
                        FacePieces(CastleKitPiece.TowerCorbel, CastleKitPiece.TowerCorbel, cell, face, size, top, result, offset: outward);
                        FacePieces(TopPiece(cell, face, false), TopPiece(cell, face, true), cell, face, size, top, result, offset: outward);
                    }
                }
            for (int face = 0; face < 4; face++) AddTowerBanner(layout, settings, placement, face, size, top, result);
            // 네 모서리: 면 f와 시계 방향 다음 면 사이 모서리의 받침은 FaceYaw(f)로 돌리면 바깥을 본다.
            float x0 = placement.Cell.x * size, z0 = placement.Cell.y * size;
            float x1 = x0 + placement.Size.x * size, z1 = z0 + placement.Size.y * size;
            Vector3[] corners = { new Vector3(x1, top, z1), new Vector3(x1, top, z0), new Vector3(x0, top, z0), new Vector3(x0, top, z1) };
            for (int face = 0; face < 4; face++)
            {
                Vector3 point = corners[face];
                Vector2Int owner = new Vector2Int(Mathf.Min(Mathf.FloorToInt(point.x / size), placement.Cell.x + placement.Size.x - 1),
                    Mathf.Min(Mathf.FloorToInt(point.z / size), placement.Cell.y + placement.Size.y - 1));
                result.Add(new CastleKitPlacement(CastleKitPiece.TowerCorbelCorner, owner, point, FaceYaw(face)));
                Vector2Int a = BattlementRules.Directions[face], b = BattlementRules.Directions[(face + 1) % 4];
                Vector3 diagonal = new Vector3(a.x + b.x, 0f, a.y + b.y) * settings.TowerCapOffset;
                result.Add(new CastleKitPlacement(CastleKitPiece.TowerCap, owner, point + diagonal, 0f));
            }
        }

        /// <summary>
        /// 망루 면 하나의 가운데(두 칸 사이 이음새)에 지붕 받침 아래로 거는 긴 깃발(ART-08, 사용자 결정 2026-11-30: 모든 망루, 면마다 하나).
        /// 칸 가운데의 화살 구멍을 가리지 않는다. 그 면 앞 칸(지은 중이어도) 중 하나라도 깃발 아래 끝보다 높거나, 깃발이 땅에 닿거나,
        /// 막힌 격자 끝을 향하면 걸지 않는다(맞붙은 성벽 속으로 파묻히지 않게).
        /// </summary>
        static void AddTowerBanner(BuildLayout layout, CastleKitSettings settings, BuildPlacement placement, int face, float size, float top,
            List<CastleKitPlacement> result)
        {
            float hang = top - settings.TowerBannerDrop;
            float bottom = hang - settings.TowerBannerLength;
            if (bottom < -HeightTolerance) return;
            Vector2Int d = BattlementRules.Directions[face];
            Vector3 sum = Vector3.zero;
            int count = 0;
            Vector2Int owner = default;
            for (int x = 0; x < placement.Size.x; x++)
                for (int z = 0; z < placement.Size.y; z++)
                {
                    Vector2Int cell = placement.Cell + new Vector2Int(x, z);
                    Vector2Int next = cell + d;
                    if (Inside(placement, next)) continue;
                    if (ClosedSide(next)) return;
                    BuildPlacement other = layout.Top(next);
                    if (other != null && other.Elevation + other.Definition.Height > bottom + HeightTolerance) return;
                    FaceEnds(cell, face, size, out Vector3 start, out Vector3 end);
                    sum += start + end;
                    if (count == 0 || Before(cell, owner)) owner = cell;
                    count += 2;
                }
            if (count == 0) return;
            Vector3 point = sum / count + new Vector3(d.x, 0f, d.y) * settings.TowerBannerOutset;
            point.y = hang;
            result.Add(new CastleKitPlacement(CastleKitPiece.TowerBanner, owner, point, FaceYaw(face)));
        }

        // 계단 칸 천장: 통로 쪽 벽에서 구멍 깊이만큼 띠 모양으로 뚫고(계단 발치 ~ 꼭대기 뒤 여유), 띠의 앞뒤 토막과 나머지 칸은 바닥.
        // start·end: 그 칸 가운데에서 오르는 쪽으로 잰 구멍 범위(칸 밖으로 넘친 쪽은 무시한다).
        static void AddCeilingWithOpening(CastleKitSettings settings, Vector2Int cell, TowerRules.Interior room, float size, float top,
            float start, float end, List<CastleKitPlacement> result)
        {
            float half = size * 0.5f;
            float depth = Mathf.Min(size, settings.TowerOpeningDepth);
            Vector2Int d = BattlementRules.Directions[room.InnerFace], r = BattlementRules.Directions[room.RiseFace];
            result.Add(HalfFloor(cell, -d, size, top, Mathf.Max(0.5f, size - depth)));
            var center = new Vector2((cell.x + 0.5f) * size, (cell.y + 0.5f) * size);
            Rect Strip(float from, float to)
            {
                Vector2 a = center + new Vector2(d.x, d.y) * (half - depth) + new Vector2(r.x, r.y) * from;
                Vector2 b = center + new Vector2(d.x, d.y) * half + new Vector2(r.x, r.y) * to;
                return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            }
            start = Mathf.Max(start, -half); end = Mathf.Min(end, half);
            if (start > -half + 0.05f) result.Add(FloorArea(cell, Strip(-half, start), top));
            if (end < half - 0.05f) result.Add(FloorArea(cell, Strip(end, half), top));
        }

        // 반 바닥(Floor_Wood_03: 기준점에서 로컬 −x로 반 모듈, −z로 한 모듈). 칸의 direction 쪽 절반을 덮는다.
        // length(칸 가장자리에서 안으로 덮는 길이, 기본 칸 절반)를 주면 그만큼만 덮는다.
        static CastleKitPlacement HalfFloor(Vector2Int cell, Vector2Int direction, float size, float y, float length = -1f)
        {
            if (length < 0f) length = size * 0.5f;
            float yaw = Mathf.Atan2(-direction.y, direction.x) * Mathf.Rad2Deg;
            Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            var center = new Vector3((cell.x + 0.5f) * size, y, (cell.y + 0.5f) * size);
            Vector3 pivot = center + new Vector3(direction.x, 0f, direction.y) * (size * 0.5f) + forward * (size * 0.5f);
            return new CastleKitPlacement(CastleKitPiece.FloorHalf, cell, pivot, yaw, stretchX: length / (module * 0.5f), stretchZ: size / module);
        }

        static bool Inside(BuildPlacement placement, Vector2Int cell) =>
            cell.x >= placement.Cell.x && cell.y >= placement.Cell.y
            && cell.x < placement.Cell.x + placement.Size.x && cell.y < placement.Cell.y + placement.Size.y;

        // 성 좌표 점이 조각 바닥 사각형의 모서리인지.
        static bool IsCorner(BuildPlacement placement, Vector3 point, float size)
        {
            int px = Mathf.RoundToInt(point.x / size), pz = Mathf.RoundToInt(point.z / size);
            bool edgeX = px == placement.Cell.x || px == placement.Cell.x + placement.Size.x;
            bool edgeZ = pz == placement.Cell.y || pz == placement.Cell.y + placement.Size.y;
            return edgeX && edgeZ;
        }

        // 면 양 끝(성 좌표, 높이 0). 면 순서: 0 북(+z), 1 동(+x), 2 남(−z), 3 서(−x).
        internal static void FaceEnds(Vector2Int cell, int face, float size, out Vector3 start, out Vector3 end)
        {
            float x0 = cell.x * size, x1 = (cell.x + 1) * size, z0 = cell.y * size, z1 = (cell.y + 1) * size;
            switch (face)
            {
                case 0: start = new Vector3(x0, 0f, z1); end = new Vector3(x1, 0f, z1); break;
                case 1: start = new Vector3(x1, 0f, z0); end = new Vector3(x1, 0f, z1); break;
                case 2: start = new Vector3(x0, 0f, z0); end = new Vector3(x1, 0f, z0); break;
                default: start = new Vector3(x0, 0f, z0); end = new Vector3(x0, 0f, z1); break;
            }
        }

        // 벽판·흉벽·성문 모델은 기준점에서 로컬 −x로 한 모듈 펼쳐진다. 그래서 면 양 끝 중 로컬 +x(오른쪽) 쪽 끝이 기준점이다.
        static Vector3 Pivot(int face, Vector3 start, Vector3 end, float y)
        {
            Vector3 right = Quaternion.Euler(0f, FaceYaw(face), 0f) * Vector3.right;
            Vector3 pivot = Vector3.Dot(end - start, right) > 0f ? end : start;
            pivot.y = y;
            return pivot;
        }

        static void Claim(Dictionary<Vector3Int, (Vector2Int owner, Vector3 point)> corners, Vector3 start, Vector3 end,
            int level, Vector2Int cell, float y)
        {
            foreach (Vector3 point in new[] { start, end })
            {
                // 이음새는 반의 반 모듈(1.25m) 단위로 놓이므로 0.25m 격자로 묶는다.
                var key = new Vector3Int(Mathf.RoundToInt(point.x * 4f), level, Mathf.RoundToInt(point.z * 4f));
                // 주인은 가장 작은 칸(x, 다음 z)이다. 어느 칸 순서로 모아도 같은 결과가 된다.
                if (corners.TryGetValue(key, out (Vector2Int owner, Vector3 point) existing) && Before(existing.owner, cell)) continue;
                corners[key] = (cell, new Vector3(point.x, y, point.z));
            }
        }

        static bool Before(Vector2Int a, Vector2Int b) => a.x < b.x || (a.x == b.x && a.y < b.y);

        static int Mod(int value, int divisor) => ((value % divisor) + divisor) % divisor;
    }
}
