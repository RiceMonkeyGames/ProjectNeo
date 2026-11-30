using System.Collections.Generic;
using UnityEngine;

namespace ProjectNeo.Walls
{
    /// <summary>
    /// 성 안쪽에서 성벽 통로로 오르는 고정 계단(SIEGE-44, 사용자 결정 2026-11-30). 씬을 알지 않는다.
    /// <list type="bullet">
    /// <item>자리: 설정한 성벽 칸 바로 안쪽 한 칸(격자 밖). 그 성벽 칸 맨 위가 다 지은 성벽이고 이번 전투에 무너진 적이 없을 때만 둔다.
    /// 성벽 칸이 무너지면 계단도 함께 사라지고, 다시 지으면 돌아온다(조각 자리는 성벽 칸에 묶는다). 그 칸에는 망루를 놓지 않는다(<see cref="Covers"/>).</item>
    /// <item>모양: 3층 성벽 계단 방과 같은 꺾인 나무 계단(<see cref="StairWell"/>)을 지붕·벽 없이 세운다. 발치 면이 성벽 쪽이라
    /// 각 벌의 둘째 계단이 성벽 쪽 마루 띠에 닿고, 맨 위 마루 띠가 성벽 통로와 맞붙는다. 마루는 그 띠(발치 띠)에만 두어
    /// 계단과 층참 위가 트여 있다(키 큰 유닛도 머리가 걸리지 않는다).</item>
    /// <item>높이: 계단 자리의 땅 높이에서 성벽 통로까지. 한 벌이 오를 수 있는 높이(<see cref="MaxTurnRise"/>)를 넘으면
    /// 같은 짜임을 같은 높이로 나눠 가장 적은 벌로 쌓는다.</item>
    /// <item>마루 외형은 늘려 찌그러지지 않게, 긴 변을 짧은 변과 비슷한 길이로 나눠 거의 정사각형 조각으로 깐다.</item>
    /// </list>
    /// </summary>
    public static class WallAccessStairRules
    {
        /// <summary>계단이 설 자리(성벽 칸 안쪽 이웃 칸).</summary>
        public static Vector2Int StairCell(WallAccessStairSettings stairs, int column) =>
            new Vector2Int(column, stairs.WallRow) + BattlementRules.Directions[stairs.InwardFace];

        /// <summary>그 자리(칸, 크기)가 고정 계단이 붙은 성벽 칸을 덮는지. 덮으면 망루를 놓지 않는다.</summary>
        public static bool Covers(WallAccessStairSettings stairs, Vector2Int cell, Vector2Int size)
        {
            if (stairs == null || stairs.Columns == null) return false;
            if (stairs.WallRow < cell.y || stairs.WallRow >= cell.y + size.y) return false;
            foreach (int column in stairs.Columns)
                if (column >= cell.x && column < cell.x + size.x) return true;
            return false;
        }

        /// <summary>
        /// 그 성벽 칸에 계단을 붙일 수 있으면 통로 높이를 돌려준다: 맨 위가 다 지은 성벽(성문·보루·망루 아님)이고
        /// 이번 전투에 무너진 칸(<paramref name="breaches"/>)이 아니다.
        /// </summary>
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

        /// <summary>
        /// 꺾인 계단 한 벌이 오를 수 있는 가장 큰 높이: 계단 한 줄이 반 벌을 45°로 오르므로, 칸 안쪽 길이에서 층참을 뺀 만큼의 두 배.
        /// 설정 상한(<see cref="WallAccessStairSettings.MaxRisePerTurn"/>)이 더 작으면 그 값.
        /// </summary>
        public static float MaxTurnRise(CastleKitSettings kit, WallAccessStairSettings stairs, float size)
        {
            float inner = size - 2f * stairs.EdgeInset;
            float fit = 2f * Mathf.Max(0.5f, inner - stairs.LandingDepth - MinFootStrip);
            return Mathf.Max(1f, Mathf.Min(stairs.MaxRisePerTurn, fit));
        }

