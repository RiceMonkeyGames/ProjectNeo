using System.Collections.Generic;
using UnityEngine;

namespace ProjectNeo.Walls
{
    /// <summary>성벽에 묶여 함께 무너지는 진입 계단. 원본 비율로 넓게 조립한 U자 구조(SIEGE-41). 씬을 알지 않는다.</summary>
    public static class WallAccessStairRules
    {
        public static Vector2Int StairCell(WallAccessStairSettings stairs, int column) =>
            new Vector2Int(column, stairs.WallRow) + BattlementRules.Directions[stairs.InwardFace];

        public static bool Covers(WallAccessStairSettings stairs, Vector2Int cell, Vector2Int size)
        {
            if (stairs == null || stairs.Columns == null) return false;
            if (stairs.WallRow < cell.y || stairs.WallRow >= cell.y + size.y) return false;
            foreach (int column in stairs.Columns)
                if (column >= cell.x && column < cell.x + size.x) return true;
            return false;
        }

        public static bool TryWalkway(BuildLayout layout, ICollection<int> unfinished, IReadOnlyDictionary<Vector2Int, int> breaches,
            Vector2Int wallCell, out float walkway)
        {
            walkway = 0f;
            if (layout == null || (breaches != null && breaches.ContainsKey(wallCell))) return false;
            BuildPlacement top = layout.Top(wallCell);
            if (top == null || top.Definition.Kind != BuildPieceKind.Wall) return false;
            if (unfinished != null && unfinished.Contains(top.Id)) return false;
            walkway = top.Elevation + top.Definition.Height;
            return true;
        }

        /// <summary>원본 일반 계단 두 줄의 상승량. 더는 한 칸 안에 맞추지 않는다.</summary>
        public static float MaxTurnRise(CastleKitSettings kit, WallAccessStairSettings stairs, float size) => 2f * kit.ModuleSize;
        public static int Turns(CastleKitSettings kit, WallAccessStairSettings stairs, float size, float ground, float walkway) =>
            new WallAccessStairLayout(kit, stairs, Vector2Int.zero, size, ground, walkway).Turns;

        static readonly HashSet<Vector3Int> railPosts = new HashSet<Vector3Int>();
        static readonly List<(Vector3 bottom, float top)> supports = new List<(Vector3, float)>();

