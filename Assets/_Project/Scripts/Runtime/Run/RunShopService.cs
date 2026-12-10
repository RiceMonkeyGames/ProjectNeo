using System;
using System.Collections.Generic;
using ProjectNeo.Economy;
using ProjectNeo.Facilities;

namespace ProjectNeo.Run
{
    /// <summary>
    /// 런의 상점 매물·리롤·잠금·거래 규칙을 담당하는 협력자(<see cref="RunState"/> 소유).
    /// </summary>
    internal sealed class RunShopService
    {
        public EconomyConfig Economy { get; private set; }
        public ItemShop Shop { get; private set; }
        public int StockedFor { get; private set; } = -1;
        public int StockedLevel { get; private set; }
        public int Rerolls { get; private set; }
        public int RerollCost => Shop != null ? Shop.GetRerollCost(Rerolls) : 0;

        public void Setup(RunState state, EconomyConfig config)
        {
            if (Shop != null || config == null) return;
            Economy = config;
            Shop = new ItemShop(config);
            Shop.Changed += state.NotifyChanged;
            state.ApplyShopPerksInternal();
        }

        public int SeedFor(RunState state, int preparation) =>
            unchecked(state.SeedFor(preparation) * 92821 + 1442695);

        public int RerollSeedFor(RunState state, int preparation, int reroll) =>
            unchecked(SeedFor(state, preparation) * 1000003 + (reroll + 1) * 7919);

        public bool RestockIfNeeded(RunState state, Func<ItemDefinition, bool> isAvailable)
        {
            FacilityState shop = state.Facility(FacilityType.Shop);
            if (Shop == null || shop == null || StockedFor == state.BattlesFought) return false;
            StockedFor = state.BattlesFought;
            StockedLevel = shop.Level;
            Rerolls = 0;
            Shop.Restock(shop.Current.itemPool, shop.Current.offerCount,
                new Core.SeededRandom(SeedFor(state, state.BattlesFought)), isAvailable);
            return true;
        }

        public ShopRerollCheck CheckReroll(RunState state)
        {
            if (state.HasPendingBattle) return ShopRerollCheck.BattlePending;
            if (Shop == null || state.Facility(FacilityType.Shop) == null || StockedFor != state.BattlesFought)
                return ShopRerollCheck.NotStocked;
            if (!state.Wallet.CanAfford(new Cost(RerollCost))) return ShopRerollCheck.NotEnoughFunds;
            return ShopRerollCheck.Ok;
        }

        public bool TryReroll(RunState state, Func<ItemDefinition, bool> isAvailable)
        {
            if (CheckReroll(state) != ShopRerollCheck.Ok) return false;
            FacilityState shop = state.Facility(FacilityType.Shop);
            IReadOnlyList<FacilityLevel> levels = shop.Definition.Levels;
            FacilityLevel level = levels[Math.Min(Math.Max(StockedLevel, 0), levels.Count - 1)];
            if (!state.Wallet.TrySpend(new Cost(RerollCost))) return false;
            int reroll = Rerolls++;
            Shop.Restock(level.itemPool, level.offerCount,
                new Core.SeededRandom(RerollSeedFor(state, state.BattlesFought, reroll)), isAvailable);
            return true;
        }

        public int MaxLocked(RunState state)
        {
            FacilityState shop = state.Facility(FacilityType.Shop);
            return shop != null ? shop.Level + 1 : 0;
        }

        public ShopLockCheck CheckLock(RunState state, int index)
        {
            if (state.HasPendingBattle) return ShopLockCheck.BattlePending;
            if (Shop == null || state.Facility(FacilityType.Shop) == null || StockedFor != state.BattlesFought)
                return ShopLockCheck.NotStocked;
            if (index < 0 || index >= Shop.Stock.Count) return ShopLockCheck.InvalidSlot;
            if (!Shop.IsLocked(index) && Shop.LockedCount >= MaxLocked(state)) return ShopLockCheck.LimitReached;
            return ShopLockCheck.Ok;
        }

        public bool TryToggleLock(RunState state, int index)
        {
            if (CheckLock(state, index) != ShopLockCheck.Ok) return false;
            return Shop.TryToggleLock(index, MaxLocked(state));
        }

        public bool TryBuy(RunState state, ItemDefinition item) =>
            Shop != null && Shop.TryBuy(item, state.Wallet, state.Inventory);

        public bool TryBuyAt(RunState state, int index) =>
            Shop != null && Shop.TryBuyAt(index, state.Wallet, state.Inventory);

        public bool TrySell(RunState state, ItemInstance item) =>
            Shop != null && Shop.TrySell(item, state.Wallet, state.Inventory);

        public void RestoreMeta(int stockedFor, int stockedLevel, int rerolls)
        {
            StockedFor = stockedFor;
            StockedLevel = stockedLevel;
            Rerolls = Math.Max(0, rerolls);
        }
    }
}
