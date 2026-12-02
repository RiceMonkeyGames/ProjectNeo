using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 방향 근접 공격이 벽·성가퀴에 먼저 닿는지 본다(COMBAT-23, 배너로드식 튕김). 휘두르는 길을 따라 짧은 선을 몇 개 쏴서,
    /// 유닛보다 가까이 지형이 있으면 막힌 것으로 본다. 유닛(적·아군)과 트리거는 막지 않는다.
    /// 왼쪽·오른쪽은 휘두르기 시작 쪽 절반만 본다(앞까지 오기 전에 걸리면 튕긴다). 내려찍기는 앞 위쪽, 찌르기는 바로 앞을 본다.
    /// </summary>
    public static class MeleeSwingObstruction
    {
        // 휘두르는 높이(키 비율). 낮은 난간 위로는 지나가고 솟은 머론에는 걸리는 높이다.
        const float SwingHeightRatio = 0.65f;
        // 판정 거리 가운데 지형을 보는 비율. 칼끝이 겨우 스치는 벽은 봐준다.
        const float ReachRatio = 0.85f;
        static readonly RaycastHit[] hits = new RaycastHit[16];

        public static bool IsBlocked(CharacterActor attacker, MeleeSwing swing)
        {
            if (attacker == null || attacker.Stats == null) return false;
            float reach = CombatPhysics.MaximumAttackRange(attacker) * swing.ReachMultiplier * ReachRatio;
            if (reach <= 0f) return false;
            Transform body = attacker.transform;
            Vector3 origin = body.position + Vector3.up * (attacker.CurrentHeight * SwingHeightRatio);
            Vector3 forward = Flat(body.forward);
            switch (swing.Direction)
            {
                case MeleeDirection.Thrust:
                    return Hits(attacker, origin, forward, reach);
                case MeleeDirection.Overhead:
                    // 칼이 머리 위에서 앞으로 내려온다. 낮은 천장이나 앞의 벽 윗부분에 걸린다.
                    foreach (float pitch in new[] { 70f, 45f, 20f })
                    {
                        Vector3 direction = Quaternion.AngleAxis(-pitch, body.right) * forward;
                        if (Hits(attacker, origin, direction, reach)) return true;
                    }
                    return false;
                default:
                    // 오른쪽 휘두르기는 오른쪽(+반각)에서 시작해 앞(0)으로 온다. 왼쪽은 반대다.
                    float side = swing.Direction == MeleeDirection.Right ? 1f : -1f;
                    for (int i = 0; i < 4; i++)
                    {
                        float yaw = side * swing.HalfAngle * (1f - i / 3f);
                        if (Hits(attacker, origin, Quaternion.AngleAxis(yaw, Vector3.up) * forward, reach)) return true;
                    }
                    return false;
            }
        }

        static Vector3 Flat(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector3.forward;
        }

        // 선 위 가장 가까운 것이 지형이고 거리 안이면 막힌다. 유닛이 더 가까우면 칼이 먼저 유닛에 닿는다.
        static bool Hits(CharacterActor attacker, Vector3 origin, Vector3 direction, float length)
        {
            int count = Physics.RaycastNonAlloc(origin, direction, hits, length, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            bool terrain = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.distance >= nearest || hit.collider.transform.IsChildOf(attacker.transform)) continue;
                if (hit.collider.gameObject.scene != attacker.gameObject.scene) continue;
                nearest = hit.distance;
                terrain = hit.collider.GetComponentInParent<CharacterActor>() == null;
            }
            return terrain;
        }
    }
}
