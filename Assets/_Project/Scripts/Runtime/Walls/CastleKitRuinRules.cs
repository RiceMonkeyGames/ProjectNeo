using System.Collections.Generic;
using UnityEngine;
using static ProjectNeo.Walls.CastleKitRules;
using static ProjectNeo.Walls.CastleKitShapes;

namespace ProjectNeo.Walls
{
    /// <summary>
    /// 무너진 칸 꾸밈 규칙: 무너진 성벽 칸의 V자 잔해, 무너진 보루·망루 칸의 돌무더기와 밑동, 땅까지 빈 칸의 돌바닥.
    /// <see cref="CastleKitRules"/>에서 나눴다(TOOL-split-combat-siege-files). 모두 외형이거나 길을 막지 않는 충돌이다.
    /// </summary>
    internal static class CastleKitRuinRules
    {
        /// <summary>
        /// 무너진 칸(데모의 무너진 성벽처럼 V자). 이웃 성벽은 온전하게 남고, 이 칸 안에서 각 이웃 성벽 끝부터 칸 가운데로
        /// 들쭉날쭉하게 내려오는 반쪽을 놓아 가운데가 땅까지 트인 V자가 된다(사용자 요청 2026-11-22, 적이 그 틈으로 들어온다).
        /// 반쪽마다: 성벽 두께 양쪽 면에 부서진 벽판(DestroyedWall_Top_01, 이음새에서 5m → 칸 가운데에서 0m),
        /// 두 면 사이에 같은 기울기의 단면(DestroyedWall_Rubble_Top_01). 무너진 높이가 여러 층이면 세로로 늘린다.
        /// 땅까지 무너졌으면 가운데에 낮은 돌무더기를 깐다. 모두 외형 전용이라 길을 막지 않는다.
        /// </summary>
        internal static void AddBreach(BuildLayout layout, ICollection<int> unfinished, CastleKitSettings settings, Vector2Int cell, float size,
            List<CastleKitPlacement> result)
        {
            float baseY = Mathf.Max(0f, TopOf(layout, unfinished, cell, out _));
            var center = new Vector3((cell.x + 0.5f) * size, baseY, (cell.y + 0.5f) * size);
            // 반쪽은 칸 절반을 덮도록 가로로만 늘리고(칸이 모듈보다 넓을 때), 높이·두께는 모듈 그대로다.
            Vector3 pileAxis = Vector3.zero;
            for (int side = 0; side < 4; side++)
            {
                Vector2Int direction = BattlementRules.Directions[side];
                float high = TopOf(layout, unfinished, cell + direction, out _);
                // 이 칸 성벽에 기대어 있던 계단은 남아 틈을 막는다(사용자 결정 2026-11-23). 계단 끝에도 같은 무너진 단면을 붙인다.
                bool stair = high < 0f && LeansOn(layout, unfinished, cell + direction, cell, out high);
                if (high <= baseY + HeightTolerance) continue;
                AddBreachHalf(settings, cell, side, baseY, high, size, !stair, result);
                if (pileAxis == Vector3.zero) pileAxis = new Vector3(-direction.x, 0f, -direction.y);
            }
            if (baseY > HeightTolerance) return;
            AddRuinFloor(cell, size, result);
            if (pileAxis == Vector3.zero) return;
            AddPile(cell, center, pileAxis, size, result);
        }

        /// <summary>
        /// 땅까지 빈 칸에 까는 돌바닥(SIEGE-45). 성벽 줄 바닥은 보이지 않는 판이라 그 아래 낮은 땅이 구멍처럼 비쳐 보였다.
        /// 모델은 로컬 x·z −모듈~0에 깔리므로 칸의 북동 모서리에 두고 칸 폭에 맞춰 늘린다. 외형 전용이라 길과 건설을 막지 않는다.
        /// </summary>
        static void AddRuinFloor(Vector2Int cell, float size, List<CastleKitPlacement> result)
        {
            float stretch = size / Module;
            var corner = new Vector3((cell.x + 1) * size, 0f, (cell.y + 1) * size);
            result.Add(new CastleKitPlacement(CastleKitPiece.RuinFloor, cell, corner, 0f, false, 1f, stretch, stretch));
        }