        // 맨 위 마루 띠가 성벽 통로와 이어지도록 남기는 가장 좁은 발치 띠(m).
        const float MinFootStrip = 0.8f;
        // 난간 나무의 굵기 배율(기둥 모델 기준)과 난간 기둥 사이 최대 간격(m).
        // 난간 기둥은 가로 나무보다 굵고 조금 높아서, 모서리에서 만나는 두 가로 나무 끝이 기둥 속에 묻힌다(사용자 보고 2026-11-30).
        const float RailPostThickness = 0.6f, RailBarThickness = 0.4f, RailPostCap = 0.08f, RailSpan = 2.4f, RailColliderThickness = 0.08f;
        static readonly HashSet<Vector3Int> railPosts = new HashSet<Vector3Int>();
        // 땅에서 맨 위 난간까지 한 줄로 선 모서리 기둥 자리(x·z). 그 자리에는 난간 기둥을 따로 세우지 않는다.
        // 받침 기둥·다리: x·z 자리와 아래·위 높이.
        static readonly List<(Vector2 spot, float bottom, float top)> supportColumns = new List<(Vector2, float, float)>();
        static readonly List<(Vector3 a, Vector3 b)> pendingRails = new List<(Vector3, Vector3)>();
        // 받침 기둥과 이만큼 가까운 난간 기둥은 세우지 않는다(받침 기둥을 나눠 쓴다).
        const float SharedPostDistance = 0.3f;

        // 바로 옆에 바닥(point.y)부터 난간 꼭대기(top)까지 이어진 받침 기둥이 있는지.
        static bool NearSupport(Vector3 point, float top)
        {
            foreach ((Vector2 spot, float bottom, float columnTop) in supportColumns)
                if ((spot - new Vector2(point.x, point.z)).sqrMagnitude < SharedPostDistance * SharedPostDistance
                    && bottom <= point.y + 0.01f && columnTop >= top - 0.01f) return true;
            return false;
        }

        static void RememberLastPost(CastleKitSettings kit, List<CastleKitPlacement> result)
        {
            CastleKitPlacement post = result[result.Count - 1];
            if (post.Piece == CastleKitPiece.RoomPost)
                supportColumns.Add((new Vector2(post.Position.x, post.Position.z), post.Position.y, post.Position.y + post.ScaleY * kit.RoomPostHeight));
        }

        /// <summary>오를 높이를 몇 벌로 나눌지. 0이면 계단을 두지 않는다(땅이 통로와 거의 같거나 더 높다).</summary>
        public static int Turns(CastleKitSettings kit, WallAccessStairSettings stairs, float size, float ground, float walkway)
        {
            float rise = walkway - ground;
            if (rise < stairs.MinRise) return 0;
            return Mathf.Max(1, Mathf.CeilToInt(rise / MaxTurnRise(kit, stairs, size) - 1e-4f));
        }

