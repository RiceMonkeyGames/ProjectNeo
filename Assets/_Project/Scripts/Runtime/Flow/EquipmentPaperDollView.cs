using System.Collections.Generic;
using ProjectNeo.Economy;
using ProjectNeo.Run;
using ProjectNeo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 장비 창 B안(착용 칸 + 보관함 격자 + 스탯 미리보기 + 호버 툴팁)의 UI 갱신 협력자(<see cref="GameEquipment"/> 소유).
    /// </summary>
    internal sealed class EquipmentPaperDollView
    {
        const float TooltipGap = 6f;

        readonly List<EquipmentSlotView> wornViews = new List<EquipmentSlotView>();
        readonly List<EquipmentSlotView> slots = new List<EquipmentSlotView>();
        readonly Vector3[] cornerBuffer = new Vector3[4];
        ItemInstance hoveredItem;
        bool hoveredWorn;
        RectTransform hoveredRect;

        public int WornSlotCount => wornViews.Count;

        public List<string> WornSlotNames
        {
            get
            {
                var names = new List<string>();
                foreach (EquipmentSlotView view in wornViews)
                    if (view != null && !view.IsEmpty) names.Add(view.ItemName);
                return names;
            }
        }

        public static List<string> SlotNames(RectTransform parent)
        {
            var names = new List<string>();
            if (parent == null) return names;
            foreach (Transform child in parent)
            {
                if (!child.gameObject.activeSelf) continue;
                var slot = child.GetComponent<EquipmentSlotView>();
                if (slot != null && !slot.IsEmpty) names.Add(slot.ItemName);
            }
            return names;
        }

        public void Rebuild(GameEquipment owner, RunState state, RunHero hero)
        {
            Characters.Character character = hero.Character;
            ClearSlots();
            hoveredItem = null;
            if (owner.StatusLabel != null) owner.StatusLabel.text = EquipmentWindowText.SlotCountText(character);
            // 안내 문구 없이 방금 한 일만 보인다(사용자 2026-11-23).
            if (owner.BodyLabel != null) owner.BodyLabel.text = owner.Message ?? string.Empty;
            wornViews.Clear();
            // 무기·보조무기·방어구·장신구 칸(UI-07). 빈 칸에는 그 종류 그림을 흐리게 띄운다.
            if (character.CanEquip)
                foreach (EquipmentSlot kind in character.Slots)
                {
                    EquipmentSlotView slot = AddWornSlot(owner, kind);
                    ItemInstance item = character.EquippedIn(kind);
                    if (item == null) { slot.ShowEmpty(owner.PlaceholderSprite(kind)); continue; }
                    var wornRect = (RectTransform)slot.transform;
                    slot.Show(item.DisplayName, item.Definition.Icon, item.UpgradeLevel, () => owner.TryUnequipItemInternal(item),
                        () => Hover(owner, item, true, wornRect), () => Unhover(owner, item));
                }
            List<ItemInstance> gear = EquipmentWindowText.InventoryGear(state);
            int columns = owner.StorageColumns;
            int cells = Mathf.Max(owner.MinStorageCells, (gear.Count + columns - 1) / columns * columns);
            for (int i = 0; i < cells; i++)
            {
                EquipmentSlotView slot = AddSlot(owner.SlotTemplate, owner.StorageGrid);
                if (i >= gear.Count) { slot.ShowEmpty(null); continue; }
                int index = i;
                ItemInstance item = gear[i];
                var cellRect = (RectTransform)slot.transform;
                slot.Show(item.DisplayName, item.Definition.Icon, item.UpgradeLevel, () => owner.TryEquip(index),
                    () => Hover(owner, item, false, cellRect), () => Unhover(owner, item));
            }
            RefreshPreview(owner);
        }

        public void PreviewItem(GameEquipment owner, RunState state, RunHero hero, bool worn, int index)
        {
            IReadOnlyList<ItemInstance> source = worn ? hero.Character.Equipment : (IReadOnlyList<ItemInstance>)EquipmentWindowText.InventoryGear(state);
            if (index < 0 || index >= source.Count) { hoveredItem = null; RefreshPreview(owner); return; }
            Hover(owner, source[index], worn, null);
        }

        public void ClearSlots()
        {
            foreach (EquipmentSlotView slot in slots)
            {
                if (slot == null) continue;
                slot.gameObject.SetActive(false);
                Object.Destroy(slot.gameObject);
            }
            slots.Clear();
        }

        void Hover(GameEquipment owner, ItemInstance item, bool worn, RectTransform cell)
        {
            hoveredItem = item;
            hoveredWorn = worn;
            hoveredRect = cell;
            RefreshPreview(owner);
        }

        void Unhover(GameEquipment owner, ItemInstance item)
        {
            if (hoveredItem != item) return;
            hoveredItem = null;
            RefreshPreview(owner);
        }

        void RefreshPreview(GameEquipment owner)
        {
            RunHero hero = owner.SelectedHero;
            if (hero == null || !owner.PaperDoll) return;
            if (owner.StatsLabel != null)
                owner.StatsLabel.text = EquipmentWindowText.BuildStatsPreview(hero, hoveredItem, hoveredWorn);
            if (hoveredItem == null)
            {
                if (owner.DetailLabel != null) owner.DetailLabel.text = string.Empty;
                if (owner.TooltipRect != null) owner.TooltipRect.gameObject.SetActive(false);
                return;
            }
            if (owner.DetailLabel != null) owner.DetailLabel.text = EquipmentWindowText.BuildTooltipText(hoveredItem);
            PlaceTooltip(owner.TooltipRect, hoveredRect);
        }

        // 툴팁을 마우스를 올린 칸 오른쪽(창 밖으로 나가면 왼쪽)에 붙인다. 칸을 모르면(테스트) 창 가운데에 둔다.
        void PlaceTooltip(RectTransform tooltip, RectTransform cell)
        {
            if (tooltip == null) return;
            tooltip.gameObject.SetActive(true);
            tooltip.SetAsLastSibling();
            var parent = (RectTransform)tooltip.parent;
            LayoutRebuilder.ForceRebuildLayoutImmediate(tooltip);
            tooltip.anchorMin = tooltip.anchorMax = new Vector2(0.5f, 0.5f);
            if (cell == null || parent == null)
            {
                tooltip.pivot = new Vector2(0.5f, 0.5f);
                tooltip.anchoredPosition = Vector2.zero;
                return;
            }
            cell.GetWorldCorners(cornerBuffer); // 왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래
            Vector2 topLeft = parent.InverseTransformPoint(cornerBuffer[1]);
            Vector2 topRight = parent.InverseTransformPoint(cornerBuffer[2]);
            float width = tooltip.rect.width;
            bool right = topRight.x + TooltipGap + width <= parent.rect.xMax - TooltipGap;
            tooltip.pivot = new Vector2(right ? 0f : 1f, 1f);
            tooltip.anchoredPosition = right ? topRight + new Vector2(TooltipGap, 0f) : topLeft - new Vector2(TooltipGap, 0f);
        }

        EquipmentSlotView AddWornSlot(GameEquipment owner, EquipmentSlot kind)
        {
            int index = (int)kind;
            RectTransform[] anchors = owner.WornAnchors;
            RectTransform anchor = anchors != null && index < anchors.Length ? anchors[index] : null;
            EquipmentSlotView slot = AddSlot(owner.SlotTemplate, anchor != null ? anchor : owner.WornSlots);
            if (anchor != null)
            {
                var rect = (RectTransform)slot.transform;
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            wornViews.Add(slot);
            return slot;
        }

        EquipmentSlotView AddSlot(EquipmentSlotView template, RectTransform parent)
        {
            EquipmentSlotView slot = Object.Instantiate(template, parent);
            slot.gameObject.SetActive(true);
            slots.Add(slot);
            return slot;
        }
    }
}