        /// <summary>
        /// V자 반쪽 하나: 이 칸의 <paramref name="side"/> 면(이웃 성벽 끝)에서 칸 가운데로 <paramref name="high"/>부터 <paramref name="baseY"/>까지
        /// 가파르게 내려오는 단면, <paramref name="panels"/>면 그 양옆 부서진 벽판과 속을 막는 쐐기 충돌까지.
        /// 무너진 성벽 칸(V자)과 무너진 보루·망루 칸의 성벽 쪽 잔해(SIEGE-30)가 같이 쓴다.
        /// </summary>
        static void AddBreachHalf(CastleKitSettings settings, Vector2Int cell, int side, float baseY, float high, float size, bool panels,
            List<CastleKitPlacement> result)
        {
            const float thickness = 0.25f;
            // 여러 층이 무너져도 한 층짜리 반쪽을 무너진 높이만큼 세로로 늘린다
            // (층마다 끝 조각을 쌓는 모습과 비교해 사용자가 늘림을 골랐다, SIEGE-30 2026-11-27).
            float widen = size / Module, scaleY = (high - baseY) / Module;
            Vector2Int direction = BattlementRules.Directions[side];
            // 모델의 로컬 +x가 이음새에서 칸 가운데 쪽(무너진 쪽)을 보게 한다. 로컬 +z는 성벽 두께 방향이다.
            var toward = new Vector3(-direction.x, 0f, -direction.y);
            var across = new Vector3(-toward.z, 0f, toward.x);
            float yaw = Mathf.Atan2(-toward.z, toward.x) * Mathf.Rad2Deg;
            FaceEnds(cell, side, size, out Vector3 start, out Vector3 end);
            Vector3 first = Vector3.Dot(end - start, across) > 0f ? start : end;
            Vector3 cap = first - across * thickness;
            cap.y = baseY;
            // 단면은 로컬 z로 성벽 두께(한 모듈)를 가로지르므로 칸 폭에 맞춰 두께 방향으로도 늘린다(7.5m 칸, 사용자 보고 2026-11-23).
            result.Add(new CastleKitPlacement(CastleKitPiece.RubbleTop, cell, cap, yaw, false, scaleY, widen, widen));
            // 계단 쪽은 단면만 둔다(계단 옆면은 이웃 성벽 V자 반쪽의 벽판과 겹친다).
            if (!panels) return;
            foreach (Vector3 joint in new[] { start, end })
            {
                // 부서진 벽판은 로컬 z 0~0.5 두께라, 면(이음새 끝) 위에 두께 가운데가 오도록 물린다.
                Vector3 anchor = joint - across * thickness;
                anchor.y = baseY;
                result.Add(new CastleKitPlacement(CastleKitPiece.BrokenTop, cell, anchor, yaw, false, scaleY, widen));
            }
            AddBreachWedge(settings, cell, (start + end) * 0.5f, toward, baseY, high, size, result);
        }

        /// <summary>
        /// V자 반쪽 속(부서진 벽판 두 장 사이)이 비어 보이지 않게 막는 쐐기 충돌(사용자 보고 2026-11-23, 플레이어가 잔해 속으로 들어갔다).
        /// 윗면이 이음새 높이(<paramref name="high"/>)에서 반쪽 끝 바닥(<paramref name="baseY"/>)까지 내려가는 기운 판을, 그 아래 삼각형을 다 덮을 만큼 두껍게 둔다
        /// (넘치는 부분은 땅속과 이웃 성벽 상자 속이다). 폭은 성벽 두께(칸 폭). 가운데 땅 틈은 비워 두어 유닛이 지나간다.
        /// </summary>
        static void AddBreachWedge(CastleKitSettings settings, Vector2Int cell, Vector3 faceMiddle, Vector3 toward, float baseY, float high,
            float size, List<CastleKitPlacement> result)
        {
            float run = Module * 0.5f * (size / Module) * settings.BreachHalfWidth, rise = high - baseY;
            Vector3 top = new Vector3(faceMiddle.x, high, faceMiddle.z);
            Vector3 foot = new Vector3(faceMiddle.x, baseY, faceMiddle.z) + toward * run;
            float depth = run * rise / Mathf.Sqrt(run * run + rise * rise) + 0.2f;
            result.Add(Ramp(cell, foot, top, size, depth));
        }