        /// <summary>
        /// 성벽 칸 <paramref name="wallCell"/>에 붙는 계단 조각을 <paramref name="result"/>에 더한다(성 좌표 m, 칸 = 성벽 칸).
        /// <paramref name="ground"/>는 계단 자리의 땅 마루 높이, <paramref name="footing"/>은 그 자리에서 가장 낮은 땅(기둥이 닿는 곳),
        /// <paramref name="walkway"/>는 성벽 통로 높이다. 더했으면 true.
        /// </summary>
        public static bool Add(CastleKitSettings kit, WallAccessStairSettings stairs, Vector2Int wallCell, float size, float ground,
            float footing, float walkway, List<CastleKitPlacement> result)
        {
            if (kit == null || stairs == null || result == null) return false;
            int turns = Turns(kit, stairs, size, ground, walkway);
            if (turns == 0) return false;
            CastleKitRules.UseModule(kit);
            PlankModule = kit.ModuleSize;
            footing = Mathf.Min(footing, ground);
            railPosts.Clear();
            int inward = stairs.InwardFace;
            Vector2Int cell = wallCell + BattlementRules.Directions[inward];
            int foot = (inward + 2) % 4, first = (foot + 1) % 4;
            float storey = (walkway - ground) / turns;
            float inset = stairs.EdgeInset, slab = kit.RoomSlabThickness;
            Vector2Int f = BattlementRules.Directions[foot], a = BattlementRules.Directions[first];
            var toWall = new Vector3(f.x, 0f, f.y);
            var across = new Vector3(a.x, 0f, a.y);
            var center = new Vector3((cell.x + 0.5f) * size, 0f, (cell.y + 0.5f) * size);
            Vector3 footEdge = center + toWall * (size * 0.5f);
            // 칸 안의 점: u는 성벽 쪽 면에서 안쪽으로, v는 첫 계단 쪽 면에서 맞은편으로 잰 거리(StairWell과 같다).
            Vector3 P(float u, float v, float y) => center + toWall * (size * 0.5f - u) + across * (size * 0.5f - v) + Vector3.up * y;
            float far = size - inset;

            // 모든 벌이 같은 짜임이라 마루 띠 깊이와 층참 시작 자리는 벌마다 같다.
            StairWell lowest = StairWell.Create(cell, size, ground, storey, foot, first, inset, stairs.LandingDepth, 0f, kit.RoomFlightWidth);
            Vector3 stripFoot = lowest.FirstBottom, landingFoot = lowest.FirstTop;
            stripFoot.y = landingFoot.y = 0f;
            float strip = Vector3.Dot(footEdge - stripFoot, toWall);
            float landingStart = Vector3.Dot(footEdge - landingFoot, toWall);
            float width = lowest.FlightWidth, rail = stairs.RailHeight + RailPostCap;

            // 모서리 기둥: 층참 바깥 두 모서리와 마루 띠 바깥 두 모서리마다 땅에서 맨 위 난간까지 한 줄로 세운다.
            // 층마다 따로 세우면 위층 받침이 아래층 바닥을 뚫고 난간 기둥 옆에 튀어나온다(사용자 보고 2026-11-30). 난간은 이 기둥을 나눠 쓴다.
            supportColumns.Clear();
            pendingRails.Clear();
            float topLanding = ground + storey * (turns - 1) + storey * 0.5f;
            foreach (float v in new[] { inset, far })
            {
                Support(kit, wallCell, P(far, v, footing), topLanding + rail - footing, foot, result);
                Support(kit, wallCell, P(strip, v, footing), walkway + rail - footing, foot, result);
            }

            // 땅 마루: 계단 자리 전체, 윗면이 땅 높이. 비탈에서 뜬 쪽은 성벽 쪽 두 모서리 기둥과 위 모서리 기둥이 가장 낮은 땅까지 받친다.
            Floor(wallCell, new Rect(cell.x * size, cell.y * size, size, size), ground, Mathf.Max(1f, ground - footing + 0.3f), result);
            if (ground - footing > 0.05f)
                foreach (float v in new[] { 0.15f, size - 0.15f })
                    Post(kit, wallCell, P(0.15f, v, footing), ground - footing, foot, kit.RoomPostThickness, result);

            for (int turn = 0; turn < turns; turn++)
            {
                float floor = ground + storey * turn;
                bool last = turn == turns - 1;
                StairWell well = StairWell.Create(cell, size, floor, storey, foot, first, inset, stairs.LandingDepth, 0f, kit.RoomFlightWidth);
                CastleKitPlacement firstFlight = CastleKitRules.RoomStairs(kit, wallCell, well.FirstBottom, well.FirstTop, well.FlightWidth);
                result.Add(firstFlight);
                CastleKitPlacement second = CastleKitRules.RoomStairs(kit, wallCell, well.SecondBottom, well.SecondTop, well.FlightWidth);
                result.Add(second);
                // 첫 계단 모델의 다리는 그 벌 바닥 높이까지만 내려온다. 위 벌은 그 아래가 트여 있으므로 땅까지 잇는다.
                if (floor - footing > 0.05f)
                {
                    CastleKitRules.AddPost(kit, wallCell, firstFlight, kit.StairPostNear, footing, floor, result);
                    RememberLastPost(kit, result);
                    CastleKitRules.AddPost(kit, wallCell, firstFlight, kit.StairPostFar, footing, floor, result);
                    RememberLastPost(kit, result);
                }
                // 둘째 계단 아래 기둥은 그 벌 바닥이 아니라 땅까지 내린다(위 벌은 아래가 트여 있다).
                CastleKitRules.AddPost(kit, wallCell, second, kit.StairPostNear, footing, well.LandingHeight, result);
                RememberLastPost(kit, result);
                CastleKitRules.AddPost(kit, wallCell, second, kit.StairPostFar, footing, well.LandingHeight, result);
                RememberLastPost(kit, result);
                result.Add(CastleKitRules.Ramp(wallCell, well.FirstBottom, well.FirstTop, well.FlightWidth, kit.RoomRampThickness));
                result.Add(CastleKitRules.Ramp(wallCell, well.SecondBottom, well.SecondTop, well.FlightWidth, kit.RoomRampThickness));
                Floor(wallCell, well.Landing, well.LandingHeight, slab, result);
                result.Add(CastleKitRules.Link(wallCell, well.LandingFirst, well.LandingSecond, 0f));
                if (turn > 0) result.Add(CastleKitRules.Link(wallCell, well.FootFirst, well.FootSecond, 0f));
                // 그 벌의 꼭대기 마루 띠: 성벽 쪽 면에서 첫 계단 발치까지, 칸 폭 전체. 둘째 계단이 여기에 닿고 다음 벌 첫 계단이 여기서 시작한다.
                float deck = floor + storey;
                Floor(wallCell, Area(footEdge, toWall, across, strip, size * 0.5f), deck, slab, result);

                // 층참: 바깥 면·양옆 끝 난간, 두 계단 사이로 트인 안쪽 가장자리 난간.
                float landing = well.LandingHeight;
                pendingRails.Add((P(far, inset, landing), P(far, far, landing)));
                pendingRails.Add((P(landingStart, inset, landing), P(far, inset, landing)));
                pendingRails.Add((P(landingStart, far, landing), P(far, far, landing)));
                pendingRails.Add((P(landingStart, inset + width, landing), P(landingStart, far - width, landing)));
                // 마루 띠: 양옆 끝 난간과 안쪽 가장자리 난간. 안쪽은 둘째 계단이 닿는 줄만 비운다. 위에 벌이 더 있으면 다음 첫 계단이
                // 시작하는 줄도 비우고, 맨 위 마루면 그 줄(아래 첫 계단 위로 트인 곳)까지 막는다(사용자 보고 2026-11-30).
                pendingRails.Add((P(0f, inset, deck), P(strip, inset, deck)));
                pendingRails.Add((P(0f, far, deck), P(strip, far, deck)));
                pendingRails.Add((P(strip, last ? inset : inset + width, deck), P(strip, far - width, deck)));
            }

            // 난간은 모든 받침 기둥·다리를 놓은 뒤에 세운다(위 벌 다리가 아래 층참을 지나는 자리는 그 다리를 난간 기둥으로 쓴다).
            foreach ((Vector3 a, Vector3 b) segment in pendingRails) Rail(kit, stairs, wallCell, segment.a, segment.b, result);

            // 맨 위 마루에서 성벽 통로로 건너는 길찾기 연결(마루와 통로 사이 이음새가 끊기지 않게).
            Vector3 deckPoint = footEdge - toWall * Mathf.Min(0.6f, strip * 0.5f) + Vector3.up * walkway;
            Vector3 onWall = deckPoint + toWall * 1.8f;
            result.Add(CastleKitRules.Link(wallCell, deckPoint, onWall, size - 2f * inset - 1f));
            return true;
        }

