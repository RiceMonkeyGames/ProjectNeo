using System;

namespace ProjectNeo.Vfx
{
    /// <summary>
    /// 켜진 효과 자리를 나눠 준다(ART-10). 효과는 버리지 않고 늘 자리를 받는다.
    /// 1) 같은 효과가 그 효과의 상한에 닿았으면 그 효과 중 가장 오래된 자리를 다시 쓴다.
    /// 2) 아니면 빈 자리를 쓴다.
    /// 3) 빈 자리도 없으면(전체 상한) 모든 효과 중 가장 오래된 자리를 다시 쓴다.
    /// recycled가 true면 그 자리에 켜져 있던 효과를 부르는 쪽이 먼저 멈추고 돌려놓아야 한다.
    /// </summary>
    public sealed class VfxSlotAllocator
    {
        struct Slot
        {
            public bool Busy;
            public int Cue;
            public long Order;
        }

        readonly Slot[] slots;
        long nextOrder;

        public VfxSlotAllocator(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity), "At least one effect slot is required.");
            slots = new Slot[capacity];
        }

        public int Capacity => slots.Length;

        public int ActiveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < slots.Length; i++) if (slots[i].Busy) count++;
                return count;
            }
        }

        public bool IsBusy(int index) => slots[index].Busy;
        public int CueAt(int index) => slots[index].Busy ? slots[index].Cue : -1;

        public int CountOf(int cue)
        {
            int count = 0;
            for (int i = 0; i < slots.Length; i++) if (slots[i].Busy && slots[i].Cue == cue) count++;
            return count;
        }

        /// <summary>자리를 하나 받는다. 늘 0 이상을 돌려준다. cueCap이 1보다 작으면 1로 본다.</summary>
        public int Allocate(int cue, int cueCap, out bool recycled)
        {
            int cap = cueCap < 1 ? 1 : cueCap;
            int index;
            if (CountOf(cue) >= cap)
            {
                index = Oldest(cue, true);
                recycled = true;
            }
            else
            {
                index = FirstFree();
                recycled = index < 0;
                if (recycled) index = Oldest(cue, false);
            }
            slots[index] = new Slot { Busy = true, Cue = cue, Order = nextOrder++ };
            return index;
        }

        public void Release(int index)
        {
            if (index >= 0 && index < slots.Length) slots[index].Busy = false;
        }

        public void ReleaseAll()
        {
            for (int i = 0; i < slots.Length; i++) slots[i].Busy = false;
        }

        int FirstFree()
        {
            for (int i = 0; i < slots.Length; i++) if (!slots[i].Busy) return i;
            return -1;
        }

        int Oldest(int cue, bool sameCueOnly)
        {
            int best = -1;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].Busy || (sameCueOnly && slots[i].Cue != cue)) continue;
                if (best < 0 || slots[i].Order < slots[best].Order) best = i;
            }
            return best;
        }
    }
}
