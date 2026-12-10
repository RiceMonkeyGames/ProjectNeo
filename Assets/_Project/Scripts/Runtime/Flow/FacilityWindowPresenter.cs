using System;
using System.Collections.Generic;
using ProjectNeo.Facilities;
using ProjectNeo.Run;
using ProjectNeo.Stats;
using ProjectNeo.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// <see cref="FacilityWindowView"/>의 타일 격자·탭·상세 영역 갱신을 담당하는 UI 글루(<see cref="GameFacilities"/> 소유).
    /// </summary>
    internal sealed class FacilityWindowPresenter
    {
        static readonly StatType[] DetailStats = { StatType.MaxHealth, StatType.Attack, StatType.Defense };
        readonly List<FacilityTileView> tiles = new List<FacilityTileView>();

        public int TileCount => tiles.Count;

        public void Render(FacilityWindowView window, FacilityState facility, RunState state,
            List<FacilityEntry> offerEntries, List<FacilityEntry> storageEntries,
            bool hasStorage, bool isStorageView, int selected, FacilityEntry selectedEntry,
            string message, Action<int> onSelect)
        {
            FacilityType type = facility.Definition.Type;
            List<FacilityEntry> visible = isStorageView ? storageEntries : offerEntries;

            if (window.title != null) window.title.text = facility.Definition.DisplayName;
            if (window.status != null)
                window.status.text = $"레벨 {facility.Level + 1} / {facility.Definition.Levels.Count} · " + FacilityText.DescribeWallet(state.Wallet);
            if (window.upgradeLabel != null)
                window.upgradeLabel.text = facility.IsMaxLevel ? "최고 레벨"
                    : "업그레이드 · " + FacilityText.Describe(facility.NextUpgradeCost) + FacilityText.WorkTime(state, state.FacilityUpgradeHours, RunState.DirectActionArtisans);
            if (window.upgradeButton != null) window.upgradeButton.interactable = !facility.IsMaxLevel;

            // 왼쪽 칸 위: 상점·대장간은 탭 두 개, 나머지는 제목과 수.
            if (window.header != null)
            {
                window.header.gameObject.SetActive(!hasStorage);
                window.header.text = FacilityText.OfferCaption(type);
            }
            if (window.count != null)
            {
                window.count.gameObject.SetActive(!hasStorage);
                window.count.text = offerEntries.Count.ToString();
            }
            if (window.offersTab != null) window.offersTab.gameObject.SetActive(hasStorage);
            if (window.storageTab != null) window.storageTab.gameObject.SetActive(hasStorage);
            if (window.offersTabLabel != null) window.offersTabLabel.text = $"{FacilityText.OfferCaption(type)} {offerEntries.Count}";
            if (window.storageTabLabel != null) window.storageTabLabel.text = $"{FacilityText.StorageCaption(type)} {storageEntries.Count}";
            if (hasStorage) window.MarkTab(isStorageView);

            ClearTiles();
            if (window.offerScroll != null) window.offerScroll.SetActive(!isStorageView);
            if (window.storageScroll != null) window.storageScroll.SetActive(isStorageView);
            FillGrid(window, window.offerGrid, offerEntries, !isStorageView, selected, onSelect);
            FillGrid(window, window.storageGrid, storageEntries, isStorageView, selected, onSelect);
            if (window.emptyLabel != null)
            {
                window.emptyLabel.gameObject.SetActive(visible.Count == 0);
                window.emptyLabel.text = FacilityText.EmptyText(type, isStorageView);
            }

            ShowDetail(window, selectedEntry, facility, state);
            if (window.notice != null) window.notice.text = message;
            bool tavern = type == FacilityType.Tavern;
            bool rerolls = (type == FacilityType.Shop && state.Shop != null) || tavern;
            if (window.rerollButton != null)
            {
                window.rerollButton.gameObject.SetActive(rerolls);
                // 주점(PREP-12): 골드가 모자라거나 모든 칸이 잠겼으면 누를 수 없다.
                window.rerollButton.interactable = !tavern || state.CheckTavernReroll() == TavernRerollCheck.Ok;
            }
            if (rerolls && window.rerollLabel != null)
                window.rerollLabel.text = $"리롤 · {(tavern ? state.TavernRerollCost : state.ShopRerollCost)}골드";
        }

        void FillGrid(FacilityWindowView window, RectTransform grid, List<FacilityEntry> entries,
            bool showing, int selected, Action<int> onSelect)
        {
            if (grid == null || window.tileTemplate == null) return;
            for (int i = 0; i < entries.Count; i++)
            {
                int index = i;
                FacilityEntry entry = entries[i];
                FacilityTileView tile = UnityEngine.Object.Instantiate(window.tileTemplate, grid);
                tile.gameObject.SetActive(true);
                tile.Show(entry.Name, entry.Sub, entry.Icon, entry.Tag, showing && index == selected, entry.Dim, () => onSelect(index));
                tiles.Add(tile);
            }
        }

        static void ShowDetail(FacilityWindowView window, FacilityEntry entry, FacilityState facility, RunState state)
        {
            FacilityType type = facility.Definition.Type;
            if (window.detailTitle != null) window.detailTitle.text = entry != null ? entry.Name : FacilityText.Purpose(type);
            if (window.detailPrice != null) window.detailPrice.text = entry != null ? entry.Price ?? string.Empty : string.Empty;
            if (window.detailThumbnail != null) window.detailThumbnail.SetActive(entry != null);
            if (window.detailIcon != null)
            {
                window.detailIcon.sprite = entry?.Icon;
                window.detailIcon.enabled = entry?.Icon != null;
            }
            if (window.statsRoot != null) window.statsRoot.SetActive(entry?.Stats != null);
            if (entry?.Stats != null && window.statValues != null)
            {
                for (int i = 0; i < DetailStats.Length && i < window.statValues.Length; i++)
                    if (window.statValues[i] != null) window.statValues[i].text = FacilityText.StatText(entry.Stats, DetailStats[i]);
            }
            if (window.detailBody != null)
                window.detailBody.text = entry != null ? entry.Detail ?? string.Empty : FacilityText.FacilityInfo(type, facility, state);
            ShowButton(window.primaryButton, window.primaryLabel, entry?.OnAction != null ? entry.Action : null, entry != null && entry.CanAct);
            ShowButton(window.secondaryButton, window.secondaryLabel, entry?.OnSecond != null ? entry.Second : null, true);
        }

        static void ShowButton(Button button, TMP_Text label, string caption, bool interactable)
        {
            if (button == null) return;
            button.gameObject.SetActive(!string.IsNullOrEmpty(caption));
            button.interactable = interactable;
            if (label != null) label.text = caption ?? string.Empty;
        }

        public void ClearTiles()
        {
            foreach (FacilityTileView tile in tiles)
            {
                if (tile == null) continue;
                // 같은 프레임에 다시 그리므로 먼저 끈다.
                tile.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(tile.gameObject);
            }
            tiles.Clear();
        }
    }
}
