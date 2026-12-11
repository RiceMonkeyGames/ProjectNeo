using System;
using System.Collections.Generic;

namespace ProjectNeo.Run
{
    /// <summary>
    /// 저장 파일에 들어가는 런 한 개의 기록(FLOW-02). 에셋 참조 대신 정의 ID만 담아 파일로 쓸 수 있다.
    /// 규칙은 없고 값만 있다. 만들기는 <see cref="RunState.Capture"/>, 되살리기는 <see cref="RunState.Restore"/>가 한다.
    /// 항목을 더할 때는 새 필드를 추가하면 되고(없는 필드는 기본값으로 읽힌다), 뜻이 바뀌면 저장 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class RunSnapshot
    {
        /// <summary>이어 하면 준비 단계로 들어갈 스테이지(1부터).</summary>
        public int stageNumber = 1;
        public int seed;
        public int battlesFought;
        public int lastRewardedBattle;
        public int nextUnitId = 1;
        public int gold;
        public List<MaterialRecord> materials = new List<MaterialRecord>();
        /// <summary>보관함에 있는 아이템. 착용한 장비는 영웅 기록에 있다.</summary>
        public List<ItemRecord> stash = new List<ItemRecord>();
        public List<HeroRecord> heroes = new List<HeroRecord>();
        public List<HeroRecord> fallenHeroes = new List<HeroRecord>();
        public List<SquadRecord> squads = new List<SquadRecord>();
        /// <summary>어느 부대에도 없는 잡졸.</summary>
        public List<SoldierRecord> looseSoldiers = new List<SoldierRecord>();
        public List<FacilityRecord> facilities = new List<FacilityRecord>();
        public ShopRecord shop = new ShopRecord();
        public TavernRecord tavern = new TavernRecord();
        public CastleRecord castle = new CastleRecord();
        /// <summary>준비 시계(PREP-06). 예전 저장에는 없어서 기본값(-1)이면 다음 준비에서 예산을 새로 채운다.</summary>
        public PrepTimeRecord prepTime = new PrepTimeRecord();
        /// <summary>이번 런에서 고용한 장인 수(PREP-11). 예전 저장에는 없어 0(시작 장인만)으로 읽힌다.</summary>
        public int hiredArtisans;
        /// <summary>이번 런에서 찍은 퍽 id(META-02). 예전 저장에는 없어서 비어 있다.</summary>
        public List<string> perks = new List<string>();
        /// <summary>런 점수 누적 수(META-04).</summary>
        public ScoreRecord score = new ScoreRecord();
        /// <summary>이 런의 승천 단계(FLOW-03). 예전 저장에는 없어 0(기본 게임)으로 읽힌다.</summary>
        public int ascensionLevel;
        /// <summary>
        /// 성벽 등급 기록 버전(SIEGE-28, <see cref="ProjectNeo.Facilities.CastleTierRules.SaveVersion"/>). 예전 저장에는 없어 0으로
        /// 읽히고, 그러면 되살리기 전에 지은 것에 맞춰 방어 시설 레벨(성벽 등급)을 다시 정한다.
        /// </summary>
        public int castleTierVersion;
        /// <summary>기본 활을 이미 받았는지(COMBAT-20). 예전 저장은 false라 되살릴 때 받는다.</summary>
        public bool startingBowGranted;
    }

    /// <summary>런 점수에 쓰는 누적 수(META-04). 예전 저장에는 없어서 0으로 읽힌다.</summary>
    [Serializable]
    public sealed class ScoreRecord
    {
        public int stagesCleared;
        public int bossesKilled;
        public int enemiesKilled;
        public int gateIntactVictories;
    }

    [Serializable]
    public sealed class PrepTimeRecord
    {
        /// <summary>시계를 시작한 준비 번호. -1이면 아직 시작하지 않았다.</summary>
        public int preparation = -1;
        public float budget;
        public float used;
        /// <summary>이 준비(<see cref="preparation"/>)에서 정찰했는가(PREP-07). 예전 저장에는 없어 false로 읽힌다.</summary>
        public bool scouted;
    }

    [Serializable]
    public struct MaterialRecord
    {
        public string id;
        public int amount;
    }

    [Serializable]
    public struct ItemRecord
    {
        public string id;
        public int upgradeLevel;
        public long upgradeGoldSpent;
        /// <summary>저장할 때의 구매가(META-10). 아이템이 없어지면 이 값과 강화 골드를 돌려준다.</summary>
        public ValueRecord value;
    }

