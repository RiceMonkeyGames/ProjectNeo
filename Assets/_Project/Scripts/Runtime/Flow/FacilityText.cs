using System.Collections.Generic;
using System.Text;
using ProjectNeo.Characters;
using ProjectNeo.Economy;
using ProjectNeo.Facilities;
using ProjectNeo.Run;
using ProjectNeo.Stats;
using ProjectNeo.Walls;
using UnityEngine;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 시설 팝업에서 쓰는 안내·거절 사유·비용·능력치 문자열 형식(<see cref="GameFacilities"/>의 순수 텍스트 도우미).
    /// </summary>
    internal static class FacilityText
    {
        public static string Reason(HireCheck check) => check switch
        {
            HireCheck.BattlePending => "전투 중에는 고용할 수 없습니다.",
            HireCheck.NoSquad => "대장을 맡길 부대가 없습니다.",
            HireCheck.NotEnoughFunds => "자금이 부족합니다.",
            _ => "고용하지 못했습니다.",
        };

        public static string Reason(TavernRerollCheck check, int cost) => check switch
        {
            TavernRerollCheck.BattlePending => "전투 중에는 리롤할 수 없습니다.",
            TavernRerollCheck.NoOpenSlot => "모든 칸이 잠겨 있습니다.",
            TavernRerollCheck.NotEnoughFunds => $"자금 부족: {cost}골드",
            _ => "지금은 리롤할 수 없습니다.",
        };

        public static string Reason(ShopRerollCheck check, int cost) => check switch
        {
            ShopRerollCheck.BattlePending => "전투 중에는 리롤할 수 없습니다.",
            ShopRerollCheck.NotEnoughFunds => $"자금 부족: {cost}골드",
            _ => "지금은 리롤할 수 없습니다.",
        };

        public static string Reason(ShopLockCheck check, int maxLocked) => check switch
        {
            ShopLockCheck.BattlePending => "전투 중에는 잠금을 바꿀 수 없습니다.",
            ShopLockCheck.LimitReached => $"잠금 한도: {maxLocked}개.",
            _ => "지금은 잠금을 바꿀 수 없습니다.",
        };

        public static string Reason(TavernLockCheck check, int maxLocked) => check switch
        {
            TavernLockCheck.BattlePending => "전투 중에는 잠금을 바꿀 수 없습니다.",
            TavernLockCheck.LimitReached => $"잠금 한도: {maxLocked}명.",
            _ => "지금은 잠금을 바꿀 수 없습니다.",
        };

        public static string UpgradeReason(EquipmentUpgradeCheck check) => check switch
        {
            EquipmentUpgradeCheck.MaximumLevel => "이 대장간에서 할 수 있는 최고 강화 단계입니다.",
            EquipmentUpgradeCheck.NotEnoughFunds => "자금이 부족합니다.",
            EquipmentUpgradeCheck.NotOwned => "먼저 장비를 벗어 보관함에 넣으세요.",
            EquipmentUpgradeCheck.MissingCostData => "이 단계의 강화 재료 데이터가 없습니다.",
            EquipmentUpgradeCheck.NotConfigured => "강화 설정이 없습니다.",
            EquipmentUpgradeCheck.BattlePending => "전투 중에는 강화할 수 없습니다.",
            EquipmentUpgradeCheck.NotEnoughTime => "시간이 부족합니다.",
            _ => "이 장비는 강화할 수 없습니다.",
        };

        public static string Reason(CraftCheck check) => check switch
        {
            CraftCheck.BattlePending => "전투 중에는 제작할 수 없습니다.",
            CraftCheck.NotCraftable => "이 대장간 레벨에서는 제작할 수 없습니다.",
            CraftCheck.NotEnoughFunds => "자금이 부족합니다.",
            CraftCheck.NotEnoughTime => "시간이 부족합니다.",
            _ => "제작하지 못했습니다.",
        };

        public static string Reason(HeroPromoteCheck check) => check switch
        {
            HeroPromoteCheck.BattlePending => "전투 중에는 승급할 수 없습니다.",
            HeroPromoteCheck.MaxGrade => "이미 최고 등급입니다.",
            HeroPromoteCheck.NotEnoughExp => "EXP가 부족합니다. 영웅은 부대 대장으로 전투에서 이기면 EXP를 얻습니다.",
            HeroPromoteCheck.NotEnoughFunds => "자금이 부족합니다.",
            HeroPromoteCheck.NotEnoughTime => "시간이 부족합니다.",
            HeroPromoteCheck.NotConfigured => "승급 설정이 없습니다.",
            _ => "이 영웅은 승급할 수 없습니다.",
        };

        public static string Reason(RecruitCheck check) => check switch
        {
            RecruitCheck.BattlePending => "전투 중에는 모집할 수 없습니다.",
            RecruitCheck.NotRecruitable => "이 훈련장 레벨에서는 모집할 수 없습니다.",
            RecruitCheck.NotEnoughFunds => "자금이 부족합니다.",
            _ => "모집하지 못했습니다.",
        };

        public static string OfferCaption(FacilityType type) => type switch
        {
            FacilityType.Shop => "매물",
            FacilityType.Tavern => "고용",
            FacilityType.TrainingGround => "모집",
            FacilityType.Smithy => "제작",
            FacilityType.HeroHall => "승급",
            _ => string.Empty,
        };

        public static string StorageCaption(FacilityType type) => type == FacilityType.Smithy ? "장비" : "보관함";

        public static string EmptyText(FacilityType type, bool storage) => storage
            ? (type == FacilityType.Smithy ? "강화하거나 팔 장비가 없습니다." : "보관함이 비어 있습니다.")
            : type switch
            {
                FacilityType.Shop => "살 수 있는 물건이 없습니다.",
                FacilityType.Tavern => "고용할 수 있는 영웅이 없습니다.",
                FacilityType.TrainingGround => "모집할 수 있는 병사가 없습니다.",
                FacilityType.Smithy => "제작할 수 있는 장비가 없습니다.",
                FacilityType.HeroHall => "아직 영웅이 없습니다. 주점에서 고용하세요.",
                _ => string.Empty,
            };

        public static string FacilityInfo(FacilityType type, FacilityState facility, RunState state) => type switch
        {
            FacilityType.Shop => $"매물은 준비마다 바뀝니다.\n잠근 매물은 리롤해도 남습니다 (최대 {state.ShopMaxLocked}개).",
            FacilityType.TrainingGround => DescribeTraining(facility) + $"\n보관 병사 {state.StoredSoldiers.Count}명",
            FacilityType.Smithy => DescribeSmithy(facility, state),
            FacilityType.Tavern => DescribeTavern(facility) + $"\n잠근 영웅은 리롤해도 남습니다 (최대 {state.TavernMaxLocked}명).",
            FacilityType.HeroHall => DescribeHeroHall(state),
            FacilityType.Defense => DescribeDefense(facility),
            _ => Purpose(type) + "\n시설 기능과 업그레이드 효과는 나중에 추가됩니다.",
        };

        public static string DescribeGradeBonus(RunState state)
        {
            HeroPromotionSettings settings = state.HeroPromotion;
            if (settings == null) return "승급 설정이 없습니다.";
            return "등급마다: " + DescribeModifiers(settings.BonusPerGrade) + $" · 스킬 칸 +1 (최대 {settings.MaxGrade}등급)";
        }

        public static string DescribeItem(ItemDefinition item)
        {
            if (item == null) return string.Empty;
            if (item.Kind == ItemKind.Consumable)
                return item.UseHealRatio > 0f ? $"소모품 · 체력 {item.UseHealRatio * 100f:0}% 회복" : "소모품";
            if (item.Kind != ItemKind.Equipment) return string.Empty;
            return SlotName(item.Slot) + "\n" + DescribeModifiers(item.EquipModifiers);
        }

        public static string SlotName(EquipmentSlot slot) => slot switch
        {
            EquipmentSlot.Weapon => "무기",
            EquipmentSlot.Offhand => "보조",
            EquipmentSlot.Armor => "갑옷",
            EquipmentSlot.Accessory => "장신구",
            EquipmentSlot.Helmet => "투구",
            EquipmentSlot.Bow => "활",
            _ => slot.ToString(),
        };

        public static string DescribeSkills(HeroDefinition hero)
        {
            if (hero.Skills == null || hero.Skills.Count == 0) return string.Empty;
            var text = new StringBuilder("스킬: ");
            bool first = true;
            foreach (var skill in hero.Skills)
            {
                if (skill == null) continue;
                if (!first) text.Append(" · ");
                text.Append(skill.DisplayName);
                first = false;
            }
            return text.ToString();
        }

        public static string StatText(IReadOnlyList<StatValue> stats, StatType type)
        {
            foreach (StatValue stat in stats)
                if (stat.stat == type) return $"{stat.value:0.#}";
            return "-";
        }

        public static string DescribeDefense(FacilityState facility)
        {
            if (CastleTierRules.IsTiered(facility.Definition))
                return CastleTierRules.Describe(facility.Definition, facility.Level, string.Empty);
            var text = new StringBuilder("성벽 위: " + DescribeBattlement(facility.Current.battlementStyle));
            if (!facility.IsMaxLevel)
            {
                BattlementStyle next = facility.Definition.Levels[facility.Level + 1].battlementStyle;
                if (next != facility.Current.battlementStyle)
                    text.Append("\n다음 레벨: " + DescribeBattlement(next) + ". 모든 성벽에 한꺼번에 적용됩니다.");
            }
            text.Append("\n흉벽은 맨 위층 바깥 가장자리에 섭니다. 아군은 자기 흉벽 너머로 쏠 수 있습니다.");
            return text.ToString();
        }

        public static string DescribeBattlement(BattlementStyle style) => style switch
        {
            BattlementStyle.Parapet => "낮은 흉벽 (돌 뒤에 웅크리면 숨음, 사이는 트임)",
            BattlementStyle.Crenellated => "총안 흉벽 (돌출부가 화살과 시야를 막음)",
            _ => "none",
        };

        public static string DescribeTavern(FacilityState facility)
        {
            var text = new StringBuilder("영웅 목록은 준비마다 바뀝니다.");
            if (!facility.IsMaxLevel) text.Append("\n업그레이드하면 더 높은 티어 영웅이 나옵니다.");
            return text.ToString();
        }

        public static string DescribeHeroHall(RunState state) =>
            "대장으로 전투에 이기면 EXP를 얻고, EXP가 차면 승급합니다.\n" + DescribeGradeBonus(state);

        public static string DescribeSmithy(FacilityState facility, RunState state)
        {
            var text = new StringBuilder($"레벨마다 정해진 장비를 만듭니다.\n장비 탭: 강화 (최대 +{state.MaxEquipmentUpgrade}) · 판매");
            if (!facility.IsMaxLevel)
            {
                List<CraftingRecipe> next = facility.Definition.Levels[facility.Level + 1].recipes;
                text.Append($"\n다음 레벨: 제작법 {(next != null ? next.Count : 0)}개");
            }
            return text.ToString();
        }

        public static string DescribeTraining(FacilityState facility)
        {
            var text = new StringBuilder("훈련 보너스 (모든 병사): " + DescribeModifiers(SoldierTraining.ModifiersOf(facility)));
            if (!facility.IsMaxLevel)
                text.Append("\n다음 레벨: " + DescribeModifiers(facility.Definition.Levels[facility.Level + 1].soldierModifiers));
            return text.ToString();
        }

        public static string DescribeModifiers(IEnumerable<StatModifier> modifiers)
        {
            var text = new StringBuilder();
            if (modifiers != null)
                foreach (StatModifier modifier in modifiers)
                {
                    if (text.Length > 0) text.Append(" · ");
                    string amount = modifier.kind == ModifierKind.Percent ? $"{modifier.value * 100f:+0;-0}%" : $"{modifier.value:+0.#;-0.#}";
                    text.Append(StatName(modifier.stat) + " " + amount);
                }
            return text.Length > 0 ? text.ToString() : "없음";
        }

        public static string StatName(StatType stat) => stat switch
        {
            StatType.MaxHealth => "체력",
            StatType.Attack => "공격력",
            StatType.Defense => "방어력",
            StatType.AttackSpeed => "공격 속도",
            StatType.MoveSpeed => "이동 속도",
            StatType.AttackRange => "사거리",
            StatType.AimSpread => "탄퍼짐",
            _ => stat.ToString(),
        };

        public static string Gold(Cost cost) => $"{Mathf.Max(0, cost.gold)}골드";

        public static string WorkTime(RunState state, float hours, int artisans)
        {
            if (state == null || state.PrepTime == null || hours <= 0f) return string.Empty;
            return artisans > 0 ? $" · {hours:0.#}시간 · 장인 {artisans}명" : $" · {hours:0.#}시간";
        }

        public static string CostLines(Cost cost, RunState state, float hours, int artisans = 0)
        {
            const string Short = "<color=#D98A7A>", End = "</color>";
            Wallet wallet = state.Wallet;
            int gold = Mathf.Max(0, cost.gold);
            var text = new StringBuilder("필요");
            string line = $"\n· {gold}골드 (보유 {wallet.Gold})";
            text.Append(wallet.Gold < gold ? Short + line + End : line);
            if (cost.materials != null)
                foreach (MaterialAmount entry in cost.materials)
                {
                    if (entry.material == null || entry.amount <= 0) continue;
                    int owned = wallet.GetMaterial(entry.material);
                    line = $"\n· {entry.material.DisplayName} {entry.amount} (보유 {owned})";
                    text.Append(owned < entry.amount ? Short + line + End : line);
                }
            if (state.PrepTime != null && hours > 0f)
                text.Append(artisans > 0 ? $"\n· 준비 시간 {hours:0.#}시간 · 장인 {artisans}명" : $"\n· 준비 시간 {hours:0.#}시간");
            return text.ToString();
        }

        public static string Describe(Cost cost)
        {
            var text = new StringBuilder($"{Mathf.Max(0, cost.gold)}골드");
            if (cost.materials != null)
                foreach (MaterialAmount entry in cost.materials)
                    if (entry.material != null && entry.amount > 0) text.Append($" · {entry.material.DisplayName} {entry.amount}");
            return text.ToString();
        }

        public static string DescribeWallet(Wallet wallet)
        {
            var text = new StringBuilder($"골드 {wallet.Gold}");
            foreach (KeyValuePair<MaterialDefinition, int> material in wallet.Materials)
                if (material.Key != null && material.Value > 0) text.Append($" · {material.Key.DisplayName} {material.Value}");
            return text.ToString();
        }

        public static string Purpose(FacilityType type) => type switch
        {
            FacilityType.Tavern => "영웅 고용",
            FacilityType.Shop => "아이템 사기 / 팔기",
            FacilityType.TrainingGround => "병사 모집 / 훈련",
            FacilityType.Smithy => "장비 제작 / 강화 / 판매",
            FacilityType.Defense => "성벽 / 무기 준비",
            FacilityType.HeroHall => "영웅 승급",
            _ => string.Empty,
        };
    }
}
