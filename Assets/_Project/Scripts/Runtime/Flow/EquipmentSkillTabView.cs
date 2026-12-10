using System.Collections.Generic;
using ProjectNeo.Run;
using ProjectNeo.Skills;
using ProjectNeo.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 장비 창의 삼각형 스킬 탭과 자동 사용 색 판을 그리는 협력자(<see cref="GameEquipment"/> 소유).
    /// </summary>
    internal sealed class EquipmentSkillTabView
    {
        // 켜짐: 초록 판에 밝은 글자. 꺼짐: 회색 판에 흐린 글자.
        static readonly Color AutoOnPlate = new Color32(0x2F, 0x6B, 0x3A, 0xFF);
        static readonly Color AutoOffPlate = new Color32(0x3A, 0x3D, 0x40, 0xFF);
        static readonly Color AutoOnText = new Color32(0xF2, 0xEA, 0xD8, 0xFF);
        static readonly Color AutoOffText = new Color32(0xA8, 0xA4, 0x9A, 0xFF);

        public bool AutoPlateShowsOn { get; private set; }

        public void Rebuild(GameEquipment owner, RunHero hero, GameSkills skills, ref int selectedSkill)
        {
            IReadOnlyList<SkillDefinition> fixedSkills = hero.Definition.Skills;
            int open = SkillSlotRules.HeroSlots(hero.Grade);
            if (fixedSkills == null || selectedSkill >= fixedSkills.Count || fixedSkills[selectedSkill] == null) selectedSkill = 0;
            SkillCircleView[] circles = owner.SkillCircleViews;
            for (int i = 0; i < circles.Length; i++)
            {
                SkillCircleView circle = circles[i];
                if (circle == null) continue;
                SkillDefinition skill = fixedSkills != null && i < fixedSkills.Count ? fixedSkills[i] : null;
                if (skill == null) { circle.Hide(); continue; }
                int slot = i;
                circle.Show(skill.DisplayName, skill.Icon, i + 1, i >= open, i == selectedSkill, () => owner.SelectSkill(slot));
            }
            SkillDefinition chosen = fixedSkills != null && selectedSkill < fixedSkills.Count ? fixedSkills[selectedSkill] : null;
            owner.SkillDetailLabel.text = chosen == null
                ? "스킬이 없습니다."
                : EquipmentWindowText.SkillDetail(chosen, hero, skills, selectedSkill, selectedSkill >= open);
            if (!hero.IsPlayer)
            {
                AutoPlateShowsOn = hero.SkillAuto;
                PaintAutoPlate(owner.AutoPlateButton, hero.SkillAuto);
            }
        }

        static void PaintAutoPlate(Button autoPlate, bool on)
        {
            if (autoPlate == null) return;
            if (autoPlate.targetGraphic != null) autoPlate.targetGraphic.color = on ? AutoOnPlate : AutoOffPlate;
            TMP_Text label = autoPlate.GetComponentInChildren<TMP_Text>(true);
            if (label == null) return;
            label.text = on ? "자동 사용 켜짐" : "자동 사용 꺼짐";
            label.color = on ? AutoOnText : AutoOffText;
        }
    }
}
