using System;
using System.Collections.Generic;
using ProjectNeo.Characters;
using ProjectNeo.Economy;
using ProjectNeo.Facilities;
using ProjectNeo.Squads;

namespace ProjectNeo.Run
{
    /// <summary>
    /// 런의 주점 영웅 매물·리롤·잠금·고용 규칙을 담당하는 협력자(<see cref="RunState"/> 소유).
    /// </summary>
    internal sealed class RunTavernService
    {
        readonly List<HeroDefinition> offers = new List<HeroDefinition>();
        // offers와 같은 순번의 잠금(PREP-12).
        readonly List<bool> locked = new List<bool>();

        public IReadOnlyList<HeroDefinition> Offers => offers;
        public int StockedFor { get; private set; } = -1;
        public int StockedLevel { get; private set; } = -1;
        public int Rerolls { get; private set; }

        public int SeedFor(RunState state, int preparation) =>
            unchecked(state.SeedFor(preparation) * 7919 + 104729);

        public int RerollSeedFor(RunState state, int preparation, int reroll) =>
            unchecked(SeedFor(state, preparation) * 1000033 + (reroll + 1) * 104723);

        public int RerollCost(EconomyConfig economy) =>
            economy != null ? economy.GetTavernRerollCost(Rerolls) : 0;

        public bool IsLocked(int index) => index >= 0 && index < locked.Count && locked[index];

        public int LockedCount
        {
            get
            {
                int count = 0;
                foreach (bool isLocked in locked) if (isLocked) count++;
                return count;
            }
        }

        public int MaxLocked(RunState state)
        {
            FacilityState tavern = state.Facility(FacilityType.Tavern);
            return tavern != null ? tavern.Level + 1 : 0;
        }

        public bool RestockIfNeeded(RunState state, Func<HeroDefinition, bool> isAvailable)
        {
            FacilityState tavern = state.Facility(FacilityType.Tavern);
            if (tavern == null || StockedFor == state.BattlesFought) return false;
            StockedFor = state.BattlesFought;
            StockedLevel = tavern.Level;
            Rerolls = 0;
            Roll(state, tavern.Current, new Core.SeededRandom(SeedFor(state, state.BattlesFought)), isAvailable);
            return true;
        }

        public TavernRerollCheck CheckReroll(RunState state, EconomyConfig economy)
        {
            if (state.HasPendingBattle) return TavernRerollCheck.BattlePending;
            if (economy == null || !IsStocked(state)) return TavernRerollCheck.NotStocked;
            if (LockedCount >= RerollLevel(state).offerCount) return TavernRerollCheck.NoOpenSlot;
            if (!state.Wallet.CanAfford(new Cost(RerollCost(economy)))) return TavernRerollCheck.NotEnoughFunds;
            return TavernRerollCheck.Ok;
        }

        public bool TryReroll(RunState state, EconomyConfig economy, Func<HeroDefinition, bool> isAvailable)
        {
            if (CheckReroll(state, economy) != TavernRerollCheck.Ok) return false;
            FacilityLevel level = RerollLevel(state);
            if (!state.Wallet.TrySpend(new Cost(RerollCost(economy)))) return false;
            int reroll = Rerolls++;
            Roll(state, level, new Core.SeededRandom(RerollSeedFor(state, state.BattlesFought, reroll)), isAvailable);
            return true;
        }

        public TavernLockCheck CheckLock(RunState state, int index)
        {
            if (state.HasPendingBattle) return TavernLockCheck.BattlePending;
            if (!IsStocked(state)) return TavernLockCheck.NotStocked;
            if (index < 0 || index >= offers.Count) return TavernLockCheck.InvalidSlot;
            if (!IsLocked(index) && LockedCount >= MaxLocked(state)) return TavernLockCheck.LimitReached;
            return TavernLockCheck.Ok;
        }

