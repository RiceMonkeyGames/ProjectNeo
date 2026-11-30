using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProjectNeo.Walls;
using UnityEngine;

namespace ProjectNeo.Tests
{
    /// <summary>
    /// SIEGE-44 성벽 뒤 고정 계단과 뛰어내릴 가장자리 규칙(사용자 결정 2026-11-30).
    /// 6×4 분지 격자(성은 격자 남쪽 끝 뒤), 성벽은 맨 안쪽 줄(z 0)의 x 1~4, 높이 5m.
    /// </summary>
    public class WallAccessStairRulesTests
    {
        const int South = 2;
        readonly List<Object> assets = new List<Object>();
        readonly List<CastleKitPlacement> placements = new List<CastleKitPlacement>();
        readonly List<WallDropEdge> edges = new List<WallDropEdge>();
        readonly HashSet<Vector2Int> outside = new HashSet<Vector2Int>();
        BuildGridDefinition grid;
        BuildPieceDefinition wall;
        BuildLayout layout;
        CastleKitSettings kit;
        WallAccessStairSettings stairs;
        T Track<T>(T value) where T : Object { assets.Add(value); return value; }

        [SetUp]
        public void SetUp()
        {
            grid = Track(BuildGridDefinition.Create(6, 4, 5f, 4, castleBehindSouthEdge: true, blockedSideCells: 1));
            wall = Track(BuildPieceDefinition.Create(BuildPieceKind.Wall, "wall", Vector2Int.one, 5f));
            kit = Track(CastleKitSettings.Create());
            stairs = Track(WallAccessStairSettings.Create(new[] { 2 }, 0, South));
            layout = new BuildLayout(grid);
            placements.Clear();
            for (int x = 1; x <= 4; x++) Assert.IsTrue(layout.TryPlace(wall, new Vector2Int(x, 0), 0, out _), $"wall at {x},0");
        }

        [TearDown]
        public void TearDown() { foreach (Object asset in assets) Object.DestroyImmediate(asset); assets.Clear(); }

        [Test]
        public void StairCell_IsTheCellBehindTheWall_OnTheInsideFace()
        {
            Assert.AreEqual(new Vector2Int(2, -1), WallAccessStairRules.StairCell(stairs, 2));
        }

        [Test]
        public void TryWalkway_NeedsAFinishedStandingWall_NotBreachedThisBattle()
        {
            Assert.IsTrue(WallAccessStairRules.TryWalkway(layout, null, null, new Vector2Int(2, 0), out float walkway));
            Assert.AreEqual(5f, walkway, 1e-4f);
            Assert.IsFalse(WallAccessStairRules.TryWalkway(layout, null, null, new Vector2Int(5, 0), out _), "성벽이 없는 칸");
            var breaches = new Dictionary<Vector2Int, int> { [new Vector2Int(2, 0)] = 0 };
            Assert.IsFalse(WallAccessStairRules.TryWalkway(layout, null, breaches, new Vector2Int(2, 0), out _), "무너진 칸에는 계단을 두지 않는다");
            int id = layout.Top(new Vector2Int(2, 0)).Id;
            Assert.IsFalse(WallAccessStairRules.TryWalkway(layout, new HashSet<int> { id }, null, new Vector2Int(2, 0), out _), "짓는 중인 성벽");
        }

        [Test]
        public void Turns_UseTheFewestSwitchbacksThatFitTheCell_AndSkipTinyRises()
        {
            // 5m 칸, 가장자리 0.1m, 층참 1.5m: 한 벌이 오를 수 있는 높이는 2 × (4.8 − 1.5 − 0.8) = 5m.
            Assert.AreEqual(5f, WallAccessStairRules.MaxTurnRise(kit, stairs, 5f), 1e-4f);
            Assert.AreEqual(1, WallAccessStairRules.Turns(kit, stairs, 5f, 0f, 5f));
            Assert.AreEqual(2, WallAccessStairRules.Turns(kit, stairs, 5f, -2.25f, 5f));
            Assert.AreEqual(3, WallAccessStairRules.Turns(kit, stairs, 5f, -6f, 5f), "11m는 세 벌");
            Assert.AreEqual(0, WallAccessStairRules.Turns(kit, stairs, 5f, 4.5f, 5f), "1m보다 낮은 단차");
            Assert.AreEqual(0, WallAccessStairRules.Turns(kit, stairs, 5f, 6f, 5f), "땅이 통로보다 높다");
        }

