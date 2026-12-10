using NUnit.Framework;
using ProjectNeo.Vfx;
using UnityEngine;

namespace ProjectNeo.Tests
{
    public class VfxPoolRulesTests
    {
        // ---------- 효과별 상한과 재사용 ----------

        [Test]
        public void Allocator_UsesFreeSlotsUntilCueCap()
        {
            var allocator = new VfxSlotAllocator(8);
            for (int i = 0; i < 3; i++)
            {
                allocator.Allocate(1, 3, out bool recycled);
                Assert.IsFalse(recycled);
            }
            Assert.AreEqual(3, allocator.CountOf(1));
            Assert.AreEqual(3, allocator.ActiveCount);
        }

        [Test]
        public void Allocator_CueCapRecyclesOldestOfSameCue()
        {
            var allocator = new VfxSlotAllocator(8);
            int first = allocator.Allocate(1, 2, out _);
            allocator.Allocate(2, 4, out _);
            allocator.Allocate(1, 2, out _);
            int third = allocator.Allocate(1, 2, out bool recycled);
            Assert.IsTrue(recycled);
            Assert.AreEqual(first, third, "같은 효과 중 가장 오래된 자리를 다시 쓴다.");
            Assert.AreEqual(2, allocator.CountOf(1));
            Assert.AreEqual(1, allocator.CountOf(2), "다른 효과는 건드리지 않는다.");
        }

        [Test]
        public void Allocator_ReleasedSlotIsReusedWithoutRecycling()
        {
            var allocator = new VfxSlotAllocator(2);
            int a = allocator.Allocate(1, 4, out _);
            allocator.Allocate(1, 4, out _);
            allocator.Release(a);
            int c = allocator.Allocate(1, 4, out bool recycled);
            Assert.IsFalse(recycled);
            Assert.AreEqual(a, c);
        }

        // ---------- 전체 상한 ----------

        [Test]
        public void Allocator_GlobalCapRecyclesOldestOverall()
        {
            var allocator = new VfxSlotAllocator(3);
            int oldest = allocator.Allocate(1, 10, out _);
            allocator.Allocate(2, 10, out _);
            allocator.Allocate(3, 10, out _);
            int next = allocator.Allocate(4, 10, out bool recycled);
            Assert.IsTrue(recycled);
            Assert.AreEqual(oldest, next);
            Assert.AreEqual(3, allocator.ActiveCount, "전체 상한을 넘지 않는다.");
            Assert.AreEqual(0, allocator.CountOf(1));
            Assert.AreEqual(4, allocator.CueAt(next));
        }

        [Test]
        public void Allocator_NeverExceedsBudgetUnderFlood()
        {
            var allocator = new VfxSlotAllocator(96);
            for (int i = 0; i < 1000; i++) allocator.Allocate(i % 4, i % 4 == 0 ? 32 : 24, out _);
            Assert.AreEqual(96, allocator.ActiveCount);
            for (int cue = 0; cue < 4; cue++)
                Assert.LessOrEqual(allocator.CountOf(cue), cue == 0 ? 32 : 24);
        }

        [Test]
        public void Allocator_ReleaseAllEmptiesEverySlot()
        {
            var allocator = new VfxSlotAllocator(4);
            for (int i = 0; i < 4; i++) allocator.Allocate(i, 4, out _);
            allocator.ReleaseAll();
            Assert.AreEqual(0, allocator.ActiveCount);
            Assert.AreEqual(-1, allocator.CueAt(0));
        }

        [Test]
        public void Allocator_RejectsZeroCapacity()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new VfxSlotAllocator(0));
        }

        // ---------- 유닛별 재사용 대기 ----------

        [Test]
        public void Cooldown_BlocksSameSourceAndCueOnly()
        {
            var gate = new VfxSourceCooldownGate();
            Assert.IsTrue(gate.TryPass(1, 100, 10f, 0.15f));
            Assert.IsFalse(gate.TryPass(1, 100, 10.1f, 0.15f));
            Assert.IsTrue(gate.TryPass(1, 200, 10.1f, 0.15f), "다른 유닛은 따로 센다.");
            Assert.IsTrue(gate.TryPass(2, 100, 10.1f, 0.15f), "다른 효과는 따로 센다.");
            Assert.IsTrue(gate.TryPass(1, 100, 10.2f, 0.15f));
        }

        [Test]
        public void Cooldown_ZeroNeverBlocksOrRecords()
        {
            var gate = new VfxSourceCooldownGate();
            for (int i = 0; i < 5; i++) Assert.IsTrue(gate.TryPass(1, 1, 3f, 0f));
            Assert.AreEqual(0, gate.Count);
        }

        [Test]
        public void Cooldown_PruneDropsOnlyExpiredEntries()
        {
            var gate = new VfxSourceCooldownGate();
            gate.TryPass(1, 1, 0f, 1f);
            gate.TryPass(1, 2, 0f, 5f);
            gate.Prune(2f);
            Assert.AreEqual(1, gate.Count);
            Assert.IsTrue(gate.IsReady(1, 1, 2f));
            Assert.IsFalse(gate.IsReady(1, 2, 2f));
        }

        // ---------- 거리 숨김 ----------

        [Test]
        public void Cull_HidesBeyondDistanceAndKeepsBoundary()
        {
            Vector3 camera = Vector3.zero;
            Assert.IsTrue(VfxCullRule.IsWithin(new Vector3(60f, 0f, 0f), camera, 60f));
            Assert.IsFalse(VfxCullRule.IsWithin(new Vector3(60.1f, 0f, 0f), camera, 60f));
            Assert.IsTrue(VfxCullRule.IsWithin(new Vector3(199f, 0f, 0f), camera, 200f));
        }

        [Test]
        public void Cull_ZeroDistanceNeverHides()
        {
            Assert.IsTrue(VfxCullRule.IsWithin(new Vector3(10000f, 0f, 0f), Vector3.zero, 0f));
        }

        // ---------- 정의 ----------

        [Test]
        public void CueDefinition_CreateClampsValues()
        {
            var cue = VfxCueDefinition.Create(null, poolCap: 0, perSourceCooldownSeconds: -1f, cullDistance: -5f, lifetimeSeconds: 0f);
            Assert.AreEqual(1, cue.PoolCap);
            Assert.AreEqual(0f, cue.PerSourceCooldownSeconds);
            Assert.AreEqual(0f, cue.CullDistance);
            Assert.GreaterOrEqual(cue.LifetimeSeconds, 0.05f);
            Assert.IsFalse(cue.HasPrefab);
            Object.DestroyImmediate(cue);
        }

        [Test]
        public void BudgetSettings_DefaultsToQ84Budget()
        {
            var budget = VfxBudgetSettings.Create();
            Assert.AreEqual(96, budget.MaxActiveEffects);
            Object.DestroyImmediate(budget);
        }
    }
}
