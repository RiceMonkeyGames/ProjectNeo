using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 화살 보급 누르기(COMBAT-20). 보급 지점 곁에서 키를 눌러 끝까지 누르면 한 번 완료된다.
    /// 떼거나 자리를 벗어나거나 맞으면 취소되고, 취소된 뒤에는 키를 떼었다 다시 눌러야 한다. 씬을 알지 않는 순수 규칙이다.
    /// </summary>
    public sealed class ArrowResupply
    {
        readonly float seconds;
        float elapsed;

        public ArrowResupply(float seconds) => this.seconds = Mathf.Max(0.01f, seconds);

        public bool IsActive { get; private set; }
        public float Progress => IsActive ? Mathf.Clamp01(elapsed / seconds) : 0f;

        /// <summary>시간을 흘린다. 이번에 보급이 끝났으면 true.</summary>
        public bool Tick(float deltaTime, bool allowed, bool pressedThisFrame, bool held)
        {
            if (!allowed || !held) { Cancel(); return false; }
            if (pressedThisFrame) { IsActive = true; elapsed = 0f; }
            if (!IsActive) return false;
            elapsed += Mathf.Max(0f, deltaTime);
            if (elapsed < seconds) return false;
            Cancel();
            return true;
        }

        public void Cancel()
        {
            IsActive = false;
            elapsed = 0f;
        }
    }
}
