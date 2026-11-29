using NUnit.Framework;
using ProjectNeo.Morale;
using UnityEngine;

namespace ProjectNeo.Tests
{
    /// <summary>도망 지점: 가장 안쪽 성벽 줄에서 적 반대쪽으로 정한 거리(BUG-basin-rout-point).</summary>
    public class RoutPointRulesTests
    {
        [Test]
        public void SingleNorthWall_PointIsBehindTheWall()
        {
            // 분지 맵: 북쪽 성벽 한 줄(z 2.5)만 있다. 적은 +z에서 온다.
            Vector2 point = RoutPointRules.FlatPoint(new Vector2(10f, 2.5f), new Vector2(200f, 2.5f), Vector2.up, 20f);
            Assert.AreEqual(105f, point.x, 1e-4f);
            Assert.AreEqual(-17.5f, point.y, 1e-4f);
        }

        [Test]
        public void DeepWallBand_UsesInnermostRow()
        {
            Vector2 point = RoutPointRules.FlatPoint(new Vector2(0f, 2.5f), new Vector2(50f, 12.5f), Vector2.up, 10f);
            Assert.AreEqual(-7.5f, point.y, 1e-4f);
        }

        [Test]
        public void OtherOutward_MovesAlongThatAxis()
        {
            Vector2 point = RoutPointRules.FlatPoint(new Vector2(30f, 0f), new Vector2(30f, 60f), Vector2.left, 5f);
            Assert.AreEqual(35f, point.x, 1e-4f);
            Assert.AreEqual(30f, point.y, 1e-4f);
        }

        [Test]
        public void ZeroDirection_TreatedAsNorth_NegativeDistanceClamped()
        {
            Vector2 point = RoutPointRules.FlatPoint(new Vector2(0f, 4f), new Vector2(10f, 4f), Vector2.zero, -3f);
            Assert.AreEqual(new Vector2(5f, 4f), point);
        }
    }
}
