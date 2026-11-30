using System.Collections.Generic;
using ProjectNeo.Economy;
using ProjectNeo.Facilities;
using ProjectNeo.Run;
using ProjectNeo.UI;
using ProjectNeo.Walls;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 방어 시설 레벨 = 성벽 등급(SIEGE-28)을 성에 적용한다. 레벨의 성가퀴 모양(SIEGE-10)과 성벽 등급 한도(성벽·보루 최대 층,
    /// 망루 높이, 보루 해금, 성벽·보루 체력)를 성에 맞추고, 건설 막대의 등급 업그레이드 버튼과 그 툴팁을 다룬다.
    /// 레벨은 업그레이드·런 되살리기·새 런으로 바뀌므로 매 프레임 지금 런의 값을 맞춘다(같으면 아무 일도 하지 않는다).
    /// 등급이 바뀌거나 처음 런을 볼 때 망루를 등급 높이까지 공짜로 바로 키운다(등급 전 저장의 망루 포함).
    /// 런에 방어 시설이 아직 없으면 시작 모양을 쓴다. 업그레이드는 시설 업그레이드다(준비 시간과 장인 1명, PREP-11).
    /// 준비 단계에 들어설 때 성 바깥 판정을 다시 한다(전투 중에는 성가퀴 면을 고정한다).
    /// </summary>
    public sealed class GameBattlements : MonoBehaviour
    {
        [SerializeField] GameBattleController battle;
        [SerializeField] CastleBattlements battlements;
        [SerializeField] BattlementStyle startStyle = BattlementStyle.Parapet;
        [SerializeField] GameFacilities facilities;
        [SerializeField] Button upgradeButton;
        [SerializeField] TMP_Text upgradeLabel;
        [SerializeField] GameObject tooltip;
        [SerializeField] TMP_Text tooltipLabel;

        public CastleBattlements Battlements => battlements;
        public string UpgradeText => upgradeLabel != null ? upgradeLabel.text : string.Empty;
        public bool UpgradeInteractable => upgradeButton != null && upgradeButton.interactable;
        /// <summary>등급 버튼 툴팁 문구(SIEGE-28). 화면에 떠 있지 않아도 지금 값을 돌려준다.</summary>
        public string TooltipText => Describe();
        public bool TooltipVisible => tooltip != null && tooltip.activeSelf;

        public void Configure(GameBattleController controller, CastleBattlements castle, BattlementStyle initial)
        { battle = controller; battlements = castle; startStyle = initial; }

        public void ConfigureUpgrade(GameFacilities facilityController, Button button, TMP_Text label)
        { facilities = facilityController; upgradeButton = button; upgradeLabel = label; }

        /// <summary>등급 버튼에 마우스를 올리면 뜨는 툴팁(SIEGE-28, 사용자 결정 2026-11-30 A안).</summary>
        public void ConfigureTooltip(GameObject box, TMP_Text label) { tooltip = box; tooltipLabel = label; }

        RunState State => battle != null ? battle.RunLink.State : null;

        /// <summary>지금 런에서 적용할 모양. 런이 없으면 null.</summary>
        public BattlementStyle? Wanted
        {
            get
            {
                RunState state = State;
                if (state == null) return null;
                FacilityState defense = state.Facility(FacilityType.Defense);
                return defense != null ? defense.Current.battlementStyle : startStyle;
            }
        }

        // 시설 목록을 런에 채운 뒤의 방어 시설. 시설 창을 한 번도 열지 않은 런에서도 업그레이드할 수 있게 한다.
        FacilityState Defense => facilities != null ? facilities.Facility(FacilityType.Defense) : State?.Facility(FacilityType.Defense);

        ConstructionWorld world;
        ConstructionWorld World => world != null ? world : battlements != null ? world = battlements.GetComponent<ConstructionWorld>() : null;

        static bool InPreparation => GameSession.Flow != null && GameSession.Flow.Phase == GamePhase.Preparation;

        /// <summary>방어 시설을 한 레벨(성벽 등급 하나) 올린다. 준비 단계가 아니거나 최대 레벨이거나 골드가 모자라면 false.</summary>
        public bool TryUpgrade()
        {
            RunState state = State;
            if (state == null || !InPreparation) return false;
            FacilityState defense = Defense;
            if (defense == null || defense.IsMaxLevel) return false;
            bool upgraded = state.TryUpgradeFacility(FacilityType.Defense);
            if (upgraded) Apply();
            RefreshButton();
            return upgraded;
        }

        public void TryUpgradeFromButton() => TryUpgrade();

        GamePhase? lastPhase;
        // 망루를 마지막으로 키운 런과 등급. 다른 런이 붙거나 등급이 바뀌면 다시 키운다.
        RunState grownFor;
        int grownLevel = -1;
        HoverFlag hover;

        void Update()
        {
            // 준비 단계에 들어서면 전투 중 무너진 자리까지 반영해 성 바깥을 다시 판정한다(BUG-battlement-inner-faces).
            GamePhase? phase = GameSession.Flow != null ? GameSession.Flow.Phase : (GamePhase?)null;
            if (phase == GamePhase.Preparation && lastPhase.HasValue && lastPhase != GamePhase.Preparation && battlements != null)
                battlements.RecomputeOutside();
            lastPhase = phase;
            Apply();
            RefreshButton();
            RefreshTooltip();
        }

        void Apply()
        {
            if (battlements == null) return;
            BattlementStyle? wanted = Wanted;
            if (wanted.HasValue) battlements.SetStyle(wanted.Value);
            ApplyTier();
        }

        // 성벽 등급 한도를 성에 맞추고, 등급이 바뀌었으면(처음 런을 볼 때 포함) 망루를 등급 높이까지 키운다.
        void ApplyTier()
        {
            ConstructionWorld castle = World;
            RunState state = State;
            if (castle == null || state == null) return;
            FacilityState defense = state.Facility(FacilityType.Defense);
            if (defense == null) return;
            castle.SetTierLimits(CastleTierRules.LimitsOf(defense.Definition, defense.Level));
            if (grownFor == state && grownLevel == defense.Level) return;
            // 전투 중에는 키우지 않는다(등급은 준비에서만 바뀐다).
            if (GameSession.Flow != null && GameSession.Flow.Phase == GamePhase.Battle) return;
            grownFor = state;
            grownLevel = defense.Level;
            GrowTowers(castle);
        }

        readonly List<PlacedStructure> grown = new List<PlacedStructure>();

        void GrowTowers(ConstructionWorld castle)
        {
            if (castle.GrowTowers(grown) == 0) return;
            // 아직 짓는 중인 망루가 자라면 더한 층도 함께 짓는다(골드는 들지 않는다). 다 지은 망루는 바로 완성이다.
            GameConstructionWork work = battle != null ? battle.GetComponent<GameBuildEconomy>()?.Work : null;
            if (work != null && work.IsActive)
                foreach (PlacedStructure tier in grown)
                    if (UnfinishedBelow(castle, tier)) work.OrderPiece(tier);
            grown.Clear();
        }

        static bool UnfinishedBelow(ConstructionWorld castle, PlacedStructure tier)
        {
            foreach (PlacedStructure other in castle.Structures)
                if (other != null && other != tier && other.Placement.Cell == tier.Placement.Cell
                    && other.Placement.Definition.Kind == BuildPieceKind.Tower && other.IsUnderConstruction) return true;
            return false;
        }

        void RefreshButton()
        {
            if (upgradeButton == null || !upgradeButton.isActiveAndEnabled) return;
            RunState state = State;
            FacilityState defense = state != null ? Defense : null;
            string text;
            bool interactable = false;
            bool tiered = defense != null && CastleTierRules.IsTiered(defense.Definition);
            // 건설 막대 오른쪽 도구 칸에 들어가도록 짧게(UI-13). 등급 표가 있으면 다음 등급과 비용(SIEGE-28).
            if (defense == null) text = "성벽 등급";
            else if (defense.IsMaxLevel) text = tiered ? $"성벽 {defense.Level + 1}등급 (최고)" : $"흉벽 Lv{defense.Level + 1} (최대)";
            else
            {
                Cost cost = defense.NextUpgradeCost;
                // 시설 강화라 준비 시간이 들고 장인 1명이 일한다(PREP-11). 도구 칸이 좁아 시간만 붙인다.
                text = (tiered ? $"성벽 {defense.Level + 2}등급 · {cost.gold}골드" : $"흉벽 강화 · {cost.gold}골드")
                    + GameFacilities.WorkTime(state, state.FacilityUpgradeHours, 0);
                interactable = InPreparation && state.CheckUpgradeFacility(FacilityType.Defense) == FacilityUpgradeCheck.Ok;
            }
            if (upgradeLabel != null && upgradeLabel.text != text) upgradeLabel.text = text;
            if (upgradeButton.interactable != interactable) upgradeButton.interactable = interactable;
        }

        // 버튼 위에 마우스가 있는 동안만 툴팁을 띄운다. 버튼이 꺼져 있어도(골드 부족 등) 보여 준다.
        void RefreshTooltip()
        {
            if (tooltip == null) return;
            if (hover == null && upgradeButton != null)
            {
                hover = upgradeButton.GetComponent<HoverFlag>();
                if (hover == null) hover = upgradeButton.gameObject.AddComponent<HoverFlag>();
            }
            bool show = hover != null && hover.IsHovered && upgradeButton.isActiveAndEnabled;
            string text = show ? Describe() : string.Empty;
            show &= text.Length > 0;
            if (show && tooltipLabel != null && tooltipLabel.text != text) tooltipLabel.text = text;
            if (tooltip.activeSelf != show) tooltip.SetActive(show);
        }

        string Describe()
        {
            RunState state = State;
            FacilityState defense = state != null ? Defense : null;
            if (defense == null) return string.Empty;
            string costLine = string.Empty;
            if (!defense.IsMaxLevel)
            {
                Cost cost = defense.NextUpgradeCost;
                costLine = $"{cost.gold}골드" + (state.PrepTime != null ? $" · 장인 1명 {state.FacilityUpgradeHours:0.#}시간" : string.Empty);
            }
            return CastleTierRules.Describe(defense.Definition, defense.Level, costLine);
        }
    }
}
