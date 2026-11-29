using System.Linq;
using NUnit.Framework;
using ProjectNeo.Walls;
using UnityEngine;

namespace ProjectNeo.Tests
{
    /// <summary>
    /// Game 씬 건설 테스트가 성벽 한 칸을 새로 지을 빈 칸을 찾는다(QA-basin-build-cell-tests).
    /// 분지 맵 북쪽 성벽 띠(SIEGE-40)처럼 판 크기가 바뀌어도 판 전체에서 찾는다.
    /// </summary>
    static class GameBuildCellFinder
    {
        /// <summary>
        /// 아무것도 없고 바로 지을 수 있으며 유닛과 6m 넘게 떨어진 칸. <paramref name="taken"/> 둘레 한 칸 안은 건너뛴다.
        /// 유닛과 겹쳐 지으면 유닛이 위로 올라가 철거가 막히므로 유닛에서 떨어진 칸을 쓴다.
        /// </summary>
        public static Vector2Int FreeWallCell(ConstructionWorld world, BuildPieceDefinition wall, params Vector2Int[] taken)
        {
            for (int z = 0; z < world.Grid.Depth; z++)
                for (int x = 0; x < world.Grid.Width; x++)
                {
                    var cell = new Vector2Int(x, z);
                    if (taken.Any(used => Mathf.Abs(used.x - x) < 2 && Mathf.Abs(used.y - z) < 2)) continue;
                    if (world.Layout.ColumnHeight(cell) != 0 || world.CheckPlacement(wall, cell, 0) != PlacementIssue.None) continue;
                    Vector3 center = world.WorldCenter(wall, cell, 0);
                    if (ProjectNeo.Combat.CharacterActor.ActiveActors.Any(actor => Vector3.Distance(actor.transform.position, center) < 6f)) continue;
                    return cell;
                }
            Assert.Fail("빈 칸이 없다.");
            return default;
        }
    }
}
