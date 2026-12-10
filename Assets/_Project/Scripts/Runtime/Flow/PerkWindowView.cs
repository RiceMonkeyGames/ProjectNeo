using System.Collections.Generic;
using ProjectNeo.Meta;
using ProjectNeo.Run;
using ProjectNeo.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 퍽 창(<see cref="GamePerkWindow"/>)의 UI 요소 참조와 상태 갱신을 맡는 협력자.
    /// </summary>
    internal sealed class PerkWindowView
    {
        public static readonly Color FallbackAccent = new Color32(0xE3, 0xBB, 0x71, 0xFF);
        public static readonly Color RowFill = new Color32(0x22, 0x26, 0x2A, 0xFF);
        public static readonly Color RowSelected = new Color32(0x3B, 0x33, 0x22, 0xFF);
        public static readonly Color RowLocked = new Color32(0x16, 0x19, 0x1C, 0xFF);
        public static readonly Color ThinFrame = new Color(0.85f, 0.85f, 0.85f, 0.6f);
        public static readonly Color LockedFrame = new Color(0.85f, 0.85f, 0.85f, 0.2f);
        public static readonly Color PlateFill = new Color32(0x24, 0x4A, 0x66, 0xFF);
        public static readonly Color PlateOff = new Color32(0x1A, 0x22, 0x28, 0xFF);
        public static readonly Color NameText = new Color32(0xF2, 0xEA, 0xD8, 0xFF);
        public static readonly Color MutedText = new Color32(0xA9, 0xB8, 0xC2, 0xFF);
        public static readonly Color LockedText = new Color32(0x6F, 0x7C, 0x86, 0xFF);
        const float LockedAlpha = 0.55f;

        public struct TreeRow
        {
            public Button button;
            public Image fill;
            public Image frame;
            public TMP_Text name;
            public TMP_Text count;
        }

        public sealed class Tile
        {
            public PerkDefinition perk;
            public Button button;
            public CanvasGroup group;
            public Image fill;
            public Image selection;
            public Image thumbFrame;
            public TMP_Text name;
            public GameObject tag;
        }

        public readonly List<Tile> tiles = new List<Tile>();
        public readonly List<TreeRow> treeRows = new List<TreeRow>();
        public GameObject panel;
        public GameObject rewardButton;
        public RectTransform tileGrid;
        public TMP_Text pointsLabel;
        public TMP_Text statusLabel;
        public TMP_Text gridTitle;
        public TMP_Text gridCount;
        public Image detailThumbFrame;
        public TMP_Text detailTitle;
        public TMP_Text detailLabel;
        public TMP_Text detailInfo;
        public Button acquireButton;
        public Image acquireFill;
        public TMP_Text acquireLabel;

        public bool IsBuilt => panel != null;
        public bool IsOpen => panel != null && panel.activeSelf;
        public bool IsRewardButtonVisible => rewardButton != null && rewardButton.activeSelf;
        public string PointsText => pointsLabel != null ? pointsLabel.text : string.Empty;
        public string StatusText => statusLabel != null ? statusLabel.text : string.Empty;
        public string DetailText => detailTitle != null ? detailTitle.text + "\n" + detailLabel.text + "\n" + detailInfo.text : string.Empty;
        public int RowCount => tiles.Count;

        public void DestroyCanvas()
        {
            if (panel != null) Object.Destroy(panel.transform.parent.gameObject);
            tiles.Clear();
            treeRows.Clear();
            panel = null;
        }

        public string RowText(PerkWindowModel model, PerkDefinition perk)
        {
            foreach (Tile tile in tiles)
                if (tile.perk == perk) return tile.name.text + "\n" + model.StateText(perk);
            return string.Empty;
        }

        public void Refresh(PerkWindowModel model, PerkTreeCatalog trees, int treeIndex, HudStyle style)
        {
            if (model == null) return;
            Color accent = style != null ? style.WindowAccent : FallbackAccent;
            pointsLabel.text = model.PointsText;
            statusLabel.text = model.Notice;
            for (int i = 0; i < treeRows.Count; i++)
            {
                PerkTreeDefinition tree = i < trees.Trees.Count ? trees.Trees[i] : null;
                treeRows[i].button.gameObject.SetActive(tree != null);
                if (tree == null) continue;
                bool on = i == treeIndex;
                int taken = TakenCount(model, tree);
                treeRows[i].name.text = tree.DisplayName;
                treeRows[i].count.text = $"{taken}/{tree.Perks.Count}";
                treeRows[i].count.color = taken > 0 && taken == tree.Perks.Count ? accent : MutedText;
                treeRows[i].fill.color = on ? RowSelected : RowFill;
                SetFrame(treeRows[i].frame, on ? accent : Color.clear);
            }
            PerkTreeDefinition current = treeIndex < trees.Trees.Count ? trees.Trees[treeIndex] : null;
            gridTitle.text = current != null ? current.DisplayName : string.Empty;
            gridCount.text = current != null ? $"{TakenCount(model, current)} / {current.Perks.Count}" : string.Empty;
            foreach (Tile tile in tiles)
            {
                PerkDefinition perk = tile.perk;
                bool taken = model.IsAllocated(perk);
                bool open = model.CanAllocate(perk);
                bool picked = perk == model.SelectedPerk;
                bool locked = !taken && !open;
                tile.name.text = perk.DisplayName;
                tile.name.color = picked ? accent : NameText;
                tile.fill.color = picked ? RowSelected : locked ? RowLocked : RowFill;
                tile.group.alpha = locked && !picked ? LockedAlpha : 1f;
                SetFrame(tile.selection, picked ? accent : Color.clear);
                SetFrame(tile.thumbFrame, taken ? accent : locked ? LockedFrame : ThinFrame);
                tile.tag.SetActive(taken);
            }
            PerkDefinition selected = model.SelectedPerk;
            bool selectedTaken = selected != null && model.IsAllocated(selected);
            detailTitle.text = selected != null ? selected.DisplayName : "특성을 고르세요";
            detailTitle.color = selected != null ? NameText : MutedText;
            detailLabel.text = selected != null ? PerkWindowModel.Describe(selected) : "타일을 눌러 효과를 보고, 아래 획득 단추로 얻으세요.";
            detailLabel.color = MutedText;
            detailInfo.text = DetailInfo(model, selected, accent);
            SetFrame(detailThumbFrame, selectedTaken ? accent : ThinFrame);
            detailThumbFrame.transform.parent.gameObject.SetActive(selected != null);
            acquireLabel.text = model.AcquireLabel;
            bool canAcquire = selected != null && model.CanAllocate(selected);
            acquireFill.color = canAcquire ? PlateFill : PlateOff;
            acquireLabel.color = canAcquire ? NameText : selectedTaken ? accent : LockedText;
        }

        public static void SetFrame(Image frame, Color color)
        {
            if (frame.sprite != null) { frame.color = color; return; }
            var outline = frame.GetComponent<Outline>();
            if (outline != null) outline.effectColor = color;
        }

        // 상세 아래 정보 줄: 선행(아직 못 얻은 선행은 금색). 모든 퍽이 1포인트라 비용 줄은 없다.
        static string DetailInfo(PerkWindowModel model, PerkDefinition perk, Color accent)
        {
            if (perk == null || perk.Prerequisites == null || perk.Prerequisites.Count == 0) return string.Empty;
            var names = new List<string>();
            foreach (PerkDefinition need in perk.Prerequisites)
                if (need != null) names.Add(model.IsAllocated(need) ? need.DisplayName : $"<color=#{ColorUtility.ToHtmlStringRGB(accent)}>{need.DisplayName}</color>");
            return $"<color=#{ColorUtility.ToHtmlStringRGB(MutedText)}>선행</color>  {string.Join(", ", names)}";
        }

        static int TakenCount(PerkWindowModel model, PerkTreeDefinition tree)
        {
            int count = 0;
            foreach (PerkDefinition perk in tree.Perks) if (perk != null && model.IsAllocated(perk)) count++;
            return count;
        }
    }
}