        public static bool Add(CastleKitSettings kit, WallAccessStairSettings stairs, Vector2Int wallCell, float size, float ground,
            float footing, float walkway, List<CastleKitPlacement> result)
        {
            if (kit == null || stairs == null || result == null) return false;
            var shape = new WallAccessStairLayout(kit, stairs, wallCell, size, ground, walkway);
            if (shape.Turns == 0) return false;
            CastleKitRules.UseModule(kit);
            footing = Mathf.Min(footing, ground);
            railPosts.Clear(); supports.Clear();
            float cap = stairs.RailHeight + stairs.RailPostCap;
            foreach (float u in new[] { -shape.Landing * 0.5f, shape.RunStart })
                foreach (float v in new[] { 0f, shape.Depth })
                    Support(kit, wallCell, shape.Point(u, v, footing), walkway + cap, 1f, result);
            float lastLanding = walkway - shape.FlightRise;
            foreach (float v in new[] { 0f, shape.Depth })
                Support(kit, wallCell, shape.Point(shape.FarEnd, v, footing), lastLanding + cap, 1f, result);

            Floor(kit, wallCell, shape.Area(-shape.Landing * 0.5f, shape.RunStart, 0f, shape.Depth), ground, 1f, result);
            // 비탈에서 마루가 떠도 점프 없이 들어온다. 원본 완만·넓은 계단을 땅 속까지 내려 지형과 자연스럽게 겹친다.
            for (int approach = 0; approach < stairs.ApproachModules; approach++)
            {
                Vector3 entryTop = shape.Point(0f, shape.Depth + approach * kit.ModuleSize, ground - approach * kit.ModuleSize * 0.5f);
                Vector3 entryBottom = shape.Point(0f, shape.Depth + (approach + 1) * kit.ModuleSize, ground - (approach + 1) * kit.ModuleSize * 0.5f);
                CastleKitPlacement entry = CastleKitShapes.RoomStairs(kit, wallCell, entryBottom, entryTop, kit.ModuleSize);
                result.Add(new CastleKitPlacement(CastleKitPiece.AccessStairsShallowWide, wallCell, entry.Position, entry.Yaw));
                FlightCollision(kit, wallCell, entryBottom, entryTop, kit.ModuleSize, true, result);
            }
            for (int turn = 0; turn < shape.Turns; turn++)
            {
                float floor = ground + turn * shape.FlightRise * 2f, landing = floor + shape.FlightRise, deck = landing + shape.FlightRise;
                Flight(kit, wallCell, shape, shape.Point(shape.RunStart, shape.OuterLane, floor),
                    shape.Point(shape.RunEnd, shape.OuterLane, landing), footing, result);
                Flight(kit, wallCell, shape, shape.Point(shape.RunEnd, shape.InnerLane, landing),
                    shape.Point(shape.RunStart, shape.InnerLane, deck), footing, result);
                Floor(kit, wallCell, shape.Area(shape.RunEnd, shape.FarEnd, 0f, shape.Depth), landing, 1f, result);
                Floor(kit, wallCell, shape.Area(-shape.Landing * 0.5f, shape.RunStart, 0f, shape.Depth), deck, 1f, result);
                result.Add(CastleKitShapes.Link(wallCell, shape.Point(shape.RunEnd + shape.Landing * 0.5f, shape.OuterLane, landing),
                    shape.Point(shape.RunEnd + shape.Landing * 0.5f, shape.InnerLane, landing), shape.FlightWidth));
                if (turn > 0)
                    result.Add(CastleKitShapes.Link(wallCell, shape.Point(0f, shape.InnerLane, floor), shape.Point(0f, shape.OuterLane, floor), shape.FlightWidth));
                Rail(kit, stairs, wallCell, shape.Point(shape.FarEnd, 0f, landing), shape.Point(shape.FarEnd, shape.Depth, landing), result);
                Rail(kit, stairs, wallCell, shape.Point(shape.RunEnd, 0f, landing), shape.Point(shape.FarEnd, 0f, landing), result);
                Rail(kit, stairs, wallCell, shape.Point(shape.RunEnd, shape.Depth, landing), shape.Point(shape.FarEnd, shape.Depth, landing), result);
                Openings(kit, stairs, wallCell, shape, shape.RunEnd, landing, true, result);
                Rail(kit, stairs, wallCell, shape.Point(-shape.Landing * 0.5f, 0f, deck), shape.Point(-shape.Landing * 0.5f, shape.Depth, deck), result);
                Rail(kit, stairs, wallCell, shape.Point(-shape.Landing * 0.5f, shape.Depth, deck), shape.Point(shape.RunStart, shape.Depth, deck), result);
                Openings(kit, stairs, wallCell, shape, shape.RunStart, deck, turn < shape.Turns - 1, result);
            }
            result.Add(CastleKitShapes.Link(wallCell, shape.Point(0f, Mathf.Min(0.7f, shape.Module * 0.2f), walkway),
                shape.Point(0f, -1.5f, walkway), Mathf.Max(0.5f, Mathf.Min(size, shape.Landing) - 1f)));
            return true;
        }

        static void Flight(CastleKitSettings kit, Vector2Int owner, WallAccessStairLayout shape, Vector3 bottom, Vector3 top,
            float footing, List<CastleKitPlacement> result)
        {
            CastleKitPlacement fit = CastleKitShapes.RoomStairs(kit, owner, bottom, top, shape.FlightWidth);
            CastleKitPiece model = shape.Wide ? CastleKitPiece.AccessStairsShallowWide
                : shape.Shallow ? CastleKitPiece.AccessStairsShallow : CastleKitPiece.RoomStairs;
            result.Add(new CastleKitPlacement(model,
                owner, fit.Position, fit.Yaw, scaleY: shape.Scale, stretchX: shape.Scale, stretchZ: shape.Scale));
            FlightCollision(kit, owner, bottom, top, shape.FlightWidth, shape.Shallow, result);
            if (bottom.y - footing < 0.05f) return;
            foreach (Vector2 post in new[] { kit.StairPostNear, shape.Wide ? kit.WideStairPostFar : kit.StairPostFar })
            {
                Vector3 point = fit.Position + Quaternion.Euler(0f, fit.Yaw, 0f) * new Vector3(post.x * shape.Scale, 0f, post.y * shape.Scale);
                point.y = footing;
                Support(kit, owner, point, bottom.y, shape.Scale * kit.RoomPostThickness, result);
            }
        }

        // 원본 짧은 계단은 위쪽 절반에 평평한 마루가 붙어 있다. 전체를 경사로 만들면 발판보다 최대 반 층 낮아진다.
        static void FlightCollision(CastleKitSettings kit, Vector2Int owner, Vector3 bottom, Vector3 top, float width,
            bool shortFlight, List<CastleKitPlacement> result)
        {
            Vector3 slopeTop = shortFlight ? Vector3.Lerp(bottom, top, kit.ShortStairSlopeFraction) : top;
            slopeTop.y = top.y;
            result.Add(CastleKitShapes.Ramp(owner, bottom, slopeTop, width, kit.RoomRampThickness));
            if (!shortFlight) return;
            Vector3 flat = top - slopeTop;
            float yaw = Mathf.Atan2(-flat.z, flat.x) * Mathf.Rad2Deg;
            result.Add(new CastleKitPlacement(CastleKitPiece.RoomCollider, owner,
                (slopeTop + top) * 0.5f - Vector3.up * (kit.RoomSlabThickness * 0.5f), yaw,
                scaleY: kit.RoomSlabThickness, stretchX: flat.magnitude, stretchZ: width));
        }