        // 땅에서 위로 한 줄로 선 모서리 기둥. 난간이 그 자리에서 기둥을 나눠 쓴다.
        static void Support(CastleKitSettings kit, Vector2Int owner, Vector3 point, float height, int face, List<CastleKitPlacement> result)
        {
            supportColumns.Add((new Vector2(point.x, point.z), point.y, point.y + height));
            Post(kit, owner, point, height, face, kit.RoomPostThickness, result);
        }

        // 바닥 가운데가 point인 세로 나무 기둥(높이 height m).
        static void Post(CastleKitSettings kit, Vector2Int owner, Vector3 point, float height, int face, float thickness,
            List<CastleKitPlacement> result)
        {
            if (height < 0.05f) return;
            result.Add(new CastleKitPlacement(CastleKitPiece.RoomPost, owner, point, CastleKitRules.FaceYaw(face), false,
                height / kit.RoomPostHeight, thickness, thickness));
        }

        /// <summary>
        /// a → b 가장자리를 따라 바닥 높이(a.y)에 선 난간: 기둥(약 2.4m마다), 기둥 가운데에서 끝나는 위 가로 나무, 떨어지지 않게 막는 얇은 충돌 판.
        /// 같은 자리 기둥은 한 번만 세운다(모서리에서 두 난간이 기둥 하나를 나눠 쓴다). 가로 나무는 기둥 모델(로컬 +y로 길다)을
        /// 로컬 z축으로 −90° 눕혀 로컬 +x(= a → b)로 놓는다.
        /// </summary>
        static void Rail(CastleKitSettings kit, WallAccessStairSettings stairs, Vector2Int owner, Vector3 a, Vector3 b,
            List<CastleKitPlacement> result)
        {
            Vector3 flat = b - a;
            flat.y = 0f;
            float length = flat.magnitude;
            if (length < 0.2f) return;
            Vector3 along = flat / length;
            float yaw = Mathf.Atan2(-along.z, along.x) * Mathf.Rad2Deg;
            float height = stairs.RailHeight;
            Vector3 middle = (a + b) * 0.5f + Vector3.up * (height * 0.5f);
            result.Add(new CastleKitPlacement(CastleKitPiece.RoomCollider, owner, middle, yaw, false, height, length, RailColliderThickness));
            int spans = Mathf.Max(1, Mathf.CeilToInt(length / RailSpan));
            for (int i = 0; i <= spans; i++)
            {
                Vector3 point = Vector3.Lerp(a, b, i / (float)spans);
                if (NearSupport(point, point.y + height + RailPostCap) || !railPosts.Add(Vector3Int.RoundToInt(point * 20f))) continue;
                result.Add(new CastleKitPlacement(CastleKitPiece.RoomPost, owner, point, 0f, false,
                    (height + RailPostCap) / kit.RoomPostHeight, RailPostThickness, RailPostThickness));
            }
            result.Add(new CastleKitPlacement(CastleKitPiece.RoomPost, owner, a + Vector3.up * height, yaw, false, length / kit.RoomPostHeight,
                RailBarThickness, RailBarThickness, -90f));
        }
        // 면 가장자리 점에서 안쪽으로 depth만큼, 양옆으로 halfWidth만큼의 사각형(x·z).
        static Rect Area(Vector3 edge, Vector3 inward, Vector3 across, float depth, float halfWidth)
        {
            Vector3 p = edge + across * halfWidth, q = edge - inward * depth - across * halfWidth;
            return Rect.MinMaxRect(Mathf.Min(p.x, q.x), Mathf.Min(p.z, q.z), Mathf.Max(p.x, q.x), Mathf.Max(p.z, q.z));
        }

