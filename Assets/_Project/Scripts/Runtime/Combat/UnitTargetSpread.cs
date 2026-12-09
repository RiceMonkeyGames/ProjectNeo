using System.Collections.Generic;
using ProjectNeo.Stats;
using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>
    /// 대상 분산(COMBAT-17)에 쓰는 전체 유닛 집계. 근접 안쪽 자리 수와 원거리 사수 수를 대상별로 센다.
    /// 점수에 쓰는 분산 배율(근접 혼잡 또는 원거리 과잉 사격)을 <see cref="UnitCombatAI"/> 하나에 대해 돌려준다.
    /// </summary>
    static class UnitTargetSpread
    {
        static readonly Dictionary<object, int> innerSlotCounts = new Dictionary<object, int>();
        static readonly Dictionary<CharacterActor, int> rangedShooterCounts = new Dictionary<CharacterActor, int>();
        // 대상이 바뀌거나 근접 자리를 맡고 놓을 때마다 오른다. 값이 같으면 센 결과를 다시 쓴다.
        static int revision;
        static int countRevision = -1;
        static int countFrame = -1;

        /// <summary>어느 유닛의 대상이 바뀌었다(다음 분산 배율 계산 때 다시 센다).</summary>
        internal static void MarkTargetChanged() => revision++;

        // 근접 자리 표와 원거리 사수 수를 바뀐 때(또는 프레임마다 한 번)만 센다(후보마다 전체를 훑지 않게).
        // 같은 프레임에 앞서 판단한 유닛이 맡은 자리와 대상도 뒤에 판단하는 유닛이 본다.
        static void Refresh()
        {
            int current = revision + UnitCombatAI.MeleeSlots.Revision;
            if (countFrame == Time.frameCount && countRevision == current) return;
            countFrame = Time.frameCount;
            countRevision = current;
            UnitCombatAI.MeleeSlots.CountByTarget(MeleeRingRules.InnerRing, UnitMeleeApproach.ClaimStillValid, innerSlotCounts);
            rangedShooterCounts.Clear();
            IReadOnlyList<UnitCombatAI> units = UnitCombatAI.ActiveUnits;
            for (int i = 0; i < units.Count; i++)
            {
                UnitCombatAI unit = units[i];
                CharacterActor actor = unit.Actor;
                if (actor == null || actor.Profile == null || actor.Profile.AttackKind != AttackKind.Projectile
                    || unit.Target == null || actor.Health == null || actor.Health.IsDead) continue;
                rangedShooterCounts.TryGetValue(unit.Target, out int count);
                rangedShooterCounts[unit.Target] = count + 1;
            }
        }

        /// <summary>그 유닛이 other를 고를 때 거리에 곱하는 분산 배율. 분산을 쓰지 않으면 1.</summary>
        internal static float Factor(UnitCombatAI unit, CharacterActor other)
        {
            UnitAISettings settings = unit.Settings;
            if (!settings.TargetSpread || other == null || other.Profile == null) return 1f;
            Refresh();
            if (unit.IsRangedUnit)
            {
                rangedShooterCounts.TryGetValue(other, out int shooters);
                if (ReferenceEquals(other, unit.Target)) shooters--;
                return TargetSpreadRules.OverkillFactor(shooters, settings.RangedOverkillThreshold,
                    settings.RangedOverkillDistanceFactor, TargetSpreadRules.IsFocusTarget(other.Threat, other.IsBoss));
            }
            CharacterActor actor = unit.Actor;
            if (!settings.MeleeSlots || actor.Profile.AttackKind != AttackKind.Melee) return 1f;
            innerSlotCounts.TryGetValue(other, out int taken);
            if (UnitCombatAI.MeleeSlots.TryGet(unit, other, out int ring, out _) && ring == MeleeRingRules.InnerRing) taken--;
            float inner = MeleeRingRules.InnerRadius(other.Profile.Radius, actor.Profile.Radius, settings.MeleeSlotGap,
                actor.Stats.GetValue(StatType.AttackRange));
            int capacity = MeleeRingRules.SlotCount(inner, settings.MeleeSlotSpacing);
            return TargetSpreadRules.CongestionFactor(taken, capacity, settings.MeleeCongestionDistanceFactor);
        }
    }
}
