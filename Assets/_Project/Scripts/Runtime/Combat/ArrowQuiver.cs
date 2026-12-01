using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>플레이어가 지닌 화살 수(COMBAT-20). 씬을 알지 않는 순수 규칙이다.</summary>
    public sealed class ArrowQuiver
    {
        public int Capacity { get; }
        public int Count { get; private set; }
        public bool IsFull => Count >= Capacity;

        public ArrowQuiver(int capacity)
        {
            Capacity = Mathf.Max(0, capacity);
            Count = Capacity;
        }

        /// <summary>화살 하나를 쓴다. 없으면 false.</summary>
        public bool TrySpend()
        {
            if (Count <= 0) return false;
            Count--;
            return true;
        }

        public void Refill() => Count = Capacity;
    }
}