        /// <summary>
        /// 무너진 보루·망루 칸(SIEGE-30): 돌무더기, 낮고 들쭉날쭉한 밑동(드러난 면마다 부서진 벽판 반쪽 둘과 충돌 상자),
        /// 맞붙어 있던 성벽 면에는 찢겨 나간 흔적(무너진 성벽 V자와 같은 가파른 반쪽, 그 면의 성가퀴는 <see cref="CastleKitRules"/>의 AddTop이 뺀다). 모두 이 칸 조각이라
        /// 이 칸에 무엇이든 다시 지으면(쓰는 쪽이 목록에서 뺀다) 함께 사라지고, 성벽 자체의 벽판·체력은 그대로다
        /// (V자 반쪽을 성벽 칸에 기대어 두면 다시 지은 성벽까지 부서져 보였다, 사용자 보고 2026-11-23).
        /// </summary>
        /// <param name="fallenTop">무너지기 전 윗면 높이(m).</param>
        internal static void AddRubble(BuildLayout layout, ICollection<int> unfinished, CastleKitSettings settings,
            IReadOnlyDictionary<Vector2Int, float> rubble, Vector2Int cell, float fallenTop, float size, List<CastleKitPlacement> result)
        {
            if (layout.Top(cell) != null) return;
            var center = new Vector3((cell.x + 0.5f) * size, 0f, (cell.y + 0.5f) * size);
            // 돌무더기 길이를 붙어 있던 성벽과 나란히 둔다(성벽 쪽을 향하는 축). 성벽이 없으면 남북 축.
            Vector3 axis = Vector3.forward;
            for (int side = 0; side < 4; side++)
            {
                Vector2Int direction = BattlementRules.Directions[side];
                if (TopOf(layout, unfinished, cell + direction, out _) < 0f) continue;
                axis = new Vector3(direction.x, 0f, direction.y);
                break;
            }
            AddPile(cell, center, axis, size, result);
            // 밑동 충돌: 칸 안쪽 낮은 상자(길찾기 메시에 들어간다). 가장자리를 조금 띄워 이웃 성벽 상자와 겹치지 않게 한다.
            float inset = 0.3f, h = settings.StumpColliderHeight;
            result.Add(Slab(cell, Rect.MinMaxRect(cell.x * size + inset, cell.y * size + inset, (cell.x + 1) * size - inset,
                (cell.y + 1) * size - inset), h, h));

            for (int side = 0; side < 4; side++)
            {
                Vector2Int direction = BattlementRules.Directions[side];
                Vector2Int next = cell + direction;
                // 같이 무너진 칸(2×2 망루) 사이는 비운다.
                if (rubble.ContainsKey(next) && layout.Top(next) == null) continue;
                float wallTop = TopOf(layout, unfinished, next, out _);
                // 맞붙은 성벽 쪽: 무너진 성벽 V자와 같은 가파른 반쪽(단면·부서진 벽판·쐐기 충돌)을 무너지기 전 높이까지(사용자 검토 2026-11-27).
                if (wallTop > HeightTolerance) AddBreachHalf(settings, cell, side, 0f, Mathf.Min(fallenTop, wallTop), size, true, result);
                else if (layout.Top(next) == null) AddStumpFace(settings, cell, side, size, result);
            }
        }

