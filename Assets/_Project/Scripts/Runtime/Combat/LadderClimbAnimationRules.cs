using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 사다리 오르기 외형 값(ART-11). 오르내리는 세로 속도로 오르기 블렌드 방향과 클립 재생 배율을 정한다.
    /// 오르는 시간·대기열·쓰러짐 판정은 건드리지 않는다.
    /// </summary>
    public static class LadderClimbAnimationRules
    {
        /// <summary>오르면 +1, 내려가면 -1, 멈춰 있으면(밀리는 중·입력 없음) 0.</summary>
        public static float Direction(float verticalSpeed, float stillSpeed)
        {
            float still = Mathf.Max(0f, stillSpeed);
            if (verticalSpeed > still) return 1f;
            if (verticalSpeed < -still) return -1f;
            return 0f;
        }

        /// <summary>
        /// 모델을 사다리 중심선에서 바깥으로 물리는 거리(m). 클립의 발끝 거리(사람 비율 1 기준)를 모델의 사람 비율과 크기로 늘리고,
        /// 사다리 두께만큼 더 띄운다. 몸이 사다리를 뚫지 않고 손발이 디딤면에 닿게 한다.
        /// </summary>
        public static float ModelSetback(float normalizedReach, float humanScale, float modelScale, float surfaceOffset) =>
            Mathf.Max(0f, normalizedReach) * Mathf.Max(0f, humanScale) * Mathf.Max(0f, modelScale) + Mathf.Max(0f, surfaceOffset);

        /// <summary>
        /// 오르기·내리기 반복 클립이 실제 세로 속도와 맞도록 돌리는 배율. 클립이 제자리에서 오르는 속도(m/s)로 나눈다.
        /// 멈춰 있거나 클립 속도를 모르면 1(멈춘 자세를 보통 속도로 재생).
        /// </summary>
        public static float PlaybackRate(float verticalSpeed, float stillSpeed, float upClipSpeed, float downClipSpeed,
            float minimumRate, float maximumRate)
        {
            float direction = Direction(verticalSpeed, stillSpeed);
            if (direction == 0f) return 1f;
            float clip = direction > 0f ? upClipSpeed : downClipSpeed;
            if (clip <= 0f) return 1f;
            float low = Mathf.Max(0.01f, Mathf.Min(minimumRate, maximumRate));
            float high = Mathf.Max(low, Mathf.Max(minimumRate, maximumRate));
            return Mathf.Clamp(Mathf.Abs(verticalSpeed) / clip, low, high);
        }
    }
}