        static void Floor(CastleKitSettings kit, Vector2Int owner, Rect area, float y, float scale, List<CastleKitPlacement> result)
        {
            result.Add(CastleKitShapes.Slab(owner, area, y, kit.RoomSlabThickness * scale));
            float tile = kit.ModuleSize * scale;
            int nx = Mathf.RoundToInt(area.width / tile), nz = Mathf.RoundToInt(area.height / tile);
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                    result.Add(new CastleKitPlacement(CastleKitPiece.Floor, owner,
                        new Vector3(area.xMin + (x + 1) * tile, y, area.yMin + (z + 1) * tile), 0f,
                        scaleY: scale, stretchX: scale, stretchZ: scale));
        }

        static void Support(CastleKitSettings kit, Vector2Int owner, Vector3 bottom, float top, float scale, List<CastleKitPlacement> result)
        {
            supports.Add((bottom, top));
            float segment = kit.RoomPostHeight * scale;
            for (float y = top - segment; y + segment > bottom.y + 0.01f; y -= segment)
                result.Add(new CastleKitPlacement(CastleKitPiece.RoomPost, owner, new Vector3(bottom.x, y, bottom.z), 0f,
                    scaleY: scale, stretchX: scale, stretchZ: scale));
        }

        // 계단 폭만 뚫고 나머지 가장자리는 막는다. 맨 위는 아래 첫 계단 위쪽도 막는다.
        static void Openings(CastleKitSettings kit, WallAccessStairSettings stairs, Vector2Int owner, WallAccessStairLayout shape,
            float u, float y, bool outerOpen, List<CastleKitPlacement> result)
        {
            float half = shape.FlightWidth * 0.5f;
            Rail(kit, stairs, owner, shape.Point(u, 0f, y), shape.Point(u, shape.InnerLane - half, y), result);
            Rail(kit, stairs, owner, shape.Point(u, shape.InnerLane + half, y),
                shape.Point(u, outerOpen ? shape.OuterLane - half : shape.Depth, y), result);
            if (outerOpen) Rail(kit, stairs, owner, shape.Point(u, shape.OuterLane + half, y), shape.Point(u, shape.Depth, y), result);
        }

        static void Rail(CastleKitSettings kit, WallAccessStairSettings stairs, Vector2Int owner, Vector3 a, Vector3 b,
            List<CastleKitPlacement> result)
        {
            Vector3 flat = b - a;
            float length = flat.magnitude;
            if (length < 0.05f) return;
            Vector3 along = flat / length;
            float yaw = Mathf.Atan2(-along.z, along.x) * Mathf.Rad2Deg, height = stairs.RailHeight;
            result.Add(new CastleKitPlacement(CastleKitPiece.RoomCollider, owner, (a + b) * 0.5f + Vector3.up * (height * 0.5f),
                yaw, scaleY: height, stretchX: length, stretchZ: stairs.RailColliderThickness));
            int spans = Mathf.Max(1, Mathf.CeilToInt(length / stairs.RailSpan));
            float postScale = (height + stairs.RailPostCap) / kit.RoomPostHeight;
            for (int i = 0; i <= spans; i++)
            {
                Vector3 point = Vector3.Lerp(a, b, i / (float)spans);
                bool shared = false;
                foreach (var support in supports)
                    if (Vector2.Distance(new Vector2(point.x, point.z), new Vector2(support.bottom.x, support.bottom.z)) < stairs.SharedPostDistance
                        && support.bottom.y <= point.y + 0.01f && support.top >= point.y + height) { shared = true; break; }
                if (shared || !railPosts.Add(Vector3Int.RoundToInt(point * 100f))) continue;
                result.Add(new CastleKitPlacement(CastleKitPiece.RoomPost, owner, point, 0f,
                    scaleY: postScale, stretchX: postScale, stretchZ: postScale));
            }
            // 가로 나무도 짧은 원본 조각을 이어 쓴다. 모든 축에 같은 배율을 적용한다.
            int bars = Mathf.Max(1, Mathf.CeilToInt(length / (kit.RoomPostHeight * stairs.RailBarScale)));
            float step = length / bars, scale = step / kit.RoomPostHeight;
            for (int i = 0; i < bars; i++)
                result.Add(new CastleKitPlacement(CastleKitPiece.RoomPost, owner, a + along * (step * i) + Vector3.up * height, yaw,
                    scaleY: scale, stretchX: scale, stretchZ: scale, tilt: -90f));
        }
    }
}
