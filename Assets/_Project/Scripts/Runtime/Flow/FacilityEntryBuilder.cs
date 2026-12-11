using System;
using System.Collections.Generic;
using ProjectNeo.Characters;
using ProjectNeo.Economy;
using ProjectNeo.Facilities;
using ProjectNeo.Run;
using ProjectNeo.Squads;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 시설 종류별 타일 목록(<see cref="FacilityEntry"/>)을 런 상태에서 조립한다(<see cref="GameFacilities"/> 도우미).
    /// </summary>
    internal static class FacilityEntryBuilder
    {
        public static void Build(GameFacilities owner, FacilityType type, RunState state,
            Func<ItemDefinition, bool> isRecipeAvailable,
            List<FacilityEntry> offerEntries, List<FacilityEntry> storageEntries)
        {
            offerEntries.Clear();
            storageEntries.Clear();
            switch (type)
            {
                case FacilityType.Shop:
                    if (state.Shop != null) BuildShop(owner, state, offerEntries, storageEntries);
                    break;
                case FacilityType.Tavern:
                    BuildTavern(owner, state, offerEntries);
                    break;
                case FacilityType.TrainingGround:
                    BuildBarracks(owner, state, offerEntries);
                    break;
                case FacilityType.Smithy:
                    if (state.Shop != null) BuildSmithy(owner, state, isRecipeAvailable, offerEntries, storageEntries);
                    break;
                case FacilityType.HeroHall:
                    BuildHeroHall(owner, state, offerEntries);
                    break;
            }
        }

        public static List<ItemInstance> EquipmentIn(Inventory inventory)
        {
            var equipment = new List<ItemInstance>();
            foreach (ItemInstance item in inventory.Items)
                if (item.Definition.Kind == ItemKind.Equipment) equipment.Add(item);
            return equipment;
        }

        static void BuildShop(GameFacilities owner, RunState state,
            List<FacilityEntry> offerEntries, List<FacilityEntry> storageEntries)
        {
            IReadOnlyList<ItemDefinition> stock = state.Shop.Stock;
            for (int i = 0; i < stock.Count; i++)
            {
                int index = i;
                ItemDefinition item = stock[i];
                bool locked = state.Shop.IsLocked(index);
                Cost price = state.Shop.GetBuyPrice(item);
                offerEntries.Add(new FacilityEntry
                {
                    Name = item.DisplayName, Sub = FacilityText.Describe(price), Tag = locked ? "잠금" : null, Icon = item.Icon,
                    Price = FacilityText.Describe(price), Detail = FacilityText.DescribeItem(item),
                    Dim = state.Wallet.Gold < price.gold,
                    Action = "구매", OnAction = () => owner.TryBuy(index),
                    Second = locked ? "잠금 해제" : "잠금", OnSecond = () => owner.TryToggleLock(index),
                });
            }
            IReadOnlyList<ItemInstance> items = state.Inventory.Items;
            for (int i = 0; i < items.Count; i++)
            {
                int index = i;
                ItemInstance item = items[i];
                int sell = state.Shop.GetInstanceSellPrice(item);
                storageEntries.Add(new FacilityEntry
                {
                    Name = item.DisplayName, Sub = $"판매 {sell}골드", Icon = item.Definition.Icon, Price = $"{sell}골드",
                    Detail = FacilityText.DescribeItem(item.Definition), Action = "판매", OnAction = () => owner.TrySell(index),
                });
            }
        }

        static void BuildTavern(GameFacilities owner, RunState state, List<FacilityEntry> offerEntries)
        {
            IReadOnlyList<HeroDefinition> offers = state.TavernOffers;
            for (int i = 0; i < offers.Count; i++)
            {
                int index = i;
                HeroDefinition hero = offers[i];
                bool locked = state.IsTavernLocked(index);
                offerEntries.Add(new FacilityEntry
                {
                    Name = hero.DisplayName, Sub = $"{hero.Tier}티어 · {FacilityText.Gold(hero.HireCost)}", Price = FacilityText.Gold(hero.HireCost),
                    Icon = hero.Portrait,
                    Tag = locked ? "잠금" : null,
                    Stats = hero.BaseStats, Detail = FacilityText.DescribeSkills(hero),
                    Dim = state.Wallet.Gold < hero.HireCost.gold,
                    Action = "고용", OnAction = () => owner.TryHire(index),
                    Second = locked ? "잠금 해제" : "잠금", OnSecond = () => owner.TryToggleLock(index),
                });
            }
        }

        static void BuildBarracks(GameFacilities owner, RunState state, List<FacilityEntry> offerEntries)
        {
            IReadOnlyList<SoldierDefinition> soldiers = state.RecruitableSoldiers;
            for (int i = 0; i < soldiers.Count; i++)
            {
                int index = i;
                SoldierDefinition soldier = soldiers[i];
                if (soldier == null) continue;
                offerEntries.Add(new FacilityEntry
                {
                    Name = soldier.DisplayName, Sub = FacilityText.Gold(soldier.RecruitCost), Price = FacilityText.Gold(soldier.RecruitCost),
                    Stats = soldier.BaseStats, Icon = soldier.Portrait,
                    Dim = state.Wallet.Gold < soldier.RecruitCost.gold,
                    Action = "모집", OnAction = () => owner.TryRecruit(index),
                });
            }
        }

        static void BuildSmithy(GameFacilities owner, RunState state, Func<ItemDefinition, bool> isRecipeAvailable,
            List<FacilityEntry> offerEntries, List<FacilityEntry> storageEntries)
        {
            IReadOnlyList<CraftingRecipe> recipes = state.CraftableRecipes(isRecipeAvailable);
            float craftHours = state.PrepTime?.CraftHours ?? 0f;
            for (int i = 0; i < recipes.Count; i++)
            {
                int index = i;
                CraftingRecipe recipe = recipes[i];
                offerEntries.Add(new FacilityEntry
                {
                    Name = recipe.item.DisplayName, Sub = FacilityText.Gold(recipe.cost), Icon = recipe.item.Icon,
                    Price = FacilityText.Gold(recipe.cost),
                    Detail = FacilityText.DescribeItem(recipe.item) + "\n\n" + FacilityText.CostLines(recipe.cost, state, craftHours, RunState.DirectActionArtisans),
                    Dim = !state.Wallet.CanAfford(recipe.cost),
                    Action = "제작", OnAction = () => owner.TryCraft(index),
                });
            }
            List<ItemInstance> equipment = EquipmentIn(state.Inventory);
            float upgradeHours = state.PrepTime?.UpgradeHours ?? 0f;
            for (int i = 0; i < equipment.Count; i++)
            {
                int index = i;
                ItemInstance item = equipment[i];
                EquipmentUpgradeCheck check = state.CheckUpgradeEquipment(item);
                Cost cost = default;
                bool hasCost = state.EquipmentUpgrades != null && state.EquipmentUpgrades.TryGetNextCost(item, out cost);
                string upgrade = check == EquipmentUpgradeCheck.MaximumLevel ? $"강화 최대 +{state.MaxEquipmentUpgrade}"
                    : hasCost ? $"+{item.UpgradeLevel + 1} 강화\n" + FacilityText.CostLines(cost, state, upgradeHours, RunState.DirectActionArtisans)
                    : FacilityText.UpgradeReason(check);
                int sell = state.Shop.GetInstanceSellPrice(item);
                bool canTry = check == EquipmentUpgradeCheck.Allowed || check == EquipmentUpgradeCheck.NotEnoughFunds
                    || check == EquipmentUpgradeCheck.NotEnoughTime;
                storageEntries.Add(new FacilityEntry
                {
                    Name = item.DisplayName, Sub = $"판매 {sell}골드", Icon = item.Definition.Icon,
                    Tag = item.UpgradeLevel > 0 ? $"+{item.UpgradeLevel}" : null, Price = $"판매 {sell}골드",
                    Detail = FacilityText.DescribeItem(item.Definition) + "\n\n" + upgrade, Dim = !canTry,
                    Action = "강화", OnAction = () => owner.TryUpgradeEquipment(index), CanAct = canTry,
                    Second = "판매", OnSecond = () => owner.TrySellEquipment(index),
                });
            }
        }

        static void BuildHeroHall(GameFacilities owner, RunState state, List<FacilityEntry> offerEntries)
        {
            IReadOnlyList<RunHero> heroes = state.GradedHeroes;
            for (int i = 0; i < heroes.Count; i++)
            {
                int index = i;
                RunHero hero = heroes[i];
                string role = state.LeadingSquadOf(hero) is Squad<RunUnit> squad ? $"{state.IndexOf(squad) + 1}부대 대장" : "예비";
                bool canGrow = state.TryGetNextGradeStep(hero, out HeroGradeStep step);
                string grow = canGrow
                    ? $"EXP {hero.Exp} / {step.expRequired}\n\n" + FacilityText.CostLines(step.cost, state, state.PromotionHours)
                    : "최고 등급입니다.";
                offerEntries.Add(new FacilityEntry
                {
                    Name = hero.Definition.DisplayName, Sub = $"{hero.Grade}등급 · {role}", Icon = hero.Definition.Portrait,
                    Price = canGrow ? FacilityText.Gold(step.cost) : string.Empty,
                    Stats = hero.Definition.BaseStats, Detail = $"{role}\n{grow}",
                    Dim = !canGrow || hero.Exp < step.expRequired,
                    // 최고 등급이 아니면 눌러서 모자란 이유(경험치·골드·시간)를 볼 수 있게 둔다.
                    Action = "승급", OnAction = () => owner.TryPromote(index), CanAct = canGrow,
                });
            }
        }
    }
}