        public bool TryToggleLock(RunState state, int index)
        {
            if (CheckLock(state, index) != TavernLockCheck.Ok) return false;
            locked[index] = !locked[index];
            state.NotifyChanged();
            return true;
        }

        public HireCheck CheckHire(RunState state, HeroDefinition hero, Squad<RunUnit> captainOf)
        {
            if (state.HasPendingBattle) return HireCheck.BattlePending;
            if (hero == null || !offers.Contains(hero)) return HireCheck.NotOffered;
            if (captainOf != null && !state.OwnsSquad(captainOf)) return HireCheck.NoSquad;
            if (!state.Wallet.CanAfford(hero.HireCost)) return HireCheck.NotEnoughFunds;
            return HireCheck.Ok;
        }

        public RunHero TryHire(RunState state, HeroDefinition hero, Squad<RunUnit> captainOf, Character character)
        {
            if (CheckHire(state, hero, captainOf) != HireCheck.Ok) return null;
            if (character != null && character.Definition != hero)
                throw new ArgumentException("캐릭터가 고용할 영웅의 것이 아니다.", nameof(character));
            if (!state.Wallet.TrySpend(hero.HireCost)) return null;
            // 리롤로 같은 영웅이 두 칸에 있을 수 있다(PREP-12). 고용하면 모두 빼고 잠금도 함께 지운다.
            for (int i = offers.Count - 1; i >= 0; i--)
            {
                if (offers[i] != hero) continue;
                offers.RemoveAt(i);
                if (i < locked.Count) locked.RemoveAt(i);
            }
            RunHero hired = state.AddHero(character ?? new Character(hero));
            if (captainOf != null) captainOf.Leader = hired;
            state.NotifyChanged();
            return hired;
        }

        public void RestoreOffer(HeroDefinition offer, bool isLocked)
        {
            offers.Add(offer);
            locked.Add(isLocked);
        }

        public void RestoreMeta(int stockedFor, int stockedLevel, int rerolls)
        {
            StockedFor = stockedFor;
            StockedLevel = stockedLevel;
            Rerolls = Math.Max(0, rerolls);
        }

        // 잠긴 매물은 앞에 남기고 나머지 칸(매물 수 - 잠긴 수)을 풀에서 새로 뽑는다. 새 매물은 잠긴 영웅과 겹칠 수 있다(PREP-12).
        void Roll(RunState state, FacilityLevel level, Core.IRandomSource random, Func<HeroDefinition, bool> isAvailable)
        {
            var kept = new List<HeroDefinition>();
            for (int i = 0; i < offers.Count; i++)
                if (IsLocked(i) && offers[i] != null) kept.Add(offers[i]);
            offers.Clear();
            locked.Clear();
            foreach (HeroDefinition hero in kept)
            {
                offers.Add(hero);
                locked.Add(true);
            }
            int toRoll = Math.Max(0, level.offerCount - kept.Count);
            if (toRoll > 0)
                foreach (HeroDefinition hero in Core.WeightedPool.Roll(level.heroPool, toRoll, random,
                    hero => !InRunOrFallen(state, hero) && (isAvailable == null || isAvailable(hero))))
                {
                    offers.Add(hero);
                    locked.Add(false);
                }
            state.NotifyChanged();
        }

        bool IsStocked(RunState state) => state.Facility(FacilityType.Tavern) != null && StockedFor == state.BattlesFought;

        FacilityLevel RerollLevel(RunState state)
        {
            FacilityState tavern = state.Facility(FacilityType.Tavern);
            IReadOnlyList<FacilityLevel> levels = tavern.Definition.Levels;
            int level = StockedLevel >= 0 ? StockedLevel : tavern.Level;
            return levels[Math.Min(level, levels.Count - 1)];
        }

        static bool InRunOrFallen(RunState state, HeroDefinition definition)
        {
            foreach (RunHero hero in state.Heroes) if (hero.Definition == definition) return true;
            foreach (RunHero hero in state.FallenHeroes) if (hero.Definition == definition) return true;
            return false;
        }
    }
}
