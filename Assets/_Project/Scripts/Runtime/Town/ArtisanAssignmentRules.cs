using System.Collections.Generic;
using ProjectNeo.Run;
using UnityEngine;

namespace ProjectNeo.Town
{
    /// <summary>ART-09: 우선순위 앞 N개 주문을 장인에게 배정한다. 활성 주문은 기존 장인이 계속 맡는다.</summary>
    public static class ArtisanAssignmentRules
    {
        public static void Reconcile(IReadOnlyList<WorkOrder> orders, int count, List<WorkOrder> slots)
        {
            count = Mathf.Max(0, count);
            while (slots.Count > count) slots.RemoveAt(slots.Count - 1);
            while (slots.Count < count) slots.Add(null);
            var active = new List<WorkOrder>();
            foreach (WorkOrder order in orders)
                if (order != null && !order.IsComplete && active.Count < count) active.Add(order);
            var kept = new HashSet<WorkOrder>();
            for (int i = 0; i < slots.Count; i++)
                if (slots[i] == null || !active.Contains(slots[i]) || !kept.Add(slots[i])) slots[i] = null;
            foreach (WorkOrder order in active)
            {
                if (kept.Contains(order)) continue;
                int empty = slots.IndexOf(null);
                if (empty < 0) break;
                slots[empty] = order;
                kept.Add(order);
            }
        }

        /// <summary>후보 중 완전한 경로가 있는 가장 가까운 작업 지점. 도달 불가면 -1(안전한 집 자리 대기).</summary>
        public static int NearestReachable(Vector3 target, IReadOnlyList<Vector3> candidates, IReadOnlyList<bool> reachable)
        {
            int best = -1;
            float distance = float.MaxValue;
            for (int i = 0; i < candidates.Count && i < reachable.Count; i++)
            {
                if (!reachable[i]) continue;
                Vector3 delta = candidates[i] - target;
                delta.y = 0f;
                if (delta.sqrMagnitude >= distance) continue;
                best = i;
                distance = delta.sqrMagnitude;
            }
            return best;
        }
    }
}
