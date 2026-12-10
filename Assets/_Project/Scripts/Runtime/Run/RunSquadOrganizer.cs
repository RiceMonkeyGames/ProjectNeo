using System;
using System.Collections.Generic;
using ProjectNeo.Characters;
using ProjectNeo.Squads;

namespace ProjectNeo.Run
{
    /// <summary>
    /// 런의 병영 모집·부대 편성·대장 배치 규칙을 담당하는 협력자(<see cref="RunState"/> 소유).
    /// </summary>
    internal sealed class RunSquadOrganizer
    {
        public IReadOnlyList<RunSoldier> StoredSoldiers(RunState state)
        {
            var stored = new List<RunSoldier>();
            foreach (RunSoldier soldier in state.Soldiers)
                if (state.SquadOf(soldier) == null) stored.Add(soldier);
            return stored;
        }

        public IReadOnlyList<SoldierDefinition> RecruitableSoldiers(RunState state)
        {
            List<SoldierDefinition> soldiers = state.TrainingGround?.Current.recruitableSoldiers;
            return soldiers != null ? (IReadOnlyList<SoldierDefinition>)soldiers : Array.Empty<SoldierDefinition>();
        }

        public RecruitCheck CheckBarracksRecruit(RunState state, SoldierDefinition definition)
        {
            if (state.HasPendingBattle) return RecruitCheck.BattlePending;
            if (definition == null) return RecruitCheck.NotRecruitable;
            bool recruitable = false;
            foreach (SoldierDefinition soldier in RecruitableSoldiers(state))
                if (soldier == definition) { recruitable = true; break; }
            if (!recruitable) return RecruitCheck.NotRecruitable;
            if (!state.Wallet.CanAfford(definition.RecruitCost)) return RecruitCheck.NotEnoughFunds;
            return RecruitCheck.Ok;
        }

        public RunSoldier TryRecruitAtBarracks(RunState state, SoldierDefinition definition)
        {
            if (CheckBarracksRecruit(state, definition) != RecruitCheck.Ok) return null;
            if (!state.Wallet.TrySpend(definition.RecruitCost)) return null;
            return state.TryRecruit(definition);
        }

        public IReadOnlyList<RunHero> ReserveHeroes(RunState state)
        {
            var reserve = new List<RunHero>();
            foreach (RunHero hero in state.Heroes)
                if (!hero.IsPlayer && LeadingSquadOf(state, hero) == null) reserve.Add(hero);
            return reserve;
        }

        public Squad<RunUnit> LeadingSquadOf(RunState state, RunHero hero)
        {
            if (hero == null) return null;
            foreach (Squad<RunUnit> squad in state.Army.Squads)
                if (squad.Leader == hero) return squad;
            return null;
        }

        public OrganizeCheck CheckMoveSoldier(RunState state, RunSoldier soldier, Squad<RunUnit> target)
        {
            if (state.HasPendingBattle) return OrganizeCheck.BattlePending;
            if (soldier == null || state.Find(soldier.Id) != soldier || target == null || !state.OwnsSquad(target))
                return OrganizeCheck.NotInRun;
            if (state.SquadOf(soldier) == target) return OrganizeCheck.SameSquad;
            if (target.IsFull) return OrganizeCheck.SquadFull;
            return OrganizeCheck.Ok;
        }

        public bool TryMoveSoldier(RunState state, RunSoldier soldier, Squad<RunUnit> target, out int targetIndex)
        {
            targetIndex = -1;
            if (CheckMoveSoldier(state, soldier, target) != OrganizeCheck.Ok) return false;
            state.SquadOf(soldier)?.Remove(soldier);
            target.TryAdd(soldier);
            targetIndex = state.IndexOf(target);
            state.NotifyChanged();
            return true;
        }

        public OrganizeCheck CheckStoreSoldier(RunState state, RunSoldier soldier)
        {
            if (state.HasPendingBattle) return OrganizeCheck.BattlePending;
            if (soldier == null || state.Find(soldier.Id) != soldier) return OrganizeCheck.NotInRun;
            return state.SquadOf(soldier) == null ? OrganizeCheck.SameSquad : OrganizeCheck.Ok;
        }

        public bool TryStoreSoldier(RunState state, RunSoldier soldier)
        {
            if (CheckStoreSoldier(state, soldier) != OrganizeCheck.Ok) return false;
            return state.Unassign(soldier);
        }

        public OrganizeCheck CheckAddSquad(RunState state)
        {
            if (state.HasPendingBattle) return OrganizeCheck.BattlePending;
            return state.Army.CanAddSquad ? OrganizeCheck.Ok : OrganizeCheck.SquadFull;
        }

        public Squad<RunUnit> TryAddSquad(RunState state)
        {
            if (CheckAddSquad(state) != OrganizeCheck.Ok) return null;
            Squad<RunUnit> squad = state.Army.TryAddSquad();
            if (squad != null) state.NotifyChanged();
            return squad;
        }

        public OrganizeCheck CheckRemoveSquad(RunState state, Squad<RunUnit> squad)
        {
            if (state.HasPendingBattle) return OrganizeCheck.BattlePending;
            return squad != null && state.OwnsSquad(squad) ? OrganizeCheck.Ok : OrganizeCheck.NotInRun;
        }

        public bool TryRemoveSquad(RunState state, Squad<RunUnit> squad)
        {
            if (CheckRemoveSquad(state, squad) != OrganizeCheck.Ok) return false;
            var members = new List<RunUnit>(squad.Members);
            foreach (RunUnit member in members) squad.Remove(member);
            squad.Leader = null;
            state.Army.RemoveSquad(squad);
            state.NotifyChanged();
            return true;
        }

        public OrganizeCheck CheckSetCaptain(RunState state, Squad<RunUnit> squad, RunHero hero)
        {
            if (state.HasPendingBattle) return OrganizeCheck.BattlePending;
            if (squad == null || !state.OwnsSquad(squad) || (hero != null && state.Find(hero.Id) != hero))
                return OrganizeCheck.NotInRun;
            if (squad.Leader == hero) return OrganizeCheck.SameSquad;
            if (hero == null) return OrganizeCheck.Ok;
            if (hero.IsPlayer && !state.AllowPlayerCaptain) return OrganizeCheck.PlayerNotAllowed;
            if (LeadingSquadOf(state, hero) != null) return OrganizeCheck.NotReserve;
            return OrganizeCheck.Ok;
        }

        public bool TrySetCaptain(RunState state, Squad<RunUnit> squad, RunHero hero)
        {
            if (CheckSetCaptain(state, squad, hero) != OrganizeCheck.Ok) return false;
            squad.Leader = hero;
            state.NotifyChanged();
            return true;
        }

        public bool TrySetLeader(RunState state, Squad<RunUnit> squad, RunHero hero)
        {
            if (squad == null || !state.OwnsSquad(squad)) return false;
            if (hero != null)
            {
                if (state.Find(hero.Id) != hero) return false;
                foreach (Squad<RunUnit> other in state.Army.Squads)
                    if (other != squad && other.Leader == hero) return false;
            }
            squad.Leader = hero;
            state.NotifyChanged();
            return true;
        }
    }
}
