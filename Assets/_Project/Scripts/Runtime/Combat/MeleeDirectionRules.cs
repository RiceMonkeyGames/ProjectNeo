using System;

namespace ProjectNeo.Combat
{
    /// <summary>마우스 움직임으로 근접 공격 방향을 고르는 규칙(COMBAT-23, 배너로드식).</summary>
    public static class MeleeDirectionRules
    {
        /// <summary>
        /// 더 크게 움직인 축이 방향을 정한다: 위 = 내려찍기, 아래 = 찌르기, 왼쪽 = 왼쪽, 오른쪽 = 오른쪽.
        /// 움직임 길이가 <paramref name="threshold"/>보다 작으면 <paramref name="previous"/>를 그대로 쓴다.
        /// </summary>
        public static MeleeDirection Pick(float motionX, float motionY, float threshold, MeleeDirection previous)
        {
            if (float.IsNaN(motionX) || float.IsNaN(motionY)) return previous;
            float lengthSquared = motionX * motionX + motionY * motionY;
            float minimum = Math.Max(0f, threshold);
            if (lengthSquared <= 0f || lengthSquared < minimum * minimum) return previous;
            if (Math.Abs(motionY) > Math.Abs(motionX)) return motionY > 0f ? MeleeDirection.Overhead : MeleeDirection.Thrust;
            return motionX > 0f ? MeleeDirection.Right : MeleeDirection.Left;
        }

        /// <summary>찌르기는 무기의 찌르기 값을, 나머지는 휘두르기 값을 쓴다.</summary>
        public static bool IsThrust(MeleeDirection direction) => direction == MeleeDirection.Thrust;
    }
}