    [Serializable]
    public sealed class HeroRecord
    {
        public int unitId;
        public string id;
        public bool isPlayer;
        /// <summary>영웅 등급(PREP-10). 예전 저장에는 없어 0이고, 그러면 고용 등급에서 시작한다.</summary>
        public int grade;
        /// <summary>다음 등급까지 모은 경험치(PREP-10).</summary>
        public int exp;
        /// <summary>스킬 자동 사용을 끈 영웅(COMBAT-06). 예전 저장에는 없어 false(자동 켜짐)로 읽힌다.</summary>
        public bool skillManual;
        public List<ItemRecord> equipment = new List<ItemRecord>();
        /// <summary>저장할 때의 고용비(META-10). 영웅이 없어지면 돌려준다. 플레이어는 비어 있다.</summary>
        public ValueRecord value = new ValueRecord();
    }

    [Serializable]
    public struct SoldierRecord
    {
        public int unitId;
        public string id;
        /// <summary>저장할 때의 모집비(META-10). 병종이 없어지면 돌려준다.</summary>
        public ValueRecord value;
    }

    [Serializable]
    public sealed class SquadRecord
    {
        /// <summary>대장 영웅의 런 번호. 없으면 0.</summary>
        public int leaderUnitId;
        public List<SoldierRecord> soldiers = new List<SoldierRecord>();
        public bool hasMorale;
        public float moraleMax;
        public float morale;
    }

    [Serializable]
    public struct FacilityRecord
    {
        public int type;
        public int level;
    }

    [Serializable]
    public sealed class ShopRecord
    {
        public int stockedFor = -1;
        public int stockedLevel;
        public int rerolls;
        public List<string> stock = new List<string>();
        public List<bool> locked = new List<bool>();
    }

    [Serializable]
    public sealed class TavernRecord
    {
        public int stockedFor = -1;
        /// <summary>이번 준비 매물을 뽑은 주점 레벨(PREP-12). 예전 저장에는 없어 -1(현재 레벨)로 읽힌다.</summary>
        public int stockedLevel = -1;
        /// <summary>이번 준비의 주점 리롤 횟수(PREP-12). 예전 저장에는 없어 0으로 읽힌다.</summary>
        public int rerolls;
        public List<string> offers = new List<string>();
        /// <summary>offers와 같은 순번의 잠금(PREP-12). 예전 저장에는 없어 모두 풀린 채로 읽힌다.</summary>
        public List<bool> locked = new List<bool>();
    }

    [Serializable]
    public sealed class CastleRecord
    {
        public List<CastlePieceRecord> pieces = new List<CastlePieceRecord>();
        public List<CastleWeaponRecord> weapons = new List<CastleWeaponRecord>();
        public ProjectNeo.Walls.CastleKitState kit = new ProjectNeo.Walls.CastleKitState();
    }

    [Serializable]
    public struct CastlePieceRecord
    {
        public string id;
        public int cellX;
        public int cellY;
        public int rotation;
        public int level;
        public bool isFixed;
        public bool gateHeldOpen;
        public float health;
        // 걸린 작업 주문(SIEGE-08). workKind 0이면 없다. 예전 저장에는 없어 0으로 읽힌다.
        public int workKind;
        public int workOrder;
        public float workHours;
        public float workDone;
        public int workGold;
        public float workStartHealth;
        /// <summary>저장할 때의 건설비(META-10). 조각이 없어지면 돌려준다. 처음부터 있던 조각은 0이다.</summary>
        public ValueRecord value;
    }

    [Serializable]
    public struct CastleWeaponRecord
    {
        public string id;
        /// <summary><see cref="CastleRecord.pieces"/> 안에서 받치는 조각의 순번.</summary>
        public int supportIndex;
        public string mountId;
        public int rotation;
        public float health;
        /// <summary>다 짓지 못한 무기(SIEGE-08). 쏘지 않는다.</summary>
        public bool unfinished;
        public int workKind;
        public int workOrder;
        public float workHours;
        public float workDone;
        public int workGold;
        public float workStartHealth;
        /// <summary>저장할 때의 건설비(META-10). 무기가 없어지면 돌려준다.</summary>
        public ValueRecord value;
    }
}
