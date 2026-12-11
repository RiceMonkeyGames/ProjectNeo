using System;
using System.Collections.Generic;
using ProjectNeo.Characters;
using ProjectNeo.Economy;
using ProjectNeo.Facilities;
using ProjectNeo.Squads;
using ProjectNeo.Walls;
using UnityEngine;

namespace ProjectNeo.Run
{
    /// <summary>저장된 런을 되살릴 때 저장 파일에 없는 것(설정 에셋, 씬 캐릭터)을 넘긴다(FLOW-02).</summary>
    public sealed class RunRestoreOptions
    {
        public SquadConfig SquadConfig;
        /// <summary>상점 거래 수치. 없으면 상점 매물을 되살리지 않는다.</summary>
        public EconomyConfig Economy;
        public EquipmentUpgradeSettings EquipmentUpgrades;
        /// <summary>준비 시간 수치(PREP-06). 없으면 저장된 시계를 되살리지 않고 시간 제약도 쓰지 않는다.</summary>
        public PrepTimeSettings PrepTime;
        /// <summary>승천 단계 표(FLOW-03). 없으면 저장된 단계를 되살려도 규칙이 붙지 않는다(단계 0).</summary>
        public AscensionTable Ascension;
        /// <summary>영웅 승급 수치(PREP-10). 없으면 등급 능력치·승급을 쓰지 않는다.</summary>
        public HeroPromotionSettings HeroPromotion;
        /// <summary>
        /// 시작 설정의 시설 목록(PREP-10). 저장에 없는 시설(예: 영웅의 전당이 생기기 전 저장)을 시작 레벨로 더한다. 없으면 저장된 시설만 되살린다.
        /// </summary>
        public IEnumerable<FacilityDefinition> Facilities;
        /// <summary>
        /// 살아 있는 영웅이 쓸 캐릭터. 씬 유닛의 캐릭터를 넘기면 런에서 바꾼 장비가 씬 스탯에 바로 반영된다(D-7).
        /// 비우거나 null을 돌려주면 새 캐릭터를 만든다.
        /// </summary>
        public Func<HeroRecord, HeroDefinition, Character> CharacterFor;
    }

