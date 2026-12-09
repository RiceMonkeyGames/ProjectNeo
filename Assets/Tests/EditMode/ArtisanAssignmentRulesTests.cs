using System.Collections.Generic;
using NUnit.Framework;
using ProjectNeo.Run;
using ProjectNeo.Town;
using UnityEngine;

namespace ProjectNeo.Tests
{
    public sealed class ArtisanAssignmentRulesTests
    {
        static WorkOrder Order(int key) => new WorkOrder(WorkKind.Build, WorkTarget.Piece, key, 1f);

        [Test]
        public void Hire_Reorder_Complete_Cancel_KeepOnlyActiveOrdersWithoutDuplicates()
        {
            WorkOrder a = Order(1), b = Order(2), c = Order(3);
            var queue = new List<WorkOrder> { a, b, c };
            var slots = new List<WorkOrder>();
            ArtisanAssignmentRules.Reconcile(queue, 2, slots);
            CollectionAssert.AreEqual(new[] { a, b }, slots);
            ArtisanAssignmentRules.Reconcile(queue, 3, slots);
            CollectionAssert.AreEqual(new[] { a, b, c }, slots, "new hire takes waiting order");
            ArtisanAssignmentRules.Reconcile(new[] { c, a, b }, 2, slots);
            CollectionAssert.AreEqual(new[] { a, c }, slots, "retained active order keeps its artisan");
            c.Work(1f);
            ArtisanAssignmentRules.Reconcile(queue, 2, slots);
            CollectionAssert.AreEqual(new[] { a, b }, slots, "completed order releases artisan");
            queue.Remove(a);
            ArtisanAssignmentRules.Reconcile(queue, 2, slots);
            CollectionAssert.AreEqual(new WorkOrder[] { null, b }, slots, "cancelled order releases artisan");
            ArtisanAssignmentRules.Reconcile(queue, 0, slots);
            Assert.IsEmpty(slots);
        }

        [Test]
        public void RestoredOrders_UseFreshReferencesAndIgnoreCompletedEntries()
        {
            WorkOrder done = Order(1); done.Work(1f);
            WorkOrder restored = Order(2);
            var slots = new List<WorkOrder> { Order(2), null };
            ArtisanAssignmentRules.Reconcile(new[] { done, restored }, 2, slots);
            CollectionAssert.AreEqual(new WorkOrder[] { restored, null }, slots);
        }

        [Test]
        public void Worksite_RejectsUnreachableClosestSpot_AndUsesReachableGroundFallback()
        {
            var target = new Vector3(0f, 9f, 0f);
            var spots = new[] { new Vector3(0.1f, 9f, 0f), new Vector3(2f, 0f, 0f), new Vector3(7f, 0f, 0f) };
            Assert.AreEqual(1, ArtisanAssignmentRules.NearestReachable(target, spots, new[] { false, true, true }));
            Assert.AreEqual(-1, ArtisanAssignmentRules.NearestReachable(target, spots, new[] { false, false, false }));
            Assert.AreEqual(-1, ArtisanAssignmentRules.NearestReachable(target, new Vector3[0], new bool[0]));
        }
    }
}
