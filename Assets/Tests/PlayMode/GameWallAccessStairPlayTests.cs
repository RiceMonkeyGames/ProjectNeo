using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectNeo.Combat;
using ProjectNeo.Flow;
using ProjectNeo.Walls;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNeo.Tests
{
    /// <summary>
    /// SIEGE-44 성벽 뒤 고정 계단(사용자 결정 2026-11-30): 성 안쪽 땅에서 성벽 통로까지 길이 이어지고,
    /// 계단이 붙은 성벽 칸이 무너지면 그 계단도 사라진다.
    /// </summary>
    public class GameWallAccessStairPlayTests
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
            Assert.IsNotNull(dresser.AccessStairs, "Game 성에는 성벽 뒤 고정 계단 설정이 있어야 한다(SIEGE-44).");
            while (world.IsRebuilding) yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            while (SceneSwitcher.IsLoading) yield return null;
            Scene empty = SceneManager.CreateScene("GameWallAccessStairCleanup" + cleanup++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                if (SceneManager.GetSceneAt(i) != empty) yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneAt(i));
            GameSession.Reset(); Time.captureDeltaTime = capture;
        }

        float Size => world.Grid.CellSize;

        // 계단 자리에서 성 안쪽으로 몇 m 더 들어간 땅 위 길찾기 점.
        Vector3 TownPoint(int column)
        {
            WallAccessStairSettings stairs = dresser.AccessStairs;
            Vector2Int cell = WallAccessStairRules.StairCell(stairs, column);
            Vector2Int inward = BattlementRules.Directions[stairs.InwardFace];
            Vector3 castle = new Vector3((cell.x + 0.5f) * Size, 0f, (cell.y + 0.5f) * Size) + new Vector3(inward.x, 0f, inward.y) * (Size + 2f);
            return Sample(castle, 40f);
        }

        // 그 성벽 칸 통로 가운데의 길찾기 점.
        Vector3 WallTopPoint(int column)
        {
            var wallCell = new Vector2Int(column, dresser.AccessStairs.WallRow);
            Assert.IsTrue(WallAccessStairRules.TryWalkway(world.Layout, null, null, wallCell, out float walkway), "계단 칸의 성벽이 서 있어야 한다.");
            return Sample(new Vector3((column + 0.5f) * Size, walkway, (dresser.AccessStairs.WallRow + 0.5f) * Size), 1.5f);
        }

        Vector3 Sample(Vector3 castle, float range)
        {
            Vector3 point = world.transform.TransformPoint(castle);
            Assert.IsTrue(NavMesh.SamplePosition(point, out NavMeshHit hit, range, NavMesh.AllAreas), "길찾기 메시 점을 찾지 못했다: " + point);
            return hit.position;
        }

        [UnityTest]
        public IEnumerator 성_안쪽_땅에서_계단마다_성벽_통로까지_길이_이어진다()
        {
            yield return null;
            foreach (int column in dresser.AccessStairs.Columns)
            {
                var path = new NavMeshPath();
                Vector3 from = TownPoint(column), to = WallTopPoint(column);
                Assert.IsTrue(NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path), "칸 " + column + ": 길을 계산하지 못했다.");
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, "칸 " + column + ": 성 안쪽 땅에서 성벽 통로까지 길이 끊겼다.");
                Assert.That(path.corners.Last().y, Is.EqualTo(to.y).Within(0.3f), "칸 " + column + ": 성벽 통로 높이에 닿아야 한다.");
            }
        }

        [UnityTest]
        public IEnumerator 계단이_붙은_성벽이_무너지면_계단도_사라진다()
        {
            yield return null;
            int column = dresser.AccessStairs.Columns[0];
            var wallCell = new Vector2Int(column, dresser.AccessStairs.WallRow);
            Assert.IsTrue(HasStairs(wallCell), "무너지기 전에는 그 성벽 칸에 계단이 있어야 한다.");
            int other = dresser.AccessStairs.Columns[1];
            PlacedStructure piece = world.Structures.First(p => p.Placement.Cell == wallCell);
            world.Collapse(piece);
            yield return null; yield return null;
            while (world.IsRebuilding) yield return null;
            Assert.IsFalse(HasStairs(wallCell), "무너진 성벽 칸의 계단은 함께 사라져야 한다.");
            Assert.IsTrue(HasStairs(new Vector2Int(other, dresser.AccessStairs.WallRow)), "다른 성벽 칸의 계단은 남아야 한다.");
        }

        [UnityTest]
        public IEnumerator 내려갈_계단이_없는_성벽_위_아군은_성_안쪽으로_뛰어내린다()
        {
            yield return null;
            WallAccessStairSettings stairs = dresser.AccessStairs;
            // 성문 동쪽의 평평한 구간(뒤가 강가가 아닌 곳). 성문탑 쪽 계단 칸도 해체하므로 성문탑으로도 이어지지 않는다.
            int left = stairs.Columns[3], right = stairs.Columns[4];
            var economy = Object.FindAnyObjectByType<GameBuildEconomy>();
            GameSession.Flow.Run.State.Wallet.AddGold(1000);
            // 양쪽 계단 칸 성벽을 해체하면 그 사이 통로에는 계단도 성문탑도 없다.
            foreach (int column in new[] { left, right })
                Assert.IsTrue(economy.Dismantle(world.Structures.First(p => p.Placement.Cell == new Vector2Int(column, stairs.WallRow))),
                    "칸 " + column + " 성벽을 해체할 수 있어야 한다.");
            yield return null; yield return null;
            while (world.IsRebuilding || world.RebuildPending) yield return null;

            UnitCombatAI unit = Object.FindObjectsByType<UnitCombatAI>(FindObjectsInactive.Exclude)
                .First(ai => ai.Actor.Team == ProjectNeo.Combat.CombatTeam.Allied && ai.GetComponent<UnitFallController>() != null);
            var agent = unit.GetComponent<NavMeshAgent>();
            var fall = unit.GetComponent<UnitFallController>();
            int middle = (left + right) / 2;
            Assert.IsTrue(agent.Warp(WallTopPoint(middle)), "아군을 성벽 위에 올려야 한다.");
            float health = unit.Actor.Health.Current;
            Vector3 town = TownPoint(middle);
            unit.SetDirective(UnitDirective.Move, town);

            var stranded = new NavMeshPath();
            Assert.IsFalse(NavMesh.CalculatePath(agent.nextPosition, town, NavMesh.AllAreas, stranded)
                && stranded.status == NavMeshPathStatus.PathComplete, "시험 전제: 그 통로에서 성 안쪽 땅까지 걸어서 갈 길이 없어야 한다.");

            for (int frame = 0; frame < 900 && fall.LastFallDamage <= 0f; frame++) yield return null;
            for (int frame = 0; frame < 120 && fall.IsFalling; frame++) yield return null;
            Assert.Greater(fall.LastFallDamage, 0f, "내려갈 길이 없으면 뛰어내려 낙하 피해를 받아야 한다.");
            Assert.Less(unit.Actor.Health.Current, health);
            Assert.Less(world.transform.InverseTransformPoint(unit.transform.position).y, WallDropRules.MinHeight, "성 안쪽 땅에 내려와야 한다.");
        }

        [UnityTest]
        public IEnumerator 계단이_남아_있으면_성벽_위_아군은_뛰어내리지_않고_계단으로_내려온다()
        {
            yield return null;
            UnitCombatAI unit = Object.FindObjectsByType<UnitCombatAI>(FindObjectsInactive.Exclude)
                .First(ai => ai.Actor.Team == CombatTeam.Allied && ai.GetComponent<UnitFallController>() != null);
            var agent = unit.GetComponent<NavMeshAgent>();
            var fall = unit.GetComponent<UnitFallController>();
            int column = dresser.AccessStairs.Columns[4];
            Assert.IsTrue(agent.Warp(WallTopPoint(column - 2)), "아군을 성벽 위에 올려야 한다.");
            Vector3 town = TownPoint(column);
            unit.SetDirective(UnitDirective.Move, town);
            for (int frame = 0; frame < 900; frame++)
            {
                if ((unit.transform.position - town).sqrMagnitude < 2f * 2f) break;
                yield return null;
            }
            Assert.AreEqual(0f, fall.LastFallDamage, "계단이 있으면 뛰어내리지 않는다.");
            Assert.Less(Vector3.Distance(unit.transform.position, town), 2f, "계단으로 내려와 목적지에 닿아야 한다.");
        }

        [UnityTest]
        public IEnumerator 계단_칸을_덮는_자리에는_망루를_놓지_못한다()
        {
            yield return null;
            BuildPieceDefinition tower = Object.FindObjectsByType<ProjectNeo.UI.ConstructionHud>(FindObjectsInactive.Include)
                .Select(hud => hud.Tower).FirstOrDefault(piece => piece != null);
            Assert.IsNotNull(tower);
            CastleTierTestSupport.Raise(CastleTierTestSupport.Bastions);
            int row = dresser.AccessStairs.WallRow;
            foreach (int column in dresser.AccessStairs.Columns)
            {
                Assert.AreEqual(PlacementIssue.AccessStairs, world.CheckPlacement(tower, new Vector2Int(column, row), 0), "칸 " + column);
                Assert.AreEqual(PlacementIssue.AccessStairs, world.CheckPlacement(tower, new Vector2Int(column - 1, row), 0), "칸 " + (column - 1));
            }
            Assert.IsTrue(Enumerable.Range(1, world.Grid.Width - 3).Any(x => world.CheckPlacement(tower, new Vector2Int(x, row), 0) == PlacementIssue.None),
                "계단 칸을 비켜 가면 망루를 놓을 수 있어야 한다.");
        }

        [UnityTest]
        public IEnumerator 계단이_붙은_성벽을_높이면_계단도_새_통로_높이까지_오른다()
        {
            yield return null;
            // 양옆 칸에 2층 문루(성문 칸)가 있을 수 있어 3층까지 여는 5등급으로 올린다(SIEGE-28).
            CastleTierTestSupport.Raise(CastleTierTestSupport.ThreeStoreys);
            int column = dresser.AccessStairs.Columns[3];
            var wallCell = new Vector2Int(column, dresser.AccessStairs.WallRow);
            BuildPieceDefinition wall = world.Layout.Top(wallCell).Definition;
            Assert.IsTrue(WallAccessStairRules.TryWalkway(world.Layout, null, null, wallCell, out float before));
            // 골짜기 규칙 때문에 이웃 칸도 함께 높여야 할 수 있어, 그 칸과 양옆을 한 층씩 올린다.
            foreach (int x in new[] { column - 1, column, column + 1 })
                Assert.IsTrue(world.TryPlace(wall, new Vector2Int(x, wallCell.y), 0, out PlacedStructure _), "칸 " + x + "에 한 층 더");
            yield return null; yield return null;
            while (world.IsRebuilding || world.RebuildPending) yield return null;
            Assert.IsTrue(WallAccessStairRules.TryWalkway(world.Layout, null, null, wallCell, out float after));
            Assert.AreEqual(before + wall.Height, after, 0.01f);
            Assert.IsTrue(HasStairs(wallCell), "높인 성벽에도 계단이 있어야 한다.");
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(TownPoint(column), WallTopPoint(column), NavMesh.AllAreas, path));
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, "높인 통로까지 계단으로 올라가야 한다.");
        }

        bool HasStairs(Vector2Int wallCell)
        {
            GameObject root = dresser.CellRoot(wallCell);
            return root != null && root.GetComponentsInChildren<Transform>(true).Any(t => t.name == CastleKitPiece.RoomStairs.ToString());
        }
    }
}