    /// <summary>런 데이터를 저장 기록으로 옮기고 되살린다(FLOW-02). 씬을 모르는 순수 규칙이다.</summary>
    public sealed partial class RunState
    {
        /// <summary>
        /// 지금 런을 저장 기록으로 옮긴다. 런을 바꾸지 않는다. <paramref name="stageNumber"/>는 이어 할 때 들어갈 스테이지다.
        /// 잡졸도 대장도 없는 부대는 다음 준비 때 어차피 없어지므로(Q-50) 담지 않는다.
        /// 아이템·영웅·병사·성 조각·무기에는 지금 값을 함께 적는다(META-10). 업데이트에서 없어지면 그 값을 돌려준다.
        /// <paramref name="buildCosts"/>가 없으면 성 조각·무기 값은 0이다.
        /// </summary>
        public RunSnapshot Capture(int stageNumber, IRunContentLookup content = null, BuildCostTable buildCosts = null)
        {
            var snapshot = new RunSnapshot
            {
                stageNumber = Math.Max(1, stageNumber), seed = Seed, battlesFought = BattlesFought,
                lastRewardedBattle = LastRewardedBattle, nextUnitId = nextUnitId, gold = Wallet.Gold,
                ascensionLevel = AscensionLevel,
            };
            foreach (KeyValuePair<MaterialDefinition, int> material in Wallet.Materials)
                if (material.Key != null && material.Value > 0)
                    snapshot.materials.Add(new MaterialRecord { id = material.Key.Id, amount = material.Value });
            foreach (ItemInstance item in Inventory.Items) snapshot.stash.Add(Record(item));
            foreach (RunHero hero in heroes) snapshot.heroes.Add(Record(hero));
            foreach (RunHero hero in fallenHeroes) snapshot.fallenHeroes.Add(Record(hero));

            // 빈 부대도 남긴다(UI-07): 편성 화면에서 만든 빈 부대가 저장 뒤에도 그대로 있다.
            foreach (Squad<RunUnit> squad in Army.Squads)
            {
                var record = new SquadRecord { leaderUnitId = squad.Leader != null ? squad.Leader.Id : 0 };
                foreach (RunUnit member in squad.Members)
                    if (member is RunSoldier soldier) record.soldiers.Add(Record(soldier));
                if (squad.Morale != null)
                {
                    record.hasMorale = true; record.moraleMax = squad.Morale.Max; record.morale = squad.Morale.Value;
                }
                snapshot.squads.Add(record);
            }
            foreach (RunSoldier soldier in soldiers)
                if (SquadOf(soldier) == null) snapshot.looseSoldiers.Add(Record(soldier));

            foreach (FacilityState facility in facilities)
                snapshot.facilities.Add(new FacilityRecord { type = (int)facility.Definition.Type, level = facility.Level });

            snapshot.prepTime.preparation = ClockPreparation;
            snapshot.prepTime.budget = Clock.Budget;
            snapshot.prepTime.used = Clock.Used;
            snapshot.prepTime.scouted = ScoutedPreparation >= 0 && ScoutedPreparation == ClockPreparation;
            snapshot.hiredArtisans = HiredArtisans;
            snapshot.perks.AddRange(PerkIds());
            snapshot.score = CaptureScore();

            snapshot.shop.stockedFor = ShopStockedFor;
            snapshot.shop.stockedLevel = ShopStockedLevel;
            snapshot.shop.rerolls = ShopRerolls;
            if (Shop != null)
                for (int i = 0; i < Shop.Stock.Count; i++)
                {
                    if (Shop.Stock[i] == null) continue;
                    snapshot.shop.stock.Add(Shop.Stock[i].Id);
                    snapshot.shop.locked.Add(Shop.IsLocked(i));
                }
            snapshot.tavern.stockedFor = TavernStockedFor;
            snapshot.tavern.stockedLevel = TavernStockedLevel;
            snapshot.tavern.rerolls = TavernRerolls;
            for (int i = 0; i < TavernOffers.Count; i++)
            {
                if (TavernOffers[i] == null) continue;
                snapshot.tavern.offers.Add(TavernOffers[i].Id);
                snapshot.tavern.locked.Add(IsTavernLocked(i));
            }

            // 성벽 등급(SIEGE-28): 등급 버전을 적고, 망루는 맨 아래 층만 값을 지닌다(등급 높이의 위층은 공짜로 자란다).
            snapshot.castleTierVersion = CastleTierRules.SaveVersion;
            snapshot.startingBowGranted = startingBowGranted;
            snapshot.castle.kit = Castle.Kit.Clone();
            bool tiered = CastleTierRules.IsTiered(Facility(FacilityType.Defense)?.Definition);
            foreach (CastlePieceState piece in Castle.Pieces)
                snapshot.castle.pieces.Add(new CastlePieceRecord
                {
                    id = content != null ? content.PieceId(piece.Definition) : piece.Definition.name,
                    cellX = piece.Cell.x, cellY = piece.Cell.y, rotation = piece.Rotation, level = piece.Level,
                    isFixed = piece.IsFixed, health = piece.Health,
                    gateHeldOpen = piece.GateHeldOpen,
                    workKind = (int)piece.Work.Kind, workOrder = piece.Work.Order, workHours = piece.Work.Hours,
                    workDone = piece.Work.Done, workGold = piece.Work.GoldPaid, workStartHealth = piece.Work.StartHealth,
                    // 처음부터 있던 조각은 산 것이 아니라 돌려줄 값이 없다.
                    value = ValueRecord.OfGold(piece.IsFixed || buildCosts == null
                        || (tiered && piece.Definition.Kind == ProjectNeo.Walls.BuildPieceKind.Tower && piece.Level > 0)
                        ? 0 : buildCosts.CostOf(piece.Definition)),
                });
            foreach (CastleWeaponState weapon in Castle.Weapons)
                snapshot.castle.weapons.Add(new CastleWeaponRecord
                {
                    id = weapon.Definition.Id, supportIndex = weapon.SupportIndex, mountId = weapon.MountId,
                    rotation = weapon.Rotation, health = weapon.Health, unfinished = weapon.Unfinished,
                    workKind = (int)weapon.Work.Kind, workOrder = weapon.Work.Order, workHours = weapon.Work.Hours,
                    workDone = weapon.Work.Done, workGold = weapon.Work.GoldPaid, workStartHealth = weapon.Work.StartHealth,
                    value = ValueRecord.OfGold(buildCosts == null ? 0 : buildCosts.CostOf(weapon.Definition)),
                });
            return snapshot;
        }

