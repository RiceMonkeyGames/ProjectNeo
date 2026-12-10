using System.Collections.Generic;
using ProjectNeo.Characters;
using ProjectNeo.Combat;
using ProjectNeo.Core;
using ProjectNeo.Economy;
using ProjectNeo.Facilities;
using ProjectNeo.Meta;
using ProjectNeo.Run;
using ProjectNeo.UI;
using UnityEngine;
using UnityEngine.Events;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// Game 씬 준비 단계의 시설 팝업(D-0·D-1·D-5, UI-13 C안). 런 데이터에 시설 상태·상점 창구를 붙이고, 건물에서 F로 시설 팝업을 열며
    /// Esc나 닫기 버튼으로 닫는다. 팝업이 열린 동안은 <see cref="GamePhaseView.IsPanelView"/>로 이동·시점을 멈춘다.
    /// 화면은 I·O·K 창과 같은 금테 판이다(<see cref="FacilityWindowView"/>): 왼쪽 타일 격자에서 하나를 고르면 오른쪽 상세에 보이고,
    /// 상세의 단추가 행동(구매·고용·모집·제작·강화·승급·판매)을 한다. 아무것도 고르지 않으면 상세는 시설 설명을 보여 준다.
    /// 상점과 대장간은 격자 위 탭으로 매물과 보관함을 바꿔 본다. 모든 시설은 위 줄 단추로 업그레이드한다.
    /// 주점(D-3)에서 고용한 영웅은 모두 예비 영웅이 되고, 대장은 편성 창(O)에서 정한다(UI-13, 사용자 2026-11-24).
    /// 시설 목록·거래 수치는 <see cref="RunConfig"/> 에셋, 레벨·매물 풀은 시설 정의 에셋에서 바꾼다.
    /// <see cref="GameBattleController"/>와 같은 오브젝트에 붙어 그 런 연결을 쓴다.
    /// </summary>
    [RequireComponent(typeof(GameBattleController))]
    public sealed class GameFacilities : MonoBehaviour
    {
        [SerializeField] RunConfig startConfig;
        /// <summary>새 런의 시작 설정(시설·거래·강화 수치). 저장된 런을 되살릴 때도 같은 수치를 쓴다(FLOW-02).</summary>
        public RunConfig StartConfig => startConfig;
        [SerializeField] GamePhaseView phaseView;
        [SerializeField] FacilityWindowView window;
        readonly FacilityWindowPresenter presenter = new FacilityWindowPresenter();
        readonly List<FacilityEntry> offerEntries = new List<FacilityEntry>();
        readonly List<FacilityEntry> storageEntries = new List<FacilityEntry>();
        GameBattleController battle;
        GameUnitSpawner spawner;
        GameFlow flow;
        PreparationInteraction interaction;
        int selected = -1;

        /// <summary>지금 열린 시설. 닫혀 있으면 null.</summary>
        public FacilityType? OpenFacility { get; private set; }
        public bool IsOpen => OpenFacility.HasValue;
        /// <summary>마지막 거래·업그레이드 결과 안내.</summary>
        public string Message { get; private set; } = string.Empty;
        public string TitleText => window != null && window.title != null ? window.title.text : string.Empty;
        public string StatusText => window != null && window.status != null ? window.status.text : string.Empty;
        /// <summary>안내 한 줄과 상세 본문을 이어 읽는다. 고른 타일이 없으면 본문은 시설 설명이다.</summary>
        public string BodyText
        {
            get
            {
                string detail = window != null && window.detailBody != null ? window.detailBody.text : string.Empty;
                return string.IsNullOrEmpty(Message) ? detail : Message + "\n" + detail;
            }
        }
        /// <summary>상세 칸 제목(고른 타일의 이름이나 시설 용도).</summary>
        public string DetailTitleText => window != null && window.detailTitle != null ? window.detailTitle.text : string.Empty;
        public string UpgradeText => window != null && window.upgradeLabel != null ? window.upgradeLabel.text : string.Empty;
        /// <summary>리롤 버튼 글자(상점·주점). 버튼이 없으면 빈 글자.</summary>
        public string RerollText => window != null && window.rerollLabel != null ? window.rerollLabel.text : string.Empty;
        /// <summary>리롤 버튼이 지금 보이는지(상점·주점 팝업에서만 보인다).</summary>
        public bool IsRerollVisible => window != null && window.rerollButton != null && window.rerollButton.gameObject.activeSelf;
        /// <summary>리롤 버튼을 누를 수 있는지(주점은 골드가 모자라거나 모든 칸이 잠기면 꺼진다, PREP-12).</summary>
        public bool IsRerollInteractable => IsRerollVisible && window.rerollButton.interactable;
        public int TavernMaxLocked => State != null ? State.TavernMaxLocked : 0;
        public int TavernLockedCount => State != null ? State.TavernLockedCount : 0;
        /// <summary>매물 쪽 타일 수(상점 매물, 주점 영웅, 병영 병사, 대장간 제작법, 영웅의 전당 영웅).</summary>
        public int OfferRows => offerEntries.Count;
        /// <summary>보관함 쪽 타일 수(상점: 보관함 전체, 대장간: 장비). 다른 시설은 0.</summary>
        public int InventoryRows => storageEntries.Count;
        /// <summary>매물 쪽 제목(상점: 매물, 병영: 모집, 대장간: 제작, 주점: 고용, 영웅의 전당: 승급).</summary>
        public string OfferHeaderText => OpenFacility.HasValue ? FacilityText.OfferCaption(OpenFacility.Value) : string.Empty;
        /// <summary>격자가 보관함을 보여 주는가(상점·대장간 탭).</summary>
        public bool IsStorageView { get; private set; }
        /// <summary>지금 보이는 격자에서 고른 타일 순번. 없으면 -1.</summary>
        public int SelectedIndex => selected;
        /// <summary>상세 칸의 주 행동 단추(구매·고용·모집·제작·강화·승급·판매). 고른 타일이 없으면 숨겨진다.</summary>
        public UnityEngine.UI.Button ActionButton => window != null ? window.primaryButton : null;
        public string ActionText => window != null && window.primaryLabel != null ? window.primaryLabel.text : string.Empty;
        /// <summary>상세 칸의 둘째 단추(상점 잠금, 대장간 판매). 쓰지 않으면 숨겨진다.</summary>
        public UnityEngine.UI.Button SecondButton => window != null ? window.secondaryButton : null;
        public string SecondText => window != null && window.secondaryLabel != null ? window.secondaryLabel.text : string.Empty;
        /// <summary>열린 시설(상점 PREP-03, 주점 PREP-12)의 index번째 매물이 잠겨 있는지.</summary>
        public bool IsOfferLocked(int index) => OpenFacility == FacilityType.Tavern
            ? State != null && State.IsTavernLocked(index)
            : State?.Shop != null && State.Shop.IsLocked(index);
        public int ShopMaxLocked => State != null ? State.ShopMaxLocked : 0;
        public int ShopLockedCount => State?.Shop != null ? State.Shop.LockedCount : 0;
        /// <summary>지금 그려진 타일(테스트용). 보이지 않는 격자의 타일도 들어 있다.</summary>
        public int TileCount => presenter.TileCount;

        public void Configure(RunConfig start, GamePhaseView view, FacilityWindowView popup)
        {
            startConfig = start; phaseView = view; window = popup;
        }

        void Awake()
        {
            battle = GetComponent<GameBattleController>();
            spawner = GetComponent<GameUnitSpawner>();
            flow = GameSession.Flow;
            if (window != null)
            {
                window.gameObject.SetActive(false);
                if (window.tileTemplate != null) window.tileTemplate.gameObject.SetActive(false);
                Listen(window.upgradeButton, TryUpgradeFromButton);
                Listen(window.rerollButton, TryRerollFromButton);
                Listen(window.closeButton, Close);
                Listen(window.offersTab, () => ShowOffers());
                Listen(window.storageTab, () => ShowStorage());
                Listen(window.primaryButton, ActFromButton);
                Listen(window.secondaryButton, SecondFromButton);
            }
        }

        // 연 F로 다시 닫는다(UI-13, 사용자 2026-11-24). 같은 장면의 상호작용을 한 번 찾아 듣는다.
        void OnEnable()
        {
            if (interaction == null) interaction = FindAnyObjectByType<PreparationInteraction>();
            if (interaction != null) interaction.InteractKeyInPanel += OnInteractKeyInPanel;
        }

        void OnDisable()
        {
            if (interaction != null) interaction.InteractKeyInPanel -= OnInteractKeyInPanel;
        }

        void OnInteractKeyInPanel()
        {
            if (IsOpen) Close();
        }

        static void Listen(UnityEngine.UI.Button button, UnityAction action)
        {
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        RunState State => battle != null ? battle.RunLink.State : null;

        /// <summary>런 데이터에 설정의 시설·상점 창구를 붙인다(이미 있으면 그대로). 런이 없으면 null.</summary>
        RunState PreparedState()
        {
            RunState state = State;
            if (state == null || startConfig == null) return state;
            state.AddFacilities(startConfig.Facilities);
            state.SetupShop(startConfig.Economy);
            state.SetupEquipmentUpgrades(startConfig.EquipmentUpgrades);
            state.SetupPrepTime(startConfig.PrepTime);
            state.SetupHeroPromotion(startConfig.HeroPromotion);
            return state;
        }

        /// <summary>런 데이터의 시설 상태. 아직 없으면 설정의 시설을 시작 레벨로 붙인다. 런이 없으면 null.</summary>
        public FacilityState Facility(FacilityType type) => PreparedState()?.Facility(type);

        public string NameOf(FacilityType type)
        {
            if (startConfig != null)
                foreach (FacilityDefinition definition in startConfig.Facilities)
                    if (definition != null && definition.Type == type) return definition.DisplayName;
            return type.ToString();
        }

        /// <summary>준비 중 1인칭 탐색에서 시설 팝업을 연다. 전투 중·건설 중·시설이 없으면 false.</summary>
        public bool Open(FacilityType type)
        {
            if (flow.Phase != GamePhase.Preparation || phaseView == null || window == null) return false;
            if (Facility(type) == null)
            {
                Debug.LogWarning("런 데이터에 이 시설이 없어 팝업을 열지 않는다: " + type);
                return false;
            }
            if (!phaseView.EnterPanel()) return false;
            if (type == FacilityType.Shop) State.RestockShopIfNeeded(IsShopItemAvailable);
            if (type == FacilityType.Tavern) State.RestockTavernIfNeeded(IsHeroAvailable);
            OpenFacility = type;
            Message = string.Empty;
            IsStorageView = false;
            selected = -1;
            PopupBackdrop.Attach(window.gameObject);
            window.gameObject.SetActive(true);
            Rebuild();
            return true;
        }

        /// <summary>팝업을 닫고 1인칭 탐색으로 돌아간다. 닫기 버튼도 이것을 부른다.</summary>
        public void Close()
        {
            if (phaseView != null) phaseView.ExitPanel();
            Hide();
        }

        /// <summary>격자를 매물 쪽으로 바꾼다. 고른 타일은 풀린다.</summary>
        public bool ShowOffers() => SwitchView(false);

        /// <summary>격자를 보관함 쪽으로 바꾼다(상점·대장간만). 고른 타일은 풀린다.</summary>
        public bool ShowStorage() => HasStorage && SwitchView(true);

        bool HasStorage => OpenFacility == FacilityType.Shop || OpenFacility == FacilityType.Smithy;

        bool SwitchView(bool storage)
        {
            if (!IsOpen) return false;
            IsStorageView = storage;
            selected = -1;
            Message = string.Empty;
            Rebuild();
            return true;
        }

        /// <summary>지금 보이는 격자의 index번째 타일을 고른다. 이미 고른 타일을 다시 고르면 풀린다. 없는 번호면 false.</summary>
        public bool Select(int index)
        {
            List<FacilityEntry> entries = IsStorageView ? storageEntries : offerEntries;
            if (!IsOpen || index < 0 || index >= entries.Count) return false;
            selected = selected == index ? -1 : index;
            Message = string.Empty;
            Rebuild();
            return true;
        }

        /// <summary>고른 타일의 주 행동을 한다. 고른 타일이 없거나 할 수 없으면 false.</summary>
        public bool Act()
        {
            FacilityEntry entry = SelectedEntry;
            if (entry?.OnAction == null || !entry.CanAct) return false;
            LastActionSucceeded = false;
            entry.OnAction();
            return LastActionSucceeded;
        }

        /// <summary>고른 타일의 둘째 행동(상점 잠금, 대장간 판매)을 한다.</summary>
        public bool ActSecond()
        {
            FacilityEntry entry = SelectedEntry;
            if (entry?.OnSecond == null) return false;
            LastActionSucceeded = false;
            entry.OnSecond();
            return LastActionSucceeded;
        }

        void ActFromButton() => Act();
        void SecondFromButton() => ActSecond();
        void OnTileSelected(int index) => Select(index);

        // 상세 단추는 값을 돌려받지 않으므로 마지막 Try 결과를 남겨 둔다.
        bool LastActionSucceeded { get; set; }

        FacilityEntry SelectedEntry
        {
            get
            {
                List<FacilityEntry> entries = IsStorageView ? storageEntries : offerEntries;
                return selected >= 0 && selected < entries.Count ? entries[selected] : null;
            }
        }

        bool Done(bool result)
        {
            LastActionSucceeded = result;
            Rebuild();
            return result;
        }

        // 고른 것이 목록에서 사라지는 행동(구매·판매·고용) 뒤에는 선택을 푼다.
        bool DoneAndRelease(bool result)
        {
            if (result) selected = -1;
            return Done(result);
        }

        /// <summary>열린 시설을 한 레벨 올린다(D-1). 업그레이드 버튼이 부른다.</summary>
        public bool TryUpgrade()
        {
            if (!IsOpen || flow.Phase != GamePhase.Preparation) return false;
            FacilityState facility = Facility(OpenFacility.Value);
            if (facility == null) return false;
            if (facility.IsMaxLevel) { Message = "이미 최고 레벨입니다."; return Done(false); }
            Cost cost = facility.NextUpgradeCost;
            FacilityUpgradeCheck check = State.CheckUpgradeFacility(OpenFacility.Value);
            bool upgraded = check == FacilityUpgradeCheck.Ok && State.TryUpgradeFacility(OpenFacility.Value);
            if (upgraded && OpenFacility == FacilityType.TrainingGround) battle.RunLink.ApplyTraining();
            Message = upgraded ? $"레벨 {facility.Level + 1}(으)로 업그레이드 · {FacilityText.Describe(cost)}"
                : check == FacilityUpgradeCheck.NotEnoughTime ? "시간이 부족합니다." : "자금 부족: " + FacilityText.Describe(cost);
            return Done(upgraded);
        }

        public void TryUpgradeFromButton() => TryUpgrade();

        /// <summary>상점 매물의 index번째를 산다(D-5).</summary>
        public bool TryBuy(int index)
        {
            RunState state = State;
            if (OpenFacility != FacilityType.Shop || state?.Shop == null || index < 0 || index >= state.Shop.Stock.Count) return false;
            ItemDefinition item = state.Shop.Stock[index];
            Cost price = state.Shop.GetBuyPrice(item);
            bool bought = state.TryBuyAt(index);
            Message = bought ? $"{item.DisplayName} 구매 · {FacilityText.Describe(price)}" : $"{item.DisplayName}: 자금이 부족합니다.";
            return DoneAndRelease(bought);
        }

        /// <summary>보관함의 index번째 아이템을 판다(D-5).</summary>
        public bool TrySell(int index)
        {
            RunState state = State;
            if (OpenFacility != FacilityType.Shop || state?.Shop == null || index < 0 || index >= state.Inventory.Items.Count) return false;
            ItemInstance item = state.Inventory.Items[index];
            int price = state.Shop.GetInstanceSellPrice(item);
            bool sold = state.TrySell(item);
            if (sold) Message = $"{item.DisplayName} 판매 · {price}골드";
            return DoneAndRelease(sold);
        }

        /// <summary>주점 매물의 index번째 영웅을 예비 영웅으로 고용한다(D-3, UI-13). 비용을 내고 주점 앞에 나타난다.</summary>
        public bool TryHire(int index)
        {
            RunState state = State;
            if (OpenFacility != FacilityType.Tavern || state == null || flow.Phase != GamePhase.Preparation) return false;
            if (index < 0 || index >= state.TavernOffers.Count) return false;
            HeroDefinition hero = state.TavernOffers[index];
            UnitCombatAI unit = null;
            HireCheck check = HireCheck.NotOffered;
            if (spawner != null) unit = spawner.HireAtTavern(hero, -1, out check);
            Message = unit != null
                ? $"{hero.DisplayName} 고용 → 예비 영웅"
                : $"{hero.DisplayName}: " + FacilityText.Reason(check);
            return DoneAndRelease(unit != null);
        }

        /// <summary>골드를 내고 열린 시설의 매물을 새로 뽑는다(상점 PREP-02, 주점 PREP-12). 리롤 버튼이 부른다.</summary>
        public bool TryReroll()
        {
            RunState state = State;
            if (OpenFacility == FacilityType.Tavern) return TryRerollTavern(state);
            if (OpenFacility != FacilityType.Shop || state?.Shop == null || flow.Phase != GamePhase.Preparation) return false;
            int cost = state.ShopRerollCost;
            ShopRerollCheck check = state.CheckShopReroll();
            bool rerolled = check == ShopRerollCheck.Ok && state.TryRerollShop(IsShopItemAvailable);
            Message = rerolled ? $"목록 리롤 · {cost}골드" : "리롤: " + FacilityText.Reason(check, cost);
            if (rerolled && !IsStorageView) selected = -1;
            return Done(rerolled);
        }

        public void TryRerollFromButton() => TryReroll();

        bool TryRerollTavern(RunState state)
        {
            if (state == null || flow.Phase != GamePhase.Preparation) return false;
            int cost = state.TavernRerollCost;
            TavernRerollCheck check = state.CheckTavernReroll();
            bool rerolled = check == TavernRerollCheck.Ok && state.TryRerollTavern(IsHeroAvailable);
            Message = rerolled ? $"영웅 목록 리롤 · {cost}골드" : "리롤: " + FacilityText.Reason(check, cost);
            if (rerolled) selected = -1;
            return Done(rerolled);
        }

        /// <summary>열린 시설 매물의 index번째 잠금을 토글한다(상점 PREP-03, 주점 PREP-12). 매물 상세의 잠금 단추가 부른다.</summary>
        public bool TryToggleLock(int index)
        {
            RunState state = State;
            if (OpenFacility == FacilityType.Tavern) return TryToggleTavernLock(state, index);
            if (OpenFacility != FacilityType.Shop || state?.Shop == null || flow.Phase != GamePhase.Preparation) return false;
            if (index < 0 || index >= state.Shop.Stock.Count) return false;
            bool wasLocked = state.Shop.IsLocked(index);
            ShopLockCheck check = state.CheckShopLock(index);
            bool toggled = check == ShopLockCheck.Ok && state.TryToggleShopLock(index);
            ItemDefinition item = state.Shop.Stock[index];
            Message = toggled
                ? (wasLocked ? $"{item.DisplayName} 잠금 해제" : $"{item.DisplayName} 잠금 (최대 {state.ShopMaxLocked}개)")
                : FacilityText.Reason(check, state.ShopMaxLocked);
            return Done(toggled);
        }

        bool TryToggleTavernLock(RunState state, int index)
        {
            if (state == null || flow.Phase != GamePhase.Preparation) return false;
            if (index < 0 || index >= state.TavernOffers.Count) return false;
            bool wasLocked = state.IsTavernLocked(index);
            TavernLockCheck check = state.CheckTavernLock(index);
            bool toggled = check == TavernLockCheck.Ok && state.TryToggleTavernLock(index);
            HeroDefinition hero = state.TavernOffers[index];
            Message = toggled
                ? (wasLocked ? $"{hero.DisplayName} 잠금 해제" : $"{hero.DisplayName} 잠금 (최대 {state.TavernMaxLocked}명)")
                : FacilityText.Reason(check, state.TavernMaxLocked);
            return Done(toggled);
        }

        UnlockCatalog Unlocks => startConfig != null ? startConfig.UnlockCatalog : null;

        // 해금 트랙(META-07)이 있으면 트랙을 보고, 없으면 예전 해금 플래그를 본다. 시설 레벨 조건은 풀이 따로 맡는다.
        bool IsAvailable(IUnlockable content, UnlockPayloadKind kind)
        {
            if (content == null) return false;
            UnlockCatalog catalog = Unlocks;
            return catalog != null
                ? UnlockTracks.IsContentAvailable(GameSession.Meta, catalog, kind, content.Id)
                : GameSession.Meta.IsUnlocked(content);
        }

        bool IsShopItemAvailable(ItemDefinition item) => IsAvailable(item, UnlockPayloadKind.ShopItem);
        bool IsRecipeAvailable(ItemDefinition item) => IsAvailable(item, UnlockPayloadKind.EquipmentRecipe);
        bool IsHeroAvailable(HeroDefinition hero) => IsAvailable(hero, UnlockPayloadKind.Hero);

        bool runReadyHandled;

        /// <summary>해금 항목 이름 바꾸기·환불(META-10). 고친 곳의 수. 무엇을 했는지는 개발자 로그에만 남긴다.</summary>
        public static int MigrateUnlocks(UnlockCatalog catalog)
        {
            if (catalog == null || GameSession.Meta == null) return 0;
            var log = new List<string>();
            int changes = UnlockTracks.Migrate(GameSession.Meta, catalog, catalog.Renames, log);
            if (log.Count > 0) Debug.Log("Meta save migrated (META-10):\n- " + string.Join("\n- ", log));
            return changes;
        }

        /// <summary>
        /// 런 데이터가 씬에 붙은 직후 한 번 부른다(META-07). 예전 해금 목록을 해금 트랙으로 옮기고,
        /// 새 런이면 열린 시작 보너스(골드·아이템·일반병)를 준다. 되살린 런에는 다시 주지 않는다.
        /// </summary>
        public void OnRunReady(bool restored)
        {
            if (runReadyHandled) return;
            runReadyHandled = true;
            UnlockCatalog catalog = Unlocks;
            RunState state = PreparedState();
            if (catalog == null || state == null) return;

            // 업데이트로 바뀌거나 없어진 해금 항목을 먼저 고친다(META-10).
            bool migrated = MigrateUnlocks(catalog) > 0;
            if (UnlockTracks.ImportLegacyUnlocks(GameSession.Meta, catalog) > 0 || migrated) GameSession.SaveMeta();
            if (restored) return;

            UnlockStartingBonus bonus = UnlockTracks.StartingBonus(GameSession.Meta, catalog);
            if (bonus.IsEmpty) return;
            if (bonus.Gold > 0) state.Wallet.AddGold(bonus.Gold);
            IRunContentLookup content = battle.RunLink.Content;
            foreach (KeyValuePair<string, int> entry in bonus.Items)
            {
                ItemDefinition item = content != null ? content.Item(entry.Key) : null;
                if (item == null) { Debug.LogWarning("Starting bonus item not found: " + entry.Key); continue; }
                for (int i = 0; i < entry.Value; i++) state.Inventory.Add(item);
            }
            SoldierDefinition grunt = StartingGrunt(state);
            for (int i = 0; i < bonus.Grunts; i++)
            {
                if (grunt == null || spawner == null || spawner.Recruit(grunt, FacilityType.TrainingGround) == null)
                {
                    Debug.LogWarning($"Starting bonus grunts: {bonus.Grunts - i} could not be added.");
                    break;
                }
            }
        }

        // 시작 보너스 일반병은 병영 시작 레벨에서 모집할 수 있는 첫 종류다.
        static SoldierDefinition StartingGrunt(RunState state)
        {
            IReadOnlyList<SoldierDefinition> soldiers = state.RecruitableSoldiers;
            return soldiers != null && soldiers.Count > 0 ? soldiers[0] : null;
        }

        /// <summary>대장간 레시피의 index번째 장비를 만든다(D-6). 비용을 내고 보관함에 넣는다.</summary>
        public bool TryCraft(int index)
        {
            RunState state = State;
            if (OpenFacility != FacilityType.Smithy || state == null || flow.Phase != GamePhase.Preparation) return false;
            IReadOnlyList<CraftingRecipe> recipes = state.CraftableRecipes(IsRecipeAvailable);
            if (index < 0 || index >= recipes.Count) return false;
            CraftingRecipe recipe = recipes[index];
            CraftCheck check = state.CheckCraft(recipe.item, IsRecipeAvailable);
            bool crafted = check == CraftCheck.Ok && state.TryCraft(recipe.item, IsRecipeAvailable) != null;
            Message = crafted ? $"{recipe.item.DisplayName} 제작 · {FacilityText.Describe(recipe.cost)}"
                : $"{recipe.item.DisplayName}: " + FacilityText.Reason(check);
            return Done(crafted);
        }

        /// <summary>대장간에서 보관함 장비의 index번째(장비만 센 순번)를 판다(D-6).</summary>
        public bool TrySellEquipment(int index)
        {
            RunState state = State;
            if (OpenFacility != FacilityType.Smithy || state?.Shop == null || flow.Phase != GamePhase.Preparation) return false;
            List<ItemInstance> equipment = FacilityEntryBuilder.EquipmentIn(state.Inventory);
            if (index < 0 || index >= equipment.Count) return false;
            ItemInstance item = equipment[index];
            int price = state.Shop.GetInstanceSellPrice(item);
            bool sold = state.TrySellAtSmithy(item);
            if (sold) Message = $"{item.DisplayName} 판매 · {price}골드";
            return DoneAndRelease(sold);
        }

        /// <summary>대장간에서 보관함 장비의 index번째(장비만 센 순번)를 한 단계 강화한다(PREP-01).</summary>
        public bool TryUpgradeEquipment(int index)
        {
            RunState state = State;
            if (OpenFacility != FacilityType.Smithy || state == null || flow.Phase != GamePhase.Preparation) return false;
            List<ItemInstance> equipment = FacilityEntryBuilder.EquipmentIn(state.Inventory);
            if (index < 0 || index >= equipment.Count) return false;
            ItemInstance item = equipment[index];
            EquipmentUpgradeCheck check = state.CheckUpgradeEquipment(item);
            bool upgraded = check == EquipmentUpgradeCheck.Allowed && state.TryUpgradeEquipment(item);
            Message = upgraded ? $"{item.DisplayName} 강화" : $"{item.DisplayName}: " + FacilityText.UpgradeReason(check);
            return Done(upgraded);
        }

        /// <summary>영웅의 전당에서 승급 대상 영웅(플레이어 제외)의 index번째를 한 등급 올린다(PREP-10). 비용과 준비 시간을 낸다.</summary>
        public bool TryPromote(int index)
        {
            RunState state = State;
            if (OpenFacility != FacilityType.HeroHall || state == null || flow.Phase != GamePhase.Preparation) return false;
            IReadOnlyList<RunHero> heroes = state.GradedHeroes;
            if (index < 0 || index >= heroes.Count) return false;
            RunHero hero = heroes[index];
            state.TryGetNextGradeStep(hero, out HeroGradeStep step);
            HeroPromoteCheck check = battle != null && battle.RunLink != null ? battle.RunLink.TryPromote(hero) : HeroPromoteCheck.NotConfigured;
            bool promoted = check == HeroPromoteCheck.Ok;
            Message = promoted ? $"{hero.Definition.DisplayName} {hero.Grade}등급으로 승급 · {FacilityText.Describe(step.cost)}"
                : $"{hero.Definition.DisplayName}: " + FacilityText.Reason(check);
            return Done(promoted);
        }

        /// <summary>병영에서 모집할 수 있는 잡졸의 index번째를 모집한다(D-4). 비용을 낸다. 새 잡졸은 보관 병사가 된다(UI-07).</summary>
        public bool TryRecruit(int index)
        {
            RunState state = State;
            if (OpenFacility != FacilityType.TrainingGround || state == null || flow.Phase != GamePhase.Preparation) return false;
            IReadOnlyList<SoldierDefinition> soldiers = state.RecruitableSoldiers;
            if (index < 0 || index >= soldiers.Count || soldiers[index] == null) return false;
            SoldierDefinition soldier = soldiers[index];
            RecruitCheck check = state.CheckBarracksRecruit(soldier);
            UnitCombatAI unit = null;
            if (check == RecruitCheck.Ok && spawner != null) unit = spawner.RecruitAtBarracks(soldier);
            Message = unit != null ? $"{soldier.DisplayName} 모집 · {FacilityText.Describe(soldier.RecruitCost)} -> 보관"
                : $"{soldier.DisplayName}: " + FacilityText.Reason(check);
            return Done(unit != null);
        }

        /// <summary>
        /// 시간을 쓰는 행동의 짧은 꼬리(PREP-11): " · 1시간 · 장인 1명". 시간 설정이 없거나 0시간이면 비어 있다.
        /// 장인을 쓰지 않는 행동(승급)은 시간만 붙는다.
        /// </summary>
        public static string WorkTime(RunState state, float hours, int artisans) =>
            FacilityText.WorkTime(state, hours, artisans);

        void Hide()
        {
            OpenFacility = null;
            selected = -1;
            if (window != null) window.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!OpenFacility.HasValue) return;
            // Esc(PreparationInteraction)나 단계 전환으로 팝업 화면이 끝나면 함께 닫는다.
            if (phaseView == null || !phaseView.IsPanelView) Hide();
        }

        void Rebuild()
        {
            FacilityState facility = OpenFacility.HasValue ? Facility(OpenFacility.Value) : null;
            if (facility == null || window == null) return;
            RunState state = State;
            FacilityEntryBuilder.Build(this, facility.Definition.Type, state, IsRecipeAvailable, offerEntries, storageEntries);
            if (!HasStorage) IsStorageView = false;
            List<FacilityEntry> visible = IsStorageView ? storageEntries : offerEntries;
            if (selected >= visible.Count) selected = -1;
            presenter.Render(window, facility, state, offerEntries, storageEntries,
                HasStorage, IsStorageView, selected, SelectedEntry, Message, OnTileSelected);
        }
    }
}
