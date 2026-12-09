using System.Collections.Generic;
using UnityEngine;

namespace ProjectNeo.Walls
{
    /// <summary>
    /// 성벽 뒤 고정 계단(SIEGE-44)의 땅 높이를 재어 그 성벽 칸의 킷 조각으로 더한다. <see cref="CastleKitDresser"/>가 가진다
    /// (TOOL-split-combat-siege-files에서 나눴다). 성벽 칸이 무너지면 그 칸과 함께 사라진다.
    /// </summary>
    internal sealed class WallAccessStairPlacer
    {
        // 고정 계단 자리의 땅 높이(성 좌표 y). 성벽을 높여 발판 범위가 바뀌면 받침 높이도 다시 잰다.
        readonly Dictionary<int, Vector2> accessGround = new Dictionary<int, Vector2>();
        readonly Dictionary<int, float> accessGroundWalkway = new Dictionary<int, float>();
        static readonly List<float> groundSamples = new List<float>();

        internal void Add(CastleKitDresser dresser, ICollection<int> unfinished, IReadOnlyDictionary<Vector2Int, int> breaches,
            List<CastleKitPlacement> placements)
        {
            WallAccessStairSettings accessStairs = dresser.AccessStairs;
            if (accessStairs == null || accessStairs.Columns == null) return;
            ConstructionWorld world = dresser.World;
            CastleKitSettings settings = dresser.Settings;
            float size = world.Grid.CellSize;
            foreach (int column in accessStairs.Columns)
            {
                var wallCell = new Vector2Int(column, accessStairs.WallRow);
                if (!WallAccessStairRules.TryWalkway(world.Layout, unfinished, breaches, wallCell, out float walkway)) continue;
                if (!accessGround.TryGetValue(column, out Vector2 measured)
                    || !accessGroundWalkway.TryGetValue(column, out float previous) || !Mathf.Approximately(previous, walkway))
                {
                    Vector2Int cell = WallAccessStairRules.StairCell(accessStairs, column);
                    if (!ProbeGround(dresser, new Rect(cell.x * size, cell.y * size, size, size), walkway, out float ground, out float footing)) continue;
                    // 확장된 계단의 마을 쪽 입구를 재고, 받침은 전체 발판 아래 가장 낮은 땅까지 내린다.
                    var shape = new WallAccessStairLayout(settings, accessStairs, wallCell, size, ground, walkway);
                    if (shape.Turns > 0 && ProbeGround(dresser, shape.Entrance, walkway, out float entry, out _)) ground = entry;
                    var finalShape = new WallAccessStairLayout(settings, accessStairs, wallCell, size, ground, walkway);
                    if (finalShape.Turns > 0 && ProbeGround(dresser, finalShape.Footprint, walkway, out _, out float lowest)) footing = lowest;
                    accessGround[column] = measured = new Vector2(ground, footing);
                    accessGroundWalkway[column] = walkway;
                }
                WallAccessStairRules.Add(settings, accessStairs, wallCell, size, measured.x, measured.y, walkway, placements);
            }
        }

        // 사각형 안 고르게 9곳을 재어 가장 낮은 곳에서 3m 안의 가장 높은 값을 쓴다.
        // (마루가 땅 위에 얹히고, 우연히 맞은 큰 장식은 무시한다). 성 조각·킷·유닛·트리거는 땅이 아니다.
        static bool ProbeGround(CastleKitDresser dresser, Rect area, float walkway, out float ground, out float footing)
        {
            ground = footing = 0f;
            groundSamples.Clear();
            ConstructionWorld world = dresser.World;
            WallAccessStairSettings accessStairs = dresser.AccessStairs;
            Transform container = dresser.Container;
            Physics.SyncTransforms();
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    Vector3 castle = new Vector3(Mathf.Lerp(area.xMin, area.xMax, (i + 0.5f) / 3f),
                        walkway + accessStairs.GroundProbeHeight, Mathf.Lerp(area.yMin, area.yMax, (j + 0.5f) / 3f));
                    Vector3 start = world.transform.TransformPoint(castle);
                    float best = float.NegativeInfinity;
                    foreach (RaycastHit hit in Physics.RaycastAll(start, -world.transform.up, accessStairs.GroundProbeDepth + accessStairs.GroundProbeHeight,
                        ~0, QueryTriggerInteraction.Ignore))
                    {
                        Transform t = hit.collider.transform;
                        if (hit.collider.gameObject.scene != dresser.gameObject.scene || (container != null && t.IsChildOf(container))
                            || hit.collider.GetComponentInParent<PlacedStructure>() != null
                            || hit.collider.GetComponentInParent<Combat.CharacterActor>() != null) continue;
                        float y = world.transform.InverseTransformPoint(hit.point).y;
                        if (y > best) best = y;
                    }
                    if (!float.IsNegativeInfinity(best)) groundSamples.Add(best);
                }
            if (groundSamples.Count == 0) return false;
            float lowest = float.PositiveInfinity;
            foreach (float y in groundSamples) lowest = Mathf.Min(lowest, y);
            ground = footing = lowest;
            foreach (float y in groundSamples) if (y <= lowest + 3f) ground = Mathf.Max(ground, y);
            return true;
        }
    }
}