        static ItemRecord Record(ItemInstance item) => new ItemRecord
        {
            id = item.Definition.Id, upgradeLevel = item.UpgradeLevel, upgradeGoldSpent = item.UpgradeGoldSpent,
            value = ValueRecord.Of(item.Definition.Price),
        };

        static SoldierRecord Record(RunSoldier soldier) => new SoldierRecord
        {
            unitId = soldier.Id, id = soldier.Definition.Id, value = ValueRecord.Of(soldier.Definition.RecruitCost),
        };

        static HeroRecord Record(RunHero hero)
        {
            var record = new HeroRecord
            {
                unitId = hero.Id, id = hero.Definition.Id, isPlayer = hero.IsPlayer, grade = hero.Grade, exp = hero.Exp,
                skillManual = !hero.SkillAuto,
                value = hero.IsPlayer ? new ValueRecord() : ValueRecord.Of(hero.Definition.HireCost),
            };
            foreach (ItemInstance item in hero.Character.Equipment) record.equipment.Add(Record(item));
            return record;
        }

        /// <summary>
        /// 저장 기록을 되살릴 수 있는지 아무것도 만들지 않고 확인한다. 모르는 ID, 겹치는 유닛 번호, 부대 상한 초과,
        /// 플레이어가 한 명이 아닌 경우 등을 찾아 처음 걸린 이유를 <paramref name="error"/>에 적는다.
        /// </summary>
        public static bool TryValidate(RunSnapshot snapshot, IRunContentLookup content, SquadConfig squadConfig, out string error)
        {
            error = Problem(snapshot, content, squadConfig);
            return error == null;
        }

