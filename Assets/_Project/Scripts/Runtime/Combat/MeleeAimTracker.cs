using System;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 공격 직전의 마우스 움직임을 모아 방향을 고른다(COMBAT-23). 오래된 움직임은 <c>memorySeconds</c>에 걸쳐 흐려진다.
    /// 움직임이 문턱보다 작으면 마지막 방향을 그대로 쓴다. 전투의 첫 공격은 오른쪽이다.
    /// </summary>
    public sealed class MeleeAimTracker
    {
        float x, y;

        public MeleeDirection Last { get; private set; } = MeleeDirection.Right;
        public float MotionX => x;
        public float MotionY => y;

        /// <summary>한 프레임의 마우스 움직임(화면 픽셀, 위 +)을 더한다.</summary>
        public void Add(float deltaX, float deltaY, float deltaTime, float memorySeconds)
        {
            if (float.IsNaN(deltaX) || float.IsNaN(deltaY)) return;
            float keep = memorySeconds <= 0f ? 0f : (float)Math.Exp(-Math.Max(0f, deltaTime) / memorySeconds);
            x = x * keep + deltaX;
            y = y * keep + deltaY;
        }

        /// <summary>지금 움직임이 가리키는 방향. 고르지 않는다(표시용).</summary>
        public MeleeDirection Preview(float threshold) => MeleeDirectionRules.Pick(x, y, threshold, Last);

        /// <summary>방향을 고르고 마지막 방향으로 기억한다. 모은 움직임은 비운다.</summary>
        public MeleeDirection Commit(float threshold)
        {
            Last = Preview(threshold);
            x = y = 0f;
            return Last;
        }

        /// <summary>새 전투: 움직임을 비우고 첫 방향을 오른쪽으로 되돌린다.</summary>
        public void Reset()
        {
            x = y = 0f;
            Last = MeleeDirection.Right;
        }
    }
}
