using System.Collections.Generic;

namespace ProjectNeo.Walls
{
    /// <summary>
    /// 성벽 등급의 망루 높이까지 망루 층을 더 쌓는다(SIEGE-28). <see cref="ConstructionWorld"/>가 가진다
    /// (TOOL-split-combat-siege-files에서 나눴다). 바뀜 알림과 길찾기 다시 만들기는 성이 맡는다.
    /// </summary>
    internal sealed class TowerGrowth
    {
        readonly List<BuildPlacement> towerBases = new List<BuildPlacement>();

        /// <summary>더 쌓은 층 수. 더한 층은 <paramref name="added"/>에 아래층부터 담는다(있으면).</summary>
        internal int Grow(ConstructionWorld world, List<PlacedStructure> added)
        {
            CastleTierLimits limits = world.TierLimits;
            BuildLayout layout = world.Layout;
            if (!limits.Active || limits.TowerStoreys <= 0 || layout == null) return 0;
            towerBases.Clear();
            foreach (BuildPlacement placement in layout.Placements)
                if (TowerRules.IsBaseTier(placement)) towerBases.Add(placement);
            int grown = 0;
            foreach (BuildPlacement bottom in towerBases)
            {
                int target = TowerRules.Tiers(world.Grid, bottom.Definition, 0, limits.TowerStoreys);
                while (true)
                {
                    BuildPlacement top = layout.Top(bottom.Cell);
                    if (top == null || top.Definition.Kind != BuildPieceKind.Tower || top.Cell != bottom.Cell || top.Level + 1 >= target) break;
                    if (!layout.TryPlace(bottom.Definition, bottom.Cell, bottom.Rotation, out BuildPlacement stacked)) break;
                    PlacedStructure body = world.CreateBody(stacked);
                    // 지붕 수성 무기는 새 맨 위층으로 옮기고, 지붕에 선 유닛은 새 지붕 위로 올린다.
                    if (world.TryGetStructure(top.Id, out PlacedStructure below)) world.WeaponMounts.Move(world, below, body);
                    world.LiftOverlappingUnits(body);
                    added?.Add(body);
                    grown++;
                }
            }
            towerBases.Clear();
            return grown;
        }
    }
}
