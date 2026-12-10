using NUnit.Framework;
using ProjectNeo.Combat;

namespace ProjectNeo.Tests
{
    /// <summary>ART-11: 사다리 오르기 외형의 방향과 클립 재생 배율.</summary>
    public class LadderClimbAnimationRulesTests
    {
        const float Still = 0.05f;
        const float Up = 1.32f;
        const float Down = 0.94f;

        [Test]
        public void Direction_FollowsVerticalSpeedWithStillBand()
        {
            Assert.AreEqual(1f, LadderClimbAnimationRules.Direction(1.2f, Still));
            Assert.AreEqual(-1f, LadderClimbAnimationRules.Direction(-0.8f, Still));
            Assert.AreEqual(0f, LadderClimbAnimationRules.Direction(0f, Still), "밀리는 중(속도 0)은 매달린 자세다.");
            Assert.AreEqual(0f, LadderClimbAnimationRules.Direction(0.04f, Still), "아주 작은 흔들림은 멈춘 것으로 본다.");
            Assert.AreEqual(0f, LadderClimbAnimationRules.Direction(-0.04f, Still));
        }

        [Test]
        public void PlaybackRate_MatchesClipSpeedPerDirection()
        {
            Assert.AreEqual(1f, LadderClimbAnimationRules.PlaybackRate(Up, Still, Up, Down, 0.5f, 2.5f), 0.0001f);
            Assert.AreEqual(1f, LadderClimbAnimationRules.PlaybackRate(-Down, Still, Up, Down, 0.5f, 2.5f), 0.0001f,
                "내려갈 때는 내리기 클립 속도로 나눈다.");
            Assert.AreEqual(2f, LadderClimbAnimationRules.PlaybackRate(1.32f, Still, 0.66f, Down, 0.5f, 2.5f), 0.0001f,
                "느린 클립은 실제 속도만큼 빨리 돌린다.");
        }

        [Test]
        public void ModelSetback_ScalesReachByModelAndAddsSurface()
        {
            Assert.AreEqual(0.33f + 0.06f, LadderClimbAnimationRules.ModelSetback(0.33f, 1f, 1f, 0.06f), 0.0001f);
            Assert.AreEqual(0.33f * 1.2f * 0.5f + 0.06f, LadderClimbAnimationRules.ModelSetback(0.33f, 1.2f, 0.5f, 0.06f), 0.0001f,
                "큰 모델은 더, 작게 줄인 모델은 덜 물린다.");
            Assert.AreEqual(0.06f, LadderClimbAnimationRules.ModelSetback(-1f, 1f, 1f, 0.06f), 0.0001f, "음수 측정값은 0으로 본다.");
        }

        [Test]
        public void PlaybackRate_ClampsAndHoldsNormalSpeedWhenStill()
        {
            Assert.AreEqual(1f, LadderClimbAnimationRules.PlaybackRate(0f, Still, Up, Down, 0.5f, 2.5f), "멈춘 자세는 보통 속도로 재생한다.");
            Assert.AreEqual(2.5f, LadderClimbAnimationRules.PlaybackRate(10f, Still, Up, Down, 0.5f, 2.5f), 0.0001f);
            Assert.AreEqual(0.5f, LadderClimbAnimationRules.PlaybackRate(0.1f, Still, Up, Down, 0.5f, 2.5f), 0.0001f);
            Assert.AreEqual(1f, LadderClimbAnimationRules.PlaybackRate(1f, Still, 0f, Down, 0.5f, 2.5f), "클립 속도를 모르면 1.");
            Assert.AreEqual(0.8f, LadderClimbAnimationRules.PlaybackRate(0.8f, Still, 1f, 1f, 2.5f, 0.5f), 0.0001f,
                "한계가 뒤바뀌어도 낮은 값부터 높은 값 사이로 자른다.");
        }
    }
}
