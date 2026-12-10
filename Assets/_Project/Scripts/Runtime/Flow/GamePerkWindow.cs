using ProjectNeo.Controls;
using ProjectNeo.Meta;
using ProjectNeo.Run;
using ProjectNeo.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 퍽 창(META-09, UI-13 리메이크). 왼쪽에서 트리를 고르고, 가운데 3×3 타일에서 퍽을 고르고, 오른쪽 아래 '획득' 판 단추로 이번 런에 찍는다.
    /// 모양은 분대 편성 창(<c>SquadOrganizationSetup</c>)을 따른다(사용자 B안 2026-11-24): 1280×720 기준 800×560 금테 판, 여백 24,
    /// 칸마다 금색 머리글과 오른쪽 개수, 편성 줄과 같은 줄 바탕(고르면 금색 테두리), 가운데 남색 썸네일, 아래 이름, 얻은 퍽은 금색 딱지.
    /// 모든 퍽은 1포인트라 비용은 보이지 않는다. 썸네일은 아이콘 그림이 생기기 전까지 빈 칸이다.
    /// 판·테두리·글꼴은 <see cref="HudStyle"/>의 창 모양 값(없으면 단색 판). 규칙과 글자는 <see cref="PerkWindowModel"/>.
    /// 준비 단계 1인칭 탐색에서 K로 열고, 보상 화면에서는 'Perks' 버튼(또는 K)으로 연다.
    /// 전투 중에는 열리지 않는다(Q-06). Game.unity를 고치지 않도록 화면을 실행 중에 코드로 만든다(사용자 결정 2026-11-20).
    /// <see cref="GameBattleController"/>가 실행 중에 붙인다.
    /// </summary>
    public sealed class GamePerkWindow : MonoBehaviour
    {
        readonly PerkWindowView view = new PerkWindowView();
        GameBattleController battle;
        GamePhaseView phaseView;
        PerkTreeCatalog trees;
        HudStyle style;
        GameFlow flow;
        InputAction toggle;
        PerkWindowModel model;
        int treeIndex;

        public bool IsOpen => view.IsOpen;
        public bool IsRewardButtonVisible => view.IsRewardButtonVisible;
        public string PointsText => view.PointsText;
        public string StatusText => view.StatusText;
        /// <summary>오른쪽 상세의 제목과 본문을 이어 읽는다(테스트용).</summary>
        public string DetailText => view.DetailText;
        /// <summary>지금 고른 트리에 보이는 타일 수.</summary>
        public int RowCount => view.RowCount;
        public int TreeIndex => treeIndex;
        public PerkDefinition SelectedPerk => model?.SelectedPerk;
        public string KeyText => toggle != null ? toggle.GetBindingDisplayString() : "K";
        public PerkTreeCatalog Trees => trees;

        public void Configure(GamePhaseView phase, PerkTreeCatalog perkTrees, HudStyle hudStyle = null)
        {
            phaseView = phase;
            trees = perkTrees;
            style = hudStyle;
            // 모양 값을 받은 뒤에 화면을 만든다(다시 부르면 새로 만든다).
            view.DestroyCanvas();
            PerkWindowUiBuilder.Build(this, view, style);
        }

        void Awake()
        {
            battle = GetComponent<GameBattleController>();
            flow = GameSession.Flow;
            toggle = KeyBindings.Create(KeyActionId.Perks);
        }

        void OnEnable() => toggle?.Enable();
        void OnDisable() => toggle?.Disable();
        void OnDestroy() => toggle?.Dispose();

        RunState State => battle != null ? battle.RunLink.State : null;

        /// <summary>퍽 창을 연다. 준비 단계(1인칭 탐색)나 보상 화면에서만 열린다. 열었으면 true.</summary>
        public bool Open()
        {
            if (!view.IsBuilt) PerkWindowUiBuilder.Build(this, view, style);
            if (IsOpen || trees == null || State?.Perks == null) return false;
            if (flow.Phase == GamePhase.Preparation)
            {
                if (phaseView == null || !phaseView.IsExplorationView || !phaseView.EnterPanel()) return false;
            }
            else if (flow.Phase != GamePhase.Reward) return false;
            model = new PerkWindowModel(State, trees);
            treeIndex = 0;
            PerkWindowUiBuilder.BuildTiles(this, view, trees, treeIndex, style);
            view.panel.SetActive(true);
            view.Refresh(model, trees, treeIndex, style);
            return true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            model?.Select(null);
            view.panel.SetActive(false);
            if (flow.Phase == GamePhase.Preparation && phaseView != null) phaseView.ExitPanel();
        }

        /// <summary>왼쪽 트리 줄이 부른다. 타일을 그 트리로 바꾸고 고른 퍽을 비운다.</summary>
        public void SelectTree(int index)
        {
            if (model == null || trees == null || index < 0 || index >= trees.Trees.Count || trees.Trees[index] == null) return;
            treeIndex = index;
            model.Select(null);
            PerkWindowUiBuilder.BuildTiles(this, view, trees, treeIndex, style);
            view.Refresh(model, trees, treeIndex, style);
        }

        /// <summary>타일을 고른다. 타일 버튼이 부르고 테스트도 쓴다. 고르기만 하고 얻지는 않는다.</summary>
        public void Select(PerkDefinition perk)
        {
            if (model == null) return;
            model.Select(perk);
            view.Refresh(model, trees, treeIndex, style);
        }

        /// <summary>고른 퍽을 얻는다. 오른쪽 아래 획득 단추가 부르고 테스트도 쓴다.</summary>
        public UnlockClickResult Acquire()
        {
            if (model == null) return UnlockClickResult.Refused;
            UnlockClickResult result = model.Acquire();
            // 보상 화면의 저장은 이미 끝났으므로, 여기서 찍은 퍽도 이어 하기에 남도록 다시 저장한다.
            if (result == UnlockClickResult.Opened && flow.Phase == GamePhase.Reward) battle.SaveRun(RunSaveTrigger.RewardGranted);
            view.Refresh(model, trees, treeIndex, style);
            return result;
        }

        /// <summary>타일 하나의 이름과 상태 글(획득함 / 필요: … / 획득 가능)을 이어 읽는다(테스트용).</summary>
        public string RowText(PerkDefinition perk) => view.RowText(model, perk);

        void Update()
        {
            if (!view.IsBuilt || GamePause.OptionsOpen) return;
            if (toggle != null && toggle.WasPressedThisFrame())
            {
                if (IsOpen) Close();
                else Open();
            }
            // Esc(준비 단계는 PreparationInteraction이 팝업 화면을 끝낸다)나 단계 전환으로 닫는다.
            if (IsOpen && flow.Phase == GamePhase.Preparation && (phaseView == null || !phaseView.IsPanelView)) view.panel.SetActive(false);
            if (IsOpen && flow.Phase == GamePhase.Reward && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
            if (IsOpen && flow.Phase != GamePhase.Preparation && flow.Phase != GamePhase.Reward) view.panel.SetActive(false);
            if (view.rewardButton != null)
            {
                bool show = flow.Phase == GamePhase.Reward && !IsOpen && trees != null && State?.Perks != null;
                if (show && !view.rewardButton.activeSelf) view.rewardButton.GetComponentInChildren<TMP_Text>(true).text = $"특성 ({KeyText})";
                if (view.rewardButton.activeSelf != show) view.rewardButton.SetActive(show);
            }
        }
    }
}
