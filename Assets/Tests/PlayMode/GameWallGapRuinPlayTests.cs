using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectNeo.Flow;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>
    /// SIEGE-45 빈 성벽 칸 잔해(사용자 결정 2026-11-30): 북쪽 성벽 줄 칸이 땅까지 비면(해체든 무너짐이든)
    /// 구멍 대신 돌바닥과 무너진 성벽 잔해가 놓이고, 걸어 다닐 수 있으며, 그 칸에 다시 지으면 잔해가 사라진다.
    /// </summary>
    [Category(PlayModeCategories.GameScene)]
    public class GameWallGapRuinPlayTests
    {
        static int cleanup;
        ConstructionWorld world;
        CastleKitDresser dresser;
        float capture;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 30f;
            GameSession.Reset();
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null; yield return null;
            world = Object.FindAnyObjectByType<ConstructionWorld>();
            dresser = world.GetComponent<CastleKitDresser>();
            while (world.IsRebuilding) yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("GameWallGapRuinCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
            GameSession.Reset(); Time.captureDeltaTime = capture;
        }

        // 성문·성벽 뒤 고정 계단 칸에서 떨어진, 한 층짜리 성벽 칸(양옆도 성벽).
        Vector2Int PlainWallCell()
        {
            int row = dresser.AccessStairs != null ? dresser.AccessStairs.WallRow : 0;
            int[] stairs = dresser.AccessStairs != null ? dresser.AccessStairs.Columns.ToArray() : new int[0];
            for (int x = 3; x < world.Grid.Width - 3; x++)
            {
                if (stairs.Any(column => Mathf.Abs(column - x) <= 1)) continue;
                bool plain = true;
                for (int dx = -1; dx <= 1 && plain; dx++)
                {
                    BuildPlacement top = world.Layout.Top(new Vector2Int(x + dx, row));
                    plain = top != null && top.Definition.Kind == BuildPieceKind.Wall && top.Level == 0;
                }
                if (plain) return new Vector2Int(x, row);
            }
            Assert.Fail("성문·계단에서 떨어진 한 층 성벽 칸이 없다.");
            return default;
        }

        bool Has(Vector2Int cell, CastleKitPiece piece)
        {
            GameObject root = dresser.CellRoot(cell);
            return root != null && root.GetComponentsInChildren<Transform>(true).Any(t => t.name == piece.ToString());
        }

        IEnumerator Settle()
        {
            yield return null; yield return null;
            while (world.IsRebuilding || world.RebuildPending) yield return null;
        }

        [UnityTest]
        public IEnumerator 해체한_성벽_칸에는_돌바닥과_잔해가_놓이고_다시_지으면_사라진다()
        {
            yield return null;
            Vector2Int cell = PlainWallCell();
            BuildPieceDefinition wall = world.Layout.Top(cell).Definition;
            Assert.IsFalse(Has(cell, CastleKitPiece.RuinFloor), "서 있는 성벽 칸에는 잔해 바닥이 없어야 한다.");

            var economy = Object.FindAnyObjectByType<GameBuildEconomy>();
            GameSession.Flow.Run.State.Wallet.AddGold(1000);
            Assert.IsTrue(economy.Dismantle(world.Structures.First(p => p.Placement.Cell == cell)), "성벽 칸을 해체할 수 있어야 한다.");
            yield return Settle();

            Assert.IsTrue(Has(cell, CastleKitPiece.RuinFloor), "해체한 칸에는 돌바닥이 깔려야 한다.");
            Assert.IsTrue(Has(cell, CastleKitPiece.RubblePile), "해체한 칸에는 무너진 성벽과 같은 돌무더기가 놓여야 한다.");
            Assert.IsTrue(Has(cell, CastleKitPiece.RubbleTop), "양옆 성벽 끝에는 무너진 단면이 붙어야 한다.");

            // 칸 가운데 땅은 걸어 다닐 수 있다.
            Vector3 center = world.transform.TransformPoint(new Vector3((cell.x + 0.5f) * world.Grid.CellSize, 0f,
                (cell.y + 0.5f) * world.Grid.CellSize));
            Assert.IsTrue(NavMesh.SamplePosition(center, out NavMeshHit hit, 1f, NavMesh.AllAreas), "빈 칸 땅에 길찾기 메시가 있어야 한다.");
            Assert.Less(Mathf.Abs(hit.position.y - center.y), 0.5f, "길찾기 메시는 칸 땅 높이여야 한다.");

            Assert.AreEqual(PlacementIssue.None, world.CheckPlacement(wall, cell, 0), "잔해는 다시 짓기를 막지 않아야 한다.");
            Assert.IsTrue(world.TryPlace(wall, cell, 0, out PlacedStructure _), "빈 칸에 성벽을 다시 지을 수 있어야 한다.");
            yield return Settle();
            Assert.IsFalse(Has(cell, CastleKitPiece.RuinFloor), "다시 지은 칸의 잔해 바닥은 사라져야 한다.");
            Assert.IsFalse(Has(cell, CastleKitPiece.RubblePile), "다시 지은 칸의 돌무더기는 사라져야 한다.");
        }

        [UnityTest]
        public IEnumerator 전투에서_무너진_성벽_칸에도_돌바닥이_깔린다()
        {
            yield return null;
            Vector2Int cell = PlainWallCell();
            world.Collapse(world.Structures.First(p => p.Placement.Cell == cell));
            yield return Settle();
            Assert.IsTrue(Has(cell, CastleKitPiece.RuinFloor), "무너진 칸에도 돌바닥이 깔려야 한다.");
            Assert.IsTrue(Has(cell, CastleKitPiece.RubblePile));
        }
    }
}