        static string Problem(RunSnapshot s, IRunContentLookup content, SquadConfig squadConfig)
        {
            if (s == null) return "no snapshot";
            if (content == null) return "no content lookup";
            if (squadConfig == null) return "no squad config";
            if (s.stageNumber < 1 || s.battlesFought < 0 || s.gold < 0) return "invalid counters";
            if (s.heroes == null || s.squads == null || s.castle == null) return "missing sections";

            foreach (MaterialRecord material in s.materials ?? new List<MaterialRecord>())
                if (content.Material(material.id) == null) return "unknown material: " + material.id;
            foreach (ItemRecord item in s.stash ?? new List<ItemRecord>())
                if (content.Item(item.id) == null) return "unknown item: " + item.id;

            var ids = new HashSet<int>();
            var heroIds = new HashSet<int>();
            int players = 0;
            foreach (HeroRecord hero in s.heroes)
            {
                if (hero == null || content.Hero(hero.id) == null) return "unknown hero: " + hero?.id;
                if (hero.unitId <= 0 || !ids.Add(hero.unitId)) return "invalid hero unit id: " + hero.unitId;
                heroIds.Add(hero.unitId);
                if (hero.isPlayer) players++;
                foreach (ItemRecord item in hero.equipment ?? new List<ItemRecord>())
                    if (content.Item(item.id) == null) return "unknown item: " + item.id;
            }
            if (players != 1) return "the run needs exactly one player hero, found " + players;
            foreach (HeroRecord hero in s.fallenHeroes ?? new List<HeroRecord>())
            {
                if (hero == null || content.Hero(hero.id) == null) return "unknown fallen hero: " + hero?.id;
                foreach (ItemRecord item in hero.equipment ?? new List<ItemRecord>())
                    if (content.Item(item.id) == null) return "unknown item: " + item.id;
            }

            if (s.squads.Count > squadConfig.MaxSquads) return "too many squads: " + s.squads.Count;
            var leaders = new HashSet<int>();
            foreach (SquadRecord squad in s.squads)
            {
                if (squad == null || squad.soldiers == null) return "invalid squad";
                if (squad.soldiers.Count > squadConfig.MaxMembersPerSquad) return "too many squad members: " + squad.soldiers.Count;
                if (squad.leaderUnitId != 0 && (!heroIds.Contains(squad.leaderUnitId) || !leaders.Add(squad.leaderUnitId)))
                    return "invalid squad leader: " + squad.leaderUnitId;
                if (squad.hasMorale && squad.moraleMax <= 0f) return "invalid squad morale";
                foreach (SoldierRecord soldier in squad.soldiers)
                {
                    if (content.Soldier(soldier.id) == null) return "unknown soldier: " + soldier.id;
                    if (soldier.unitId <= 0 || !ids.Add(soldier.unitId)) return "invalid soldier unit id: " + soldier.unitId;
                }
            }
            foreach (SoldierRecord soldier in s.looseSoldiers ?? new List<SoldierRecord>())
            {
                if (content.Soldier(soldier.id) == null) return "unknown soldier: " + soldier.id;
                if (soldier.unitId <= 0 || !ids.Add(soldier.unitId)) return "invalid soldier unit id: " + soldier.unitId;
            }

            var facilityTypes = new HashSet<int>();
            foreach (FacilityRecord facility in s.facilities ?? new List<FacilityRecord>())
            {
                if (content.Facility((FacilityType)facility.type) == null) return "unknown facility: " + facility.type;
                if (!facilityTypes.Add(facility.type)) return "facility appears twice: " + facility.type;
            }
            if (s.shop != null)
                foreach (string item in s.shop.stock ?? new List<string>())
                    if (content.Item(item) == null) return "unknown shop item: " + item;
            if (s.tavern != null)
                foreach (string hero in s.tavern.offers ?? new List<string>())
                    if (content.Hero(hero) == null) return "unknown tavern hero: " + hero;

            List<CastlePieceRecord> pieces = s.castle.pieces ?? new List<CastlePieceRecord>();
            var damagedCells = new HashSet<Vector2Int>();
            foreach (CastleKitCellState cell in s.castle.kit?.cells ?? new List<CastleKitCellState>())
            {
                if (!damagedCells.Add(new Vector2Int(cell.x, cell.y))) return "duplicate castle damage cell";
                if (cell.breachLevel < 0 || float.IsNaN(cell.fallenTop) || float.IsInfinity(cell.fallenTop)
                    || cell.fallenTop < 0f || float.IsNaN(cell.rubbleTop) || float.IsInfinity(cell.rubbleTop)
                    || cell.rubbleTop < 0f) return "invalid castle damage state";
            }
            foreach (CastlePieceRecord piece in pieces)
                if (content.Piece(piece.id) == null) return "unknown castle piece: " + piece.id;
            foreach (CastleWeaponRecord weapon in s.castle.weapons ?? new List<CastleWeaponRecord>())
            {
                if (content.Weapon(weapon.id) == null) return "unknown siege weapon: " + weapon.id;
                if (weapon.supportIndex < 0 || weapon.supportIndex >= pieces.Count) return "invalid weapon support: " + weapon.supportIndex;
            }
            return null;
        }

        /// <summary>
        /// 저장 기록으로 런 데이터를 다시 만든다. 유닛 번호·시드·전투 수·상점 매물까지 저장한 때와 같다.
        /// 되살릴 수 없으면 null이고 이유는 <paramref name="error"/>다. 진행 중이던 전투는 저장하지 않으므로 준비 상태로 돌아온다.
        /// </summary>
        public static RunState Restore(RunSnapshot snapshot, IRunContentLookup content, RunRestoreOptions options, out string error)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (!TryValidate(snapshot, content, options.SquadConfig, out error)) return null;

