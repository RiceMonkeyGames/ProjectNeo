using NUnit.Framework;
using ProjectNeo.Siege;
using UnityEngine;

namespace ProjectNeo.Tests
{
    /// <summary>후퇴 목적지: 판 끝과 지금 자리보다 더 바깥 중 먼 쪽(BUG-basin-retreat-outward).</summary>
    public class SiegeRetreatRulesTests
    {
        const float Width = 60f, Depth = 90f, Margin = 1.5f, Distance = 10f;

        [Test]
        public void InsideGrid_GoesToOutwardEdge()
        {
            Vector3 point = SiegeRetreatRules.LocalPoint(new Vector3(20f, 3f, 30f), new Vector2Int(0, 1), Width, Depth, Margin, Distance);
            Assert.AreEqual(new Vector3(20f, 0f, Depth - Margin), point);
        }

        [Test]
        public void PastOutwardEdge_GoesFurtherOutFromCurrentPosition()
        {
            // 분지 맵: 판 끝(z 88.5)보다 35m 바깥에서 나온 적은 성 쪽으로 돌아가지 않는다.
            Vector3 point = SiegeRetreatRules.LocalPoint(new Vector3(20f, 0f, 125f), new Vector2Int(0, 1), Width, Depth, Margin, Distance);
            Assert.AreEqual(new Vector3(20f, 0f, 135f), point);
        }

        [Test]
        public void NearEdge_TakesFartherOfEdgeAndStep()
        {
            Vector3 point = SiegeRetreatRules.LocalPoint(new Vector3(20f, 0f, 85f), new Vector2Int(0, 1), Width, Depth, Margin, Distance);
            Assert.AreEqual(95f, point.z, 1e-4f);
        }

        [TestCase(1, 0, 70f, 0f)]
        [TestCase(-1, 0, -20f, 0f)]
        [TestCase(0, -1, 0f, -30f)]
        public void OtherDirections_MoveAlongTheirAxisOnly(int dx, int dy, float expectedX, float expectedZ)
        {
            // 판 밖 바깥쪽 자리에서 시작: x>0이면 x 60, x<0이면 x -10, z<0이면 z -20.
            Vector3 start = new Vector3(dx > 0 ? 60f : dx < 0 ? -10f : 0f, 0f, dy < 0 ? -20f : 0f);
            Vector3 point = SiegeRetreatRules.LocalPoint(start, new Vector2Int(dx, dy), Width, Depth, Margin, Distance);
            Assert.AreEqual(expectedX, point.x, 1e-4f);
            Assert.AreEqual(expectedZ, point.z, 1e-4f);
        }

        [Test]
        public void NegativeDistance_ActsAsEdgeOnly()
        {
            Vector3 point = SiegeRetreatRules.LocalPoint(new Vector3(20f, 0f, 125f), new Vector2Int(0, 1), Width, Depth, Margin, -5f);
            Assert.AreEqual(125f, point.z, 1e-4f);
        }
    }
}