        /// <summary>
        /// 윗면이 y인 마루: 충돌은 한 판, 외형은 바닥 조각(Floor_Wood_01, 널판이 로컬 z로 길다)을 x로 모듈 길이쯤씩 나눠 깐다.
        /// 널판 폭(x)은 성벽 통로 바닥과 거의 같은 배율로 두고, 좁은 띠는 널판 길이(z)만 줄인다
        /// (한 조각을 가로로 가늘게 늘리면 널판 무늬가 찌그러지고, 똑같이 줄이면 널판이 통로보다 가늘어진다, 사용자 보고 2026-11-30).
        /// </summary>
        static void Floor(Vector2Int owner, Rect area, float y, float thickness, List<CastleKitPlacement> result)
        {
            if (area.width < 0.01f || area.height < 0.01f) return;
            result.Add(CastleKitRules.Slab(owner, area, y, thickness));
            float module = PlankModule;
            int count = Mathf.Max(1, Mathf.RoundToInt(area.width / module));
            float step = area.width / count;
            for (int i = 0; i < count; i++)
                result.Add(CastleKitRules.FloorArea(owner, new Rect(area.xMin + step * i, area.yMin, step, area.height), y));
        }

        // 바닥 조각 한 장의 너비(킷 모듈, m). Add가 CastleKitRules.UseModule로 맞춘 값과 같다.
        static float PlankModule = 5f;
    }
}