        [Test]
        public void Covers_BlocksTowersOnStairWallCells_Only()
        {
            Assert.IsTrue(WallAccessStairRules.Covers(stairs, new Vector2Int(1, 0), new Vector2Int(2, 2)), "x 1~2를 덮는 망루");
            Assert.IsTrue(WallAccessStairRules.Covers(stairs, new Vector2Int(2, 0), new Vector2Int(2, 2)));
            Assert.IsFalse(WallAccessStairRules.Covers(stairs, new Vector2Int(3, 0), new Vector2Int(2, 2)), "계단 칸(x 2)을 비켜 간다");
            Assert.IsFalse(WallAccessStairRules.Covers(stairs, new Vector2Int(2, 1), new Vector2Int(2, 2)), "성벽 줄(z 0)을 덮지 않는다");
            Assert.IsFalse(WallAccessStairRules.Covers(null, new Vector2Int(2, 0), Vector2Int.one));
        }

        [Test]
        public void Add_LeavesTheSpaceAboveFlightsAndLandingsOpen_AndTilesFloorsWithoutStretching()
        {
            Assert.IsTrue(WallAccessStairRules.Add(kit, stairs, new Vector2Int(2, 0), 5f, -6f, -6f, 5f, placements));
            const float module = 5f, storey = 11f / 3f;
            foreach (CastleKitPlacement p in placements.Where(p => p.Piece == CastleKitPiece.Floor))
            {
                float width = p.StretchX * module, depth = p.StretchZ * module;
                bool ground = Mathf.Approximately(p.Position.y, -6f);
                bool landing = Enumerable.Range(0, 3).Any(k => Mathf.Abs(p.Position.y - (-6f + storey * (k + 0.5f))) < 1e-3f);
                // 널판 폭(x)은 통로 바닥과 같은 배율(약 1), 좁은 띠는 널판 길이(z)만 줄인다.
                Assert.That(p.StretchX, Is.InRange(0.8f, 1.25f), $"널판 폭이 바뀌었다: {width:0.00} × {depth:0.00} @ y {p.Position.y:0.00}");
                Assert.That(p.StretchZ, Is.InRange(0.05f, 1.01f));

                // 그 밖의 마루(벌 꼭대기)는 성벽 쪽 띠(성벽 면 z 0에서 약 1.6m 안)에만 있다.
                if (!ground && !landing)
                    Assert.Greater(p.Position.z - depth, -2f, $"y {p.Position.y:0.00}의 마루가 계단·층참 위를 덮는다");
            }
        }

        [Test]
        public void Add_BuildsSwitchbacksBehindTheWall_TiedToTheWallCell_UpToTheWalkway()
        {
            Assert.IsTrue(WallAccessStairRules.Add(kit, stairs, new Vector2Int(2, 0), 5f, -2f, -2f, 5f, placements));
            Assert.IsTrue(placements.All(p => p.Cell == new Vector2Int(2, 0)), "계단 조각은 성벽 칸에 묶여 함께 무너진다");
            Assert.AreEqual(4, placements.Count(p => p.Piece == CastleKitPiece.RoomStairs), "7m는 두 벌(계단 넷)");
            // 계단·마루는 성벽 뒤 칸(z −5 ~ 0) 안에 선다. 통로로 건너는 길찾기 연결만 성벽 칸으로 넘어간다.
            foreach (CastleKitPlacement p in placements.Where(p => p.Piece != CastleKitPiece.RoomLink))
                Assert.That(p.Position.z, Is.InRange(-5.01f, 0.01f), p.Piece + " z");
            float topDeck = placements.Where(p => p.Piece == CastleKitPiece.Floor).Max(p => p.Position.y);
            Assert.AreEqual(5f, topDeck, 1e-3f, "맨 위 마루가 통로 높이");
            float lowest = placements.Where(p => p.Piece == CastleKitPiece.Floor).Min(p => p.Position.y);
            Assert.AreEqual(-2f, lowest, 1e-3f, "땅 마루가 땅 높이");
            CastleKitPlacement link = placements.Last(p => p.Piece == CastleKitPiece.RoomLink);
            Assert.AreEqual(5f, link.Position.y, 1e-3f);
            Assert.Greater(link.Position.z, -1.5f, "마루와 통로 사이 이음새를 건넌다");
        }