            var state = new RunState(options.SquadConfig, snapshot.seed);
            state.startingBowGranted = snapshot.startingBowGranted;
            state.SetupEquipmentUpgrades(options.EquipmentUpgrades);
            state.SetupPrepTime(options.PrepTime);
            state.RestorePrepClock(snapshot.prepTime);
            state.RestoreScouting(snapshot.prepTime);
            state.RestoreArtisans(snapshot.hiredArtisans);
            state.SetupAscension(options.Ascension, snapshot.ascensionLevel);
            state.SetupHeroPromotion(options.HeroPromotion);
            if (snapshot.gold > 0) state.Wallet.AddGold(snapshot.gold);
            foreach (MaterialRecord material in snapshot.materials ?? new List<MaterialRecord>())
                if (material.amount > 0) state.Wallet.AddMaterial(content.Material(material.id), material.amount);
            foreach (ItemRecord item in snapshot.stash ?? new List<ItemRecord>())
                state.Inventory.Add(Item(item, content, options));

            int highestId = 0;
            foreach (HeroRecord record in snapshot.heroes)
            {
                HeroDefinition definition = content.Hero(record.id);
                Character character = options.CharacterFor?.Invoke(record, definition) ?? new Character(definition);
                if (character.Definition != definition)
                {
                    error = "character does not match hero: " + record.id;
                    return null;
                }
                character.HasBowSlot = record.isPlayer;
                state.Equip(character, record, content, options);
                var hero = new RunHero(record.unitId, character, record.isPlayer) { SkillAuto = !record.skillManual };
                state.units.Add(hero.Id, hero);
                state.heroes.Add(hero);
                if (hero.IsPlayer) state.Player = hero;
                // 등급이 없는 예전 저장(PREP-10 이전)은 고용 등급에서 시작한다.
                state.InitGrade(hero, record.grade > 0 ? record.grade : state.StartingGrade(definition), record.exp);
                highestId = Math.Max(highestId, hero.Id);
            }
            foreach (HeroRecord record in snapshot.fallenHeroes ?? new List<HeroRecord>())
            {
                var character = new Character(content.Hero(record.id));
                state.Equip(character, record, content, options);
                // PREP-08 이전 저장에는 죽은 영웅이 장비를 낀 채 남아 있다. Q-31에 따라 보관함으로 돌려놓는다.
                state.ReturnEquipment(character);
                // 영구 사망한 영웅은 런 유닛 목록에 없다. 번호는 0만 아니면 된다.
                var fallen = new RunHero(Math.Max(1, record.unitId), character, false)
                {
                    Grade = Math.Max(1, record.grade > 0 ? record.grade : character.Definition.Tier), Exp = Math.Max(0, record.exp),
                };
                state.fallenHeroes.Add(fallen);
                highestId = Math.Max(highestId, record.unitId);
            }

            foreach (SquadRecord record in snapshot.squads)
            {
                Squad<RunUnit> squad = state.Army.TryAddSquad();
                foreach (SoldierRecord soldier in record.soldiers)
                {
                    squad.TryAdd(state.RestoreSoldier(soldier, content));
                    highestId = Math.Max(highestId, soldier.unitId);
                }
                if (record.leaderUnitId != 0) squad.Leader = state.units[record.leaderUnitId];
                if (record.hasMorale)
                    squad.Morale = new Morale.SquadMorale(record.moraleMax, Mathf.Clamp(record.morale, 0f, record.moraleMax));
            }
            foreach (SoldierRecord soldier in snapshot.looseSoldiers ?? new List<SoldierRecord>())
            {
                state.RestoreSoldier(soldier, content);
                highestId = Math.Max(highestId, soldier.unitId);
            }

            foreach (FacilityRecord record in snapshot.facilities ?? new List<FacilityRecord>())
                state.AddFacility(content.Facility((FacilityType)record.type)).RestoreLevel(record.level);
            state.AddFacilities(options.Facilities);

