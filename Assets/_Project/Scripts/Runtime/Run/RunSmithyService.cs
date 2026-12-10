using System;
using System.Collections.Generic;
using ProjectNeo.Economy;
using ProjectNeo.Facilities;

namespace ProjectNeo.Run
{
    /// <summary>
    /// 런의 대장간 제작·장비 강화·장비 판매 규칙을 담당하는 협력자(<see cref="RunState"/> 소유).
    /// </summary>
    internal sealed class RunSmithyService
    {
        public EquipmentUpgrade EquipmentUpgrades { get; private set; }

        public int MaxEquipmentUpgrade(RunState state) =>
            state.Smithy != null && EquipmentUpgrades != null
                ? EquipmentUpgrades.GetMaxLevel(state.Smithy.Level) : 0;

        public void SetupEquipmentUpgrades(EquipmentUpgradeSettings settings)
        {
            if (EquipmentUpgrades == null && settings != null) EquipmentUpgrades = new EquipmentUpgrade(settings);
        }

        public IReadOnlyList<CraftingRecipe> CraftableRecipes(RunState state, Func<ItemDefinition, bool> isAvailable)
        {
            var result = new List<CraftingRecipe>();
            List<CraftingRecipe> recipes = state.Smithy?.Current.recipes;
            if (recipes == null) return result;
            foreach (CraftingRecipe recipe in recipes)
                if (recipe.item != null && (isAvailable == null || isAvailable(recipe.item))) result.Add(recipe);
            return result;
        }

        public CraftCheck CheckCraft(RunState state, ItemDefinition item, Func<ItemDefinition, bool> isAvailable)
        {
            if (state.HasPendingBattle) return CraftCheck.BattlePending;
            if (!TryFindRecipe(state, item, isAvailable, out CraftingRecipe recipe)) return CraftCheck.NotCraftable;
            if (!state.Wallet.CanAfford(recipe.cost)) return CraftCheck.NotEnoughFunds;
            if (!state.HasPrepTime(state.CraftHours)) return CraftCheck.NotEnoughTime;
            return CraftCheck.Ok;
        }

        public ItemInstance TryCraft(RunState state, ItemDefinition item, Func<ItemDefinition, bool> isAvailable)
        {
            if (CheckCraft(state, item, isAvailable) != CraftCheck.Ok) return null;
            TryFindRecipe(state, item, isAvailable, out CraftingRecipe recipe);
            if (!state.Wallet.TrySpend(recipe.cost)) return null;
            state.TrySpendPrepTime(state.CraftHours, RunState.DirectActionArtisans);
            ItemInstance crafted = state.Inventory.Add(item);
            state.NotifyChanged();
            return crafted;
        }

        public EquipmentUpgradeCheck CheckUpgradeEquipment(RunState state, ItemInstance item)
        {
            if (state.HasPendingBattle) return EquipmentUpgradeCheck.BattlePending;
            if (EquipmentUpgrades == null) return EquipmentUpgradeCheck.NotConfigured;
            if (state.Smithy == null) return EquipmentUpgradeCheck.NoSmithy;
            EquipmentUpgradeCheck check = EquipmentUpgrades.Check(item, state.Inventory, state.Wallet, state.Smithy.Level);
            if (check == EquipmentUpgradeCheck.Allowed && !state.HasPrepTime(state.UpgradeHours))
                return EquipmentUpgradeCheck.NotEnoughTime;
            return check;
        }

        public bool TryUpgradeEquipment(RunState state, ItemInstance item)
        {
            if (CheckUpgradeEquipment(state, item) != EquipmentUpgradeCheck.Allowed) return false;
            if (!EquipmentUpgrades.TryUpgrade(item, state.Inventory, state.Wallet, state.Smithy.Level)) return false;
            state.TrySpendPrepTime(state.UpgradeHours, RunState.DirectActionArtisans);
            state.NotifyChanged();
            return true;
        }

        public bool TrySellAtSmithy(RunState state, ItemInstance item)
        {
            if (item == null || item.Definition.Kind != ItemKind.Equipment || state.Smithy == null) return false;
            return state.TrySell(item);
        }

        bool TryFindRecipe(RunState state, ItemDefinition item, Func<ItemDefinition, bool> isAvailable, out CraftingRecipe found)
        {
            found = default;
            if (item == null) return false;
            foreach (CraftingRecipe recipe in CraftableRecipes(state, isAvailable))
                if (recipe.item == item) { found = recipe; return true; }
            return false;
        }
    }
}
