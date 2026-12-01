using NUnit.Framework;
using ProjectNeo.Flow;
using ProjectNeo.UI;

namespace ProjectNeo.Tests
{
    public sealed class MinimapRulesTests
    {
        [TestCase(10f, 20f, 0f, 0f)]
        [TestCase(60f, 20f, 50f, 0f)]
        [TestCase(10f, 70f, 0f, 50f)]
        [TestCase(-40f, -30f, -50f, -50f)]
        public void ProjectsEastRightAndNorthUpAroundPlayer(float x, float z, float expectedX, float expectedY)
        {
            Assert.IsTrue(MinimapRules.TryProject(x, z, 10, 20, 100, 100, 5, out float px, out float py));
            Assert.That(px, Is.EqualTo(expectedX).Within(0.001));
            Assert.That(py, Is.EqualTo(expectedY).Within(0.001));
        }

        [Test]
        public void SquareBoundaryIncludesCornersAndKeepsIconInsideEdge()
        {
            Assert.IsTrue(MinimapRules.TryProject(80, 80, 0, 0, 100, 100, 5, out _, out _));
            Assert.IsFalse(MinimapRules.TryProject(96, 0, 0, 0, 100, 100, 5, out _, out _));
            Assert.IsTrue(MinimapRules.TryProject(95, 0, 0, 0, 100, 100, 5, out _, out _));
        }

        [TestCase(0f)] [TestCase(-1f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)]
        public void RejectsInvalidScale(float radius) => Assert.IsFalse(MinimapRules.TryProject(0, 0, 0, 0, radius, 100, 5, out _, out _));

        [Test]
        public void RejectsInvalidPositionsAndPadding()
        {
            Assert.IsFalse(MinimapRules.TryProject(float.NaN, 0, 0, 0, 100, 100, 5, out _, out _));
            Assert.IsFalse(MinimapRules.TryProject(0, float.PositiveInfinity, 0, 0, 100, 100, 5, out _, out _));
            Assert.IsFalse(MinimapRules.TryProject(0, 0, 0, 0, 100, 100, 100, out _, out _));
            Assert.IsFalse(MinimapRules.TryProject(0, 0, 0, 0, 100, 100, -1, out _, out _));
        }

        [TestCase(MinimapMarkerKind.Player)] [TestCase(MinimapMarkerKind.Squad)]
        [TestCase(MinimapMarkerKind.Facility)] [TestCase(MinimapMarkerKind.Gate)]
        public void SharedMarkersAppearInPreparationAndBattle(MinimapMarkerKind kind)
        {
            Assert.IsTrue(MinimapRules.Visible(kind, GamePhase.Preparation, true, true));
            Assert.IsTrue(MinimapRules.Visible(kind, GamePhase.Battle, true, true));
        }

        [TestCase(MinimapMarkerKind.Enemy)] [TestCase(MinimapMarkerKind.Ladder)]
        public void HostileMarkersNeverRevealPreparationUnits(MinimapMarkerKind kind)
        {
            Assert.IsFalse(MinimapRules.Visible(kind, GamePhase.Preparation, true, true));
            Assert.IsTrue(MinimapRules.Visible(kind, GamePhase.Battle, true, true));
            Assert.IsFalse(MinimapRules.Visible(kind, GamePhase.Battle, false, true));
            Assert.IsFalse(MinimapRules.Visible(kind, GamePhase.Battle, true, false));
        }

        [TestCase(GamePhase.Title)] [TestCase(GamePhase.Reward)]
        [TestCase(GamePhase.RunResult)] [TestCase(GamePhase.Ending)]
        public void ResultsAndTitleHideAllMarkers(GamePhase phase)
        {
            foreach (MinimapMarkerKind kind in System.Enum.GetValues(typeof(MinimapMarkerKind)))
                Assert.IsFalse(MinimapRules.Visible(kind, phase, true, true));
        }

        [Test]
        public void ZoomChangesScaleAndStopsAtBothEnds()
        {
            Assert.AreEqual(0, MinimapRules.StepZoom(0, -1, 3));
            Assert.AreEqual(2, MinimapRules.StepZoom(2, 1, 3));
            Assert.AreEqual(0, MinimapRules.StepZoom(1, -1, 3));
            MinimapRules.TryProject(50, 0, 0, 0, 100, 100, 5, out float near, out _);
            MinimapRules.TryProject(50, 0, 0, 0, 200, 100, 5, out float far, out _);
            Assert.AreEqual(near * 0.5f, far);
        }

        [Test]
        public void MapHidesForTopDownViewsMenusAndResults()
        {
            Assert.IsTrue(MinimapRules.ShowMap(GamePhase.Preparation, true, false, false));
            Assert.IsTrue(MinimapRules.ShowMap(GamePhase.Battle, false, true, false));
            Assert.IsFalse(MinimapRules.ShowMap(GamePhase.Preparation, false, false, false));
            Assert.IsFalse(MinimapRules.ShowMap(GamePhase.Battle, false, true, true));
            Assert.IsFalse(MinimapRules.ShowMap(GamePhase.Title, true, false, false));
            Assert.IsFalse(MinimapRules.ShowMap(GamePhase.Reward, false, false, false));
        }
    }
}
