using System.Collections.Generic;
using System.Text;
using ProjectNeo.Economy;
using ProjectNeo.Run;
using ProjectNeo.Skills;
using ProjectNeo.Stats;
using UnityEngine;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 장비·스킬 창(<see cref="GameEquipment"/>)에서 쓰는 스탯 미리보기·툴팁·스킬 설명 문자열 도우미.
    /// </summary>
    internal static class EquipmentWindowText
    {
        public static readonly StatType[] ShownStats =
        {
            StatType.MaxHealth, StatType.Attack, StatType.Defense, StatType.AttackSpeed, StatType.MoveSpeed,
        };

        const string Up = "#8FD16A";
        const string Down = "#E57A6A";
        const string Dim = "#9C927C";

        public static List<ItemInstance> InventoryGear(RunState state)
        {
            var gear = new List<ItemInstance>();
            if (state == null) return gear;
            foreach (ItemInstance item in state.Inventory.Items)
                if (item.Definition.Kind == ItemKind.Equipment) gear.Add(item);
            return gear;
        }

        public static string SlotCountText(Characters.Character character) =>
            $"장비 칸 {character.Equipment.Count} / {character.Slots.Count}";

        public static string BuildListStatus(RunState state, RunHero hero)
        {
            Characters.Character character = hero.Character;
            var text = new StringBuilder(state.Heroes.Count > 1 ? $"{character.Definition.DisplayName} · " : string.Empty);
            text.Append(SlotCountText(character)).Append('\n');
            for (int i = 0; i < ShownStats.Length; i++)
            {
                if (i > 0) text.Append(" · ");
                text.Append($"{StatName(ShownStats[i])} {character.Stats.GetValue(ShownStats[i]):0.##}");
            }
            return text.ToString();
        }

        public static string BuildStatsPreview(RunHero hero, ItemInstance item, bool hoveredWorn)
        {
            StatSheet sheet = hero.Character.Stats;
            // 보관함 장비는 같은 칸의 장비와 바꿔 끼므로 그 장비 효과를 빼고 계산한다.
            ItemInstance occupant = item != null && !hoveredWorn ? hero.Character.EquippedIn(item.Definition.Slot) : null;
            var text = new StringBuilder();
            foreach (StatType stat in ShownStats)
            {
                float now = sheet.GetValue(stat);
                text.Append(StatName(stat)).Append(" <pos=58%>");
                // 미리 보기는 바뀐 뒤의 최종 값을 그 자리에 색으로 보인다(사용자 2026-11-23).
                // 손에 들지 않은 활·무기의 능력치는 지금 붙지 않으므로 미리 보기에도 넣지 않는다(COMBAT-20).
                float after = item == null || !hero.Character.IsInHand(item.Definition.Slot) ? now
                    : hoveredWorn ? sheet.GetValueWith(stat, null, item) : sheet.GetValueWith(stat, item.EquipModifiers, occupant);
                float delta = after - now;
                if (Mathf.Abs(delta) > 0.001f) text.Append($"<color={(delta > 0f ? Up : Down)}>{after:0.##}</color>");
                else text.Append(now.ToString("0.##"));
                text.Append('\n');
            }
            return text.ToString().TrimEnd('\n');
        }

        public static string BuildTooltipText(ItemInstance item)
        {
            // 이름·종류 한 줄, 효과는 한 줄에 하나씩(효과가 많아도 툴팁이 늘어난다). 클릭 안내는 쓰지 않는다(사용자 2026-11-23).
            var tip = new StringBuilder($"<b>{item.DisplayName}</b>  <color={Dim}>{EquipmentSlots.DisplayName(item.Definition.Slot)}</color>");
            if (item.EquipModifiers.Count == 0) tip.Append($"\n<color={Dim}>효과 없음</color>");
            foreach (StatModifier modifier in item.EquipModifiers) tip.Append("\n").Append(DescribeModifier(modifier));
            return tip.ToString();
        }

        public static string SkillDetail(SkillDefinition skill, RunHero hero, GameSkills skills, int slot, bool locked)
        {
            var text = new StringBuilder();
            text.Append($"<color=#E3BB71><size=120%>{skill.DisplayName}</size></color>");
            if (locked) text.Append($"  <color={Dim}>{slot + 1}등급에 열림</color>");
            else text.Append($"  <color={Dim}>{CastKey(skills, hero, slot).Replace("+", " + ")}</color>");
            text.Append('\n').Append($"<color={Dim}>{SkillInfo(skill)}</color>");
            if (skill.Description.Length > 0) text.Append('\n').Append(skill.Description);
            return text.ToString();
        }

        public static string SkillInfo(SkillDefinition skill)
        {
            var parts = new List<string> { $"쿨다운 {skill.Cooldown:0.#}초" };
            bool aimed = skill.TargetMode == SkillTargetMode.AimPoint || skill.TargetMode == SkillTargetMode.TargetUnit;
            if (aimed && skill.Range > 0f) parts.Add($"사거리 {skill.Range:0.#}m");
            if (skill.TargetMode != SkillTargetMode.TargetUnit && skill.Radius > 0f) parts.Add($"범위 {skill.Radius:0.#}m");
            parts.Add(skill.TargetMode switch
            {
                SkillTargetMode.Self => "자기 주변",
                SkillTargetMode.AimPoint => "조준 지점",
                SkillTargetMode.TargetUnit => "대상 하나",
                SkillTargetMode.OwnSquad => "자기 부대",
                _ => string.Empty,
            });
            return string.Join(" · ", parts);
        }

        // 플레이어는 스킬 키만, 영웅은 보조 키 + 스킬 키로 쓴다.
        public static string CastKey(GameSkills skills, RunHero hero, int slot) =>
            hero.IsPlayer ? SlotKey(skills, slot) : $"{ModifierKey(skills)}+{SlotKey(skills, slot)}";

        public static string DescribeSkill(SkillDefinition skill) => $"{skill.DisplayName} · 쿨다운 {skill.Cooldown:0.#}초";

        public static string DescribeModifier(StatModifier modifier) =>
            StatName(modifier.stat) + " " + (modifier.kind == ModifierKind.Percent ? $"{modifier.value * 100f:+0;-0}%" : $"{modifier.value:+0.##;-0.##}");

        public static string DescribeItem(ItemInstance item)
        {
            IReadOnlyList<StatModifier> modifiers = item.EquipModifiers;
            if (modifiers.Count == 0) return "효과 없음";
            var text = new StringBuilder();
            foreach (StatModifier modifier in modifiers)
            {
                if (text.Length > 0) text.Append(", ");
                text.Append(StatName(modifier.stat)).Append(' ');
                text.Append(modifier.kind == ModifierKind.Percent ? $"{modifier.value * 100f:+0;-0}%" : $"{modifier.value:+0.##;-0.##}");
            }
            return text.ToString();
        }

        public static string StatName(StatType stat) => stat switch
        {
            StatType.MaxHealth => "최대 체력",
            StatType.Attack => "공격력",
            StatType.Defense => "방어력",
            StatType.AttackSpeed => "공격 속도",
            StatType.MoveSpeed => "이동 속도",
            StatType.AttackRange => "사거리",
            StatType.AimSpread => "탄퍼짐",
            _ => stat.ToString(),
        };

        static string SlotKey(GameSkills skills, int slot)
        {
            string key = skills != null ? skills.KeyOf(slot) : string.Empty;
            return string.IsNullOrEmpty(key) ? (slot + 1).ToString() : key;
        }

        static string ModifierKey(GameSkills skills) => skills != null ? skills.ModifierKey : "Alt";
    }
}