            state.SetupShop(options.Economy);
            ShopRecord shop = snapshot.shop ?? new ShopRecord();
            if (state.Shop != null)
            {
                var stock = new List<ItemDefinition>();
                foreach (string id in shop.stock ?? new List<string>()) stock.Add(content.Item(id));
                state.Shop.RestoreStock(stock, shop.locked);
                state.shopService.RestoreMeta(shop.stockedFor, shop.stockedLevel, shop.rerolls);
            }
            TavernRecord tavern = snapshot.tavern ?? new TavernRecord();
            List<string> offerIds = tavern.offers ?? new List<string>();
            for (int i = 0; i < offerIds.Count; i++)
            {
                HeroDefinition offer = content.Hero(offerIds[i]);
                if (offer == null) continue;
                // PREP-12 전 저장에는 잠금이 없어 모두 풀린 채로 읽는다.
                bool isLocked = tavern.locked != null && i < tavern.locked.Count && tavern.locked[i];
                state.tavernService.RestoreOffer(offer, isLocked);
            }
            state.tavernService.RestoreMeta(tavern.stockedFor, tavern.stockedLevel, tavern.rerolls);

            var pieces = new List<CastlePieceState>();
            foreach (CastlePieceRecord piece in snapshot.castle.pieces ?? new List<CastlePieceRecord>())
                pieces.Add(new CastlePieceState(content.Piece(piece.id), new Vector2Int(piece.cellX, piece.cellY),
                    piece.rotation, piece.level, piece.isFixed, piece.health, WorkOf(piece.workKind, piece.workOrder,
                        piece.workHours, piece.workDone, piece.workGold, piece.workStartHealth), piece.gateHeldOpen));
            var weapons = new List<CastleWeaponState>();
            foreach (CastleWeaponRecord weapon in snapshot.castle.weapons ?? new List<CastleWeaponRecord>())
                weapons.Add(new CastleWeaponState(content.Weapon(weapon.id), weapon.supportIndex, weapon.mountId,
                    weapon.rotation, weapon.health, weapon.unfinished, WorkOf(weapon.workKind, weapon.workOrder,
                        weapon.workHours, weapon.workDone, weapon.workGold, weapon.workStartHealth)));
            state.Castle = CastleState.FromRecords(pieces, weapons, snapshot.castle.kit);

            state.RestorePerks(snapshot.perks, content);
            state.RestoreScore(snapshot.score);
            state.nextUnitId = Math.Max(snapshot.nextUnitId, highestId + 1);
            state.BattlesFought = snapshot.battlesFought;
            state.LastRewardedBattle = Math.Max(0, snapshot.lastRewardedBattle);
            return state;
        }

        /// <summary>저장 기록의 작업 주문 칸을 읽는다(SIEGE-08). 모르는 종류는 주문 없음이다.</summary>
        public static CastleWorkState WorkOf(int kind, int order, float hours, float done, int gold, float startHealth) =>
            kind == (int)WorkKind.Build || kind == (int)WorkKind.Repair
                ? new CastleWorkState((WorkKind)kind, order, hours, done, gold, startHealth)
                : default;

        RunSoldier RestoreSoldier(SoldierRecord record, IRunContentLookup content)
        {
            var soldier = new RunSoldier(record.unitId, content.Soldier(record.id));
            units.Add(soldier.Id, soldier);
            soldiers.Add(soldier);
            return soldier;
        }

        // 저장된 장비를 보관함을 거쳐 끼운다. 같은 칸에 두 개가 저장돼 있으면(UI-07 칸 종류 이전 저장) 앞의 것이 보관함으로 돌아가 잃지 않는다.
        void Equip(Character character, HeroRecord record, IRunContentLookup content, RunRestoreOptions options)
        {
            foreach (ItemRecord equipment in record.equipment ?? new List<ItemRecord>())
            {
                ItemInstance item = Item(equipment, content, options);
                Inventory.Add(item);
                character.TryEquip(item, Inventory);
            }
        }

        static ItemInstance Item(ItemRecord record, IRunContentLookup content, RunRestoreOptions options)
        {
            var item = new ItemInstance(content.Item(record.id));
            item.RestoreUpgrade(record.upgradeLevel, record.upgradeGoldSpent, options.EquipmentUpgrades);
            return item;
        }
    }
}