        [Test]
        public void Add_PostsReachTheLowestGround_AndRailsGuardLandingsAndDecks()
        {
            Assert.IsTrue(WallAccessStairRules.Add(kit, stairs, new Vector2Int(2, 0), 5f, -2f, -3f, 5f, placements));
            float rail = stairs.RailHeight;
            var supports = placements.Where(p => p.Piece == CastleKitPiece.RoomPost && Mathf.Approximately(p.Tilt, 0f)
                && !Mathf.Approximately(p.StretchX, 0.6f)).ToList();
            Assert.IsNotEmpty(supports);
            foreach (CastleKitPlacement post in supports)
                Assert.AreEqual(-3f, post.Position.y, 1e-3f, "받침 기둥은 모두 가장 낮은 땅에서 선다(떠 있지 않다)");
            var rails = placements.Where(p => p.Piece == CastleKitPiece.RoomCollider && Mathf.Approximately(p.ScaleY, rail)).ToList();
            // 두 벌 × (층참 넷 + 마루 띠 셋)
            Assert.AreEqual(14, rails.Count, "층참 바깥·양옆·안쪽, 마루 띠 양옆·안쪽 난간");
            Assert.AreEqual(rails.Count, placements.Count(p => p.Piece == CastleKitPiece.RoomPost && Mathf.Approximately(p.Tilt, -90f)),
                "난간마다 가로 나무 하나");
            // 난간 기둥은 난간 전용 굵기(0.6)로 세운다(받침 기둥·다리는 기둥 모델 굵기).
            var railPosts = placements.Where(p => p.Piece == CastleKitPiece.RoomPost && Mathf.Approximately(p.Tilt, 0f)
                && Mathf.Approximately(p.StretchX, 0.6f)).Select(p => Vector3Int.RoundToInt(p.Position * 20f)).ToList();
            Assert.IsNotEmpty(railPosts);
            Assert.AreEqual(railPosts.Count, railPosts.Distinct().Count(), "모서리에서 만나는 난간은 기둥 하나를 나눠 쓴다(겹친 기둥 없음)");
            // 난간 기둥 높이 범위와 겹치는 받침 기둥이 바로 옆(0.3m 안)에 따로 서 있으면 두 기둥이 붙어 보인다.
            foreach (Vector3Int key in railPosts)
            {
                Vector3 spot = (Vector3)key / 20f;
                Assert.IsFalse(supports.Any(s => new Vector2(s.Position.x - spot.x, s.Position.z - spot.z).magnitude < 0.3f
                    && s.Position.y < spot.y + rail && s.Position.y + s.ScaleY * kit.RoomPostHeight > spot.y + 0.01f),
                    $"난간 기둥이 받침 기둥 옆에 따로 서 있다: {spot}");
            }
        }

        [Test]
        public void DropEdges_AreTheInsideFacesOfStandingWalls_OnTheTownSide()
        {
            BattlementRules.CollectOutside(layout, grid, outside);
            WallDropRules.Collect(layout, grid, outside, null, edges);
            Assert.AreEqual(4, edges.Count, "성벽 넷의 남쪽(성 안쪽) 면만");
            Assert.IsTrue(edges.All(e => e.Face == South && e.Cell.y == 0 && Mathf.Approximately(e.Top, 5f)));
        }

        [Test]
        public void DropEdges_SkipLowWalls_AndUnfinishedTops()
        {
            BuildPieceDefinition low = Track(BuildPieceDefinition.Create(BuildPieceKind.Wall, "low", Vector2Int.one, 0.5f));
            var flat = new BuildLayout(grid);
            Assert.IsTrue(flat.TryPlace(low, new Vector2Int(1, 0), 0, out _));
            Assert.IsTrue(flat.TryPlace(wall, new Vector2Int(2, 0), 0, out BuildPlacement building));
            BattlementRules.CollectOutside(flat, grid, outside);
            WallDropRules.Collect(flat, grid, outside, new HashSet<int> { building.Id }, edges);
            Assert.AreEqual(0, edges.Count);
        }
    }
}