        // 밑동의 드러난 면 하나: 면 양 끝에서 가운데로 내려오는 낮은 부서진 벽판 반쪽 둘(칸 안쪽에 붙인다).
        static void AddStumpFace(CastleKitSettings settings, Vector2Int cell, int side, float size, List<CastleKitPlacement> result)
        {
            Vector2Int direction = BattlementRules.Directions[side];
            var inward = new Vector3(-direction.x, 0f, -direction.y);
            FaceEnds(cell, side, size, out Vector3 start, out Vector3 end);
            Vector3 middle = (start + end) * 0.5f;
            Vector3[] joints = { start, end };
            for (int i = 0; i < 2; i++)
            {
                Vector3 joint = joints[i];
                Vector3 toward = (middle - joint).normalized;
                var across = new Vector3(-toward.z, 0f, toward.x);
                float yaw = Mathf.Atan2(-toward.z, toward.x) * Mathf.Rad2Deg;
                Vector3 anchor = Vector3.Dot(across, inward) > 0f ? joint : joint + inward * 0.5f;
                float height = settings.StumpHeight * Jag(cell, side, i);
                result.Add(new CastleKitPlacement(CastleKitPiece.BrokenTop, cell, anchor, yaw, false, height / Module,
                    size * 0.5f / (2.5f * settings.BreachHalfWidth)));
            }
        }

        // 밑동 높이를 면 끝마다 고르게 흩는다(0.6·1·1.3배). 자리로 정해져 다시 꾸며도 같은 모양이다.
        static float Jag(Vector2Int cell, int side, int end)
        {
            unchecked
            {
                int hash = cell.x * 73856093 ^ cell.y * 19349663 ^ (side * 2 + end) * 83492791;
                switch ((hash & 0x7fffffff) % 3) { case 0: return 0.6f; case 1: return 1f; default: return 1.3f; }
            }
        }

        // 돌무더기 모델: 로컬 x로 길게(한 모듈), 로컬 −z로 쌓인다. 길이를 축과 직각(성벽 두께 방향)에 두고, 쌓인 쪽을 칸 가운데에 맞춘다.
        static void AddPile(Vector2Int cell, Vector3 center, Vector3 axis, float size, List<CastleKitPlacement> result)
        {
            var pileAcross = new Vector3(-axis.z, 0f, axis.x);
            float pileYaw = Mathf.Atan2(-pileAcross.z, pileAcross.x) * Mathf.Rad2Deg;
            Vector3 pileLocalZ = Quaternion.Euler(0f, pileYaw, 0f) * Vector3.forward;
            Vector3 pivot = center + pileLocalZ * 1.48f;
            // 낮게 깔아(0.5배, 약 0.9m) 틈으로 드나드는 유닛이 돌무더기에 묻혀 보이지 않게 한다. 길이는 칸 폭에 맞춘다.
            result.Add(new CastleKitPlacement(CastleKitPiece.RubblePile, cell, pivot, pileYaw, false, 0.5f, size / Module));
        }

        /// <summary>
        /// <paramref name="cell"/>의 맨 위가 다 지은 계단이고 그 계단의 높은 쪽(착지면)이 <paramref name="target"/> 칸을 향하는지.
        /// 그러면 계단 꼭대기 높이를 <paramref name="top"/>에 준다.
        /// </summary>
        static bool LeansOn(BuildLayout layout, ICollection<int> unfinished, Vector2Int cell, Vector2Int target, out float top)
        {
            top = -1f;
            BuildPlacement stairs = layout.Top(cell);
            if (stairs == null || stairs.Definition.Kind != BuildPieceKind.Stairs || Unfinished(unfinished, stairs)) return false;
            foreach (Vector2Int landing in BuildLayout.Landings(stairs.Definition.Footprint, stairs.Cell, stairs.Rotation))
            {
                if (landing != target) continue;
                top = stairs.Elevation + stairs.Definition.Height;
                return true;
            }
            return false;
        }
    }
}
