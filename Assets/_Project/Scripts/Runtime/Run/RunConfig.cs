using System.Collections.Generic;
using ProjectNeo.Characters;
using ProjectNeo.Economy;
using ProjectNeo.Facilities;
using ProjectNeo.Meta;
using ProjectNeo.Squads;
using UnityEngine;

namespace ProjectNeo.Run
{
    /// <summary>새 런을 시작할 때의 재화·플레이어·부대. 값은 에셋에서 바꾼다.</summary>
    [CreateAssetMenu(menuName = "ProjectNeo/Run Config", fileName = "RunConfig")]
    public sealed class RunConfig : ScriptableObject
    {
        [SerializeField] SquadConfig squadConfig;
        [SerializeField] HeroDefinition playerHero;
        [SerializeField, Min(0)] int startingGold;
        [SerializeField] List<MaterialAmount> startingMaterials = new List<MaterialAmount>();
        [SerializeField] List<RunSquadSetup> startingSquads = new List<RunSquadSetup>();
        [Tooltip("이 런에서 쓰는 시설. 종류마다 하나이며 새 런은 모두 시작 레벨이다.")]
        [SerializeField] List<FacilityDefinition> facilities = new List<FacilityDefinition>();
        [Tooltip("상점 판매 비율 등 거래 수치. 비어 있으면 상점 거래를 쓰지 않는다.")]
        [SerializeField] EconomyConfig economy;
        [SerializeField] EquipmentUpgradeSettings equipmentUpgrades;
        [Tooltip("준비 시간 수치(PREP-06, Q-53). 비어 있으면 준비 시간 제약을 쓰지 않는다.")]
        [SerializeField] PrepTimeSettings prepTime;
        [Tooltip("런 사이 해금 트랙(META-07). 비어 있으면 예전 해금 플래그(처음부터 해금)만 본다.")]
        [SerializeField] UnlockCatalog unlockCatalog;
        [Tooltip("승천 단계 표(FLOW-03, Q-78). 비어 있으면 승천 단계를 쓰지 않는다.")]
        [SerializeField] AscensionTable ascension;
        [Tooltip("퍽 트리(META-09). 퍽 창이 보여 준다. 비어 있으면 퍽 창을 쓰지 않는다.")]
        [SerializeField] PerkTreeCatalog perkTrees;
        [Tooltip("영웅 등급·승급 수치(PREP-10). 비우면 승급을 쓰지 않는다.")]
        [SerializeField] HeroPromotionSettings heroPromotion;

        [Tooltip("플레이어 활 수치(COMBAT-20). 비어 있으면 기본 활을 주지 않고 활 조작도 쓰지 않는다.")]
        [SerializeField] ProjectNeo.Combat.PlayerBowSettings playerBow;

        public ProjectNeo.Combat.PlayerBowSettings PlayerBow => playerBow;

        [Tooltip("플레이어 방패 방어 수치(COMBAT-21). 비어 있으면 방어를 쓰지 않는다.")]
        [SerializeField] ProjectNeo.Combat.PlayerGuardSettings playerGuard;

        public ProjectNeo.Combat.PlayerGuardSettings PlayerGuard => playerGuard;

        [Tooltip("플레이어 방향 근접 공격 수치(COMBAT-23). 비어 있으면 좌클릭은 누르자마자 앞의 가장 가까운 적을 친다.")]
        [SerializeField] ProjectNeo.Combat.PlayerMeleeSettings playerMelee;

        public ProjectNeo.Combat.PlayerMeleeSettings PlayerMelee => playerMelee;
        public SquadConfig SquadConfig => squadConfig;
        public UnlockCatalog UnlockCatalog => unlockCatalog;
        public AscensionTable Ascension => ascension;
        public PerkTreeCatalog PerkTrees => perkTrees;
        public HeroPromotionSettings HeroPromotion => heroPromotion;
        public PrepTimeSettings PrepTime => prepTime;
        public IReadOnlyList<FacilityDefinition> Facilities => facilities;
        public EconomyConfig Economy => economy;
        public EquipmentUpgradeSettings EquipmentUpgrades => equipmentUpgrades;
        public HeroDefinition PlayerHero => playerHero;
        public int StartingGold => startingGold;
        public IReadOnlyList<MaterialAmount> StartingMaterials => startingMaterials;
        public IReadOnlyList<RunSquadSetup> StartingSquads => startingSquads;

        /// <summary>코드에서 설정을 만든다(테스트용).</summary>
        public static RunConfig Create(SquadConfig squadConfig, HeroDefinition playerHero, int startingGold,
            MaterialAmount[] startingMaterials = null, params RunSquadSetup[] startingSquads)
        {
            var config = CreateInstance<RunConfig>();
            config.squadConfig = squadConfig;
            config.playerHero = playerHero;
            config.startingGold = Mathf.Max(0, startingGold);
            config.startingMaterials = new List<MaterialAmount>(startingMaterials ?? new MaterialAmount[0]);
            config.startingSquads = new List<RunSquadSetup>(startingSquads);
            return config;
        }

        /// <summary>시설까지 정한 설정을 만든다(테스트용).</summary>
        public static RunConfig Create(SquadConfig squadConfig, HeroDefinition playerHero, int startingGold,
            MaterialAmount[] startingMaterials, FacilityDefinition[] facilities, params RunSquadSetup[] startingSquads)
        {
            RunConfig config = Create(squadConfig, playerHero, startingGold, startingMaterials, startingSquads);
            config.facilities = new List<FacilityDefinition>(facilities ?? new FacilityDefinition[0]);
            return config;
        }

        /// <summary>거래 수치를 정한다(테스트용). 같은 설정을 돌려준다.</summary>
        public RunConfig WithEconomy(EconomyConfig config)
        {
            economy = config;
            return this;
        }

        /// <summary>플레이어 활 수치를 정한다(테스트용). 같은 설정을 돌려준다.</summary>
        public RunConfig WithPlayerBow(ProjectNeo.Combat.PlayerBowSettings settings)
        {
            playerBow = settings;
            return this;
        }

        public RunConfig WithEquipmentUpgrades(EquipmentUpgradeSettings settings)
        {
            equipmentUpgrades = settings;
            return this;
        }

        /// <summary>준비 시간 수치를 정한다(테스트용). 같은 설정을 돌려준다.</summary>
        public RunConfig WithPrepTime(PrepTimeSettings settings)
        {
            prepTime = settings;
            return this;
        }

        /// <summary>해금 트랙을 정한다(테스트용). 같은 설정을 돌려준다.</summary>
        public RunConfig WithUnlockCatalog(UnlockCatalog catalog)
        {
            unlockCatalog = catalog;
            return this;
        }

        /// <summary>영웅 승급 수치를 정한다(테스트용·에디터 설치용). 같은 설정을 돌려준다.</summary>
        public RunConfig WithHeroPromotion(HeroPromotionSettings settings)
        {
            heroPromotion = settings;
            return this;
        }

        /// <summary>시설을 하나 더한다(에디터 설치용). 같은 종류가 이미 있으면 바꾸지 않고 false다.</summary>
        public bool AddFacility(FacilityDefinition facility)
        {
            if (facility == null || facilities.Exists(known => known != null && known.Type == facility.Type)) return false;
            facilities.Add(facility);
            return true;
        }

        /// <summary>퍽 트리를 정한다(테스트용). 같은 설정을 돌려준다.</summary>
        public RunConfig WithPerkTrees(PerkTreeCatalog catalog)
        {
            perkTrees = catalog;
            return this;
        }
    }
}
