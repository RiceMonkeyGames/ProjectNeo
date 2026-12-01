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
        public void Turns_FollowNativeFlights_WithoutTheOldSingleCellLimit()
        {
            Assert.AreEqual(10f, WallAccessStairRules.MaxTurnRise(kit, stairs, 5f), 1e-4f);
            Assert.AreEqual(1, WallAccessStairRules.Turns(kit, stairs, 5f, -6f, 5f));
            Assert.AreEqual(2, WallAccessStairRules.Turns(kit, stairs, 5f, -15f, 5f));
            Assert.AreEqual(0, WallAccessStairRules.Turns(kit, stairs, 5f, 4.5f, 5f));
            Assert.AreEqual(0, WallAccessStairRules.Turns(kit, stairs, 5f, 6f, 5f));
            var zero = Track(WallAccessStairSettings.Create(new[] {2}, minRise: 0f));
            Assert.IsFalse(WallAccessStairRules.Add(kit, zero, new Vector2Int(2,0), 5f, 5f, 5f, 5f, placements));
        }

        [Test]
        public void Covers_BlocksTowersOnTheOwningWallCell_Only()
        {
            Assert.IsTrue(WallAccessStairRules.Covers(stairs, new Vector2Int(1, 0), new Vector2Int(2, 2)));
            Assert.IsFalse(WallAccessStairRules.Covers(stairs, new Vector2Int(3, 0), new Vector2Int(2, 2)));
            Assert.IsFalse(WallAccessStairRules.Covers(stairs, new Vector2Int(2, 1), new Vector2Int(2, 2)));
            Assert.IsFalse(WallAccessStairRules.Covers(null, new Vector2Int(2, 0), Vector2Int.one));
        }

        [TestCase(5f)]
        [TestCase(7.25f)]
        [TestCase(11f)]
        [TestCase(23.2f)]
        public void TexturedParts_KeepSourceRatios_AndDeckingStaysNativeSize(float rise)
        {
            Assert.IsTrue(WallAccessStairRules.Add(kit, stairs, new Vector2Int(2, 0), 5f, 5f-rise, 3f-rise, 5f, placements));
            foreach (var p in placements.Where(p => p.Piece != CastleKitPiece.RoomCollider && p.Piece != CastleKitPiece.RoomLink))
            {
                Assert.AreEqual(p.ScaleY, p.StretchX, 1e-5f, p.Piece + " x/y ratio");
                Assert.AreEqual(p.ScaleY, p.StretchZ, 1e-5f, p.Piece + " z/y ratio");
                Assert.Greater(p.ScaleY, 0f);
            }
            Assert.IsTrue(placements.Where(p => p.Piece == CastleKitPiece.Floor).All(p => Mathf.Approximately(p.ScaleY,1f)));
            Assert.IsTrue(placements.All(p => p.Cell == new Vector2Int(2, 0)), "Collapse must remove every part with its owning wall.");
            Assert.AreEqual(5f, placements.Where(p => p.Piece == CastleKitPiece.Floor).Max(p => p.Position.y), 1e-4f);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void Entrance_IsOnTheTownSide_WithFullLandingsAndOpenHeadroom(int face)
        {
            var settings=Track(WallAccessStairSettings.Create(new[] {2},0,face));
            var cell=new Vector2Int(2,0);
            var shape=new WallAccessStairLayout(kit,settings,cell,5f,-6f,5f);
            var low=new WallAccessStairLayout(kit,settings,cell,5f,0f,5f);
            Assert.AreEqual(5f,shape.Landing,1e-4f);
            Assert.AreEqual(10f,shape.Depth,1e-4f);
            Assert.AreEqual(shape.Entrance,low.Entrance,"Terrain sampling must not move when the rise changes.");
            Vector2Int inward=BattlementRules.Directions[face];
            Vector3 toTown=new Vector3(inward.x,0,inward.y);
            Assert.Greater(Vector3.Dot(shape.Point(shape.RunStart,shape.OuterLane,-6f)-shape.Point(shape.RunStart,shape.InnerLane,5f),toTown),4.9f);
            WallAccessStairRules.Add(kit,settings,cell,5f,-6f,-7f,5f,placements);
            Vector3 midpoint=shape.Point((shape.RunStart+shape.RunEnd)*0.5f,shape.OuterLane,0f);
            foreach(var floor in placements.Where(p=>p.Piece==CastleKitPiece.Floor))
            {
                var bounds=new Rect(floor.Position.x-kit.ModuleSize,floor.Position.z-kit.ModuleSize,kit.ModuleSize,kit.ModuleSize);
                Assert.IsFalse(bounds.Contains(new Vector2(midpoint.x,midpoint.z)),"Decks must leave the flight overhead open.");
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
