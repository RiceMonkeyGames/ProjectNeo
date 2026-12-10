using ProjectNeo.Meta;
using ProjectNeo.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ProjectNeo.Flow
{
    /// <summary>
    /// 퍽 창(<see cref="GamePerkWindow"/>)의 코드 생성 캔버스·판·칸·타일 빌더.
    /// </summary>
    internal static class PerkWindowUiBuilder
    {
        const int MaxTrees = 3;
        const int TileColumns = 3, TileRows = 3;

        // 분대 편성 창과 같은 크기·여백(SquadOrganizationSetup: 800×560, Pad 24, 제목 위 14·높이 36, 내용 위 60, 아래 단추 줄 36+12).
        const float PanelWidth = 800f, PanelHeight = 560f, Pad = 24f, TitleTop = 14f, TitleHeight = 36f, ColumnsTop = 60f;
        const float ButtonHeight = 36f, ButtonWidth = 160f, ButtonGap = 12f, ColumnsBottom = Pad + ButtonHeight + 12f;
        const float ColumnGap = 12f, TreeWidth = 150f, DetailWidth = 190f;
        // 편성 창 칸 안: 머리글(위 10, 높이 24), 목록은 안쪽 8, 위 42부터. 줄 높이 44.
        const float HeaderTop = 10f, HeaderHeight = 24f, ListInset = 8f, ListTop = HeaderTop + HeaderHeight + 8f, RowHeight = 44f;
        const float TileGap = 8f, TileThumb = 56f, DetailThumb = 72f;
        // 편성·장비 창 안쪽 칸과 같은 테두리 굵기(Box22, 1280×720 기준).
        const float BoxFramePpu = 14f, ThumbFramePpu = 20f;
        // 편성 창 판 단추와 같은 그림 배율(FW.PlateButton: 판 3, 테두리 9).
        const float PlateSpritePpu = 3f, PlateFramePpu = 9f;

        static readonly Color ShadeColor = new Color(0f, 0f, 0f, 0.55f);
        static readonly Color FallbackPlate = new Color32(0x10, 0x16, 0x1A, 0xF2);
        static readonly Color BoxFill = new Color32(0x08, 0x0B, 0x0D, 0xC8);
        static readonly Color ThumbFill = new Color32(0x00, 0x13, 0x35, 0xFF);
        static readonly Color PlateFrame = new Color32(0x9A, 0x74, 0x40, 0xB0);
        static readonly Color WarningText = new Color(1f, 0.55f, 0.5f);
        static readonly Color DarkText = new Color32(0x10, 0x16, 0x1A, 0xFF);

        static Color Accent(HudStyle style) => style != null ? style.WindowAccent : PerkWindowView.FallbackAccent;
        static TMP_FontAsset Font(HudStyle style) => style != null ? style.WindowFont : null;

        public static void Build(GamePerkWindow owner, PerkWindowView view, HudStyle style)
        {
            var root = new GameObject("PerkWindowCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(owner.transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            view.panel = new GameObject("PerkWindow", typeof(RectTransform), typeof(Image));
            view.panel.transform.SetParent(root.transform, false);
            Stretch((RectTransform)view.panel.transform, Vector2.zero, Vector2.zero);
            view.panel.GetComponent<Image>().color = ShadeColor;

            RectTransform plate = Node(view.panel.transform, "Plate");
            Place(plate, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PanelWidth, PanelHeight), new Vector2(0.5f, 0.5f));
            GoldPlate(plate, style);

            // 제목 줄: 왼쪽 '특성', 오른쪽 포인트(편성 창처럼 제목 아래 선은 없다).
            TMP_Text title = Label(plate, "Title", "특성", 26f, FontStyles.Normal, style);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(Pad, -TitleTop), new Vector2(140f, TitleHeight), new Vector2(0f, 1f));
            title.color = Accent(style);
            view.pointsLabel = Label(plate, "Points", string.Empty, 16f, FontStyles.Normal, style);
            view.pointsLabel.alignment = TextAlignmentOptions.MidlineRight;
            Place(view.pointsLabel.rectTransform, new Vector2(1f, 1f), new Vector2(-Pad, -TitleTop), new Vector2(420f, TitleHeight), new Vector2(1f, 1f));

            // 왼쪽 트리 칸: 편성 창 부대 목록처럼 44 높이 줄.
            RectTransform treeBox = Column(plate, "Trees", Pad, TreeWidth);
            Box(treeBox, "특성 트리", style, out _, out _);
            for (int i = 0; i < MaxTrees; i++)
            {
                int index = i;
                view.treeRows.Add(MakeTreeRow(treeBox, "Tree_" + (i + 1), i, style, () => owner.SelectTree(index)));
            }

            // 가운데 타일 칸: 남는 폭과 높이를 3×3으로 나눈다.
            float gridLeft = Pad + TreeWidth + ColumnGap;
            float gridWidth = PanelWidth - 2f * Pad - TreeWidth - DetailWidth - 2f * ColumnGap;
            float gridHeight = PanelHeight - ColumnsTop - ColumnsBottom;
            RectTransform gridBox = Column(plate, "Tiles", gridLeft, gridWidth);
            Box(gridBox, string.Empty, style, out view.gridTitle, out view.gridCount);
            view.tileGrid = Node(gridBox, "Grid");
            Stretch(view.tileGrid, new Vector2(ListInset, ListInset), new Vector2(-ListInset, -ListTop));
            var grid = view.tileGrid.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = TileColumns;
            float innerWidth = gridWidth - 2f * ListInset, innerHeight = gridHeight - ListTop - ListInset;
            grid.cellSize = new Vector2(Mathf.Floor((innerWidth - TileGap * (TileColumns - 1)) / TileColumns),
                Mathf.Floor((innerHeight - TileGap * (TileRows - 1)) / TileRows));
            grid.spacing = new Vector2(TileGap, TileGap);
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperLeft;

            // 오른쪽 상세 칸: 머리글 '상세', 큰 썸네일, 이름, 효과, 선, 선행.
            RectTransform detail = Column(plate, "Detail", PanelWidth - Pad - DetailWidth, DetailWidth);
            Box(detail, "상세", style, out _, out _);
            RectTransform body = Node(detail, "Body");
            Stretch(body, new Vector2(12f, ListInset), new Vector2(-12f, -ListTop - 2f));
            var bodyLayout = body.gameObject.AddComponent<VerticalLayoutGroup>();
            bodyLayout.spacing = 6f;
            bodyLayout.childControlWidth = true; bodyLayout.childControlHeight = true;
            bodyLayout.childForceExpandWidth = true; bodyLayout.childForceExpandHeight = false;
            RectTransform thumbRow = Node(body, "ThumbRow");
            thumbRow.gameObject.AddComponent<LayoutElement>().preferredHeight = DetailThumb + 6f;
            RectTransform thumb = Node(thumbRow, "Thumbnail");
            Place(thumb, new Vector2(0f, 1f), Vector2.zero, new Vector2(DetailThumb, DetailThumb), new Vector2(0f, 1f));
            view.detailThumbFrame = Thumbnail(thumb, style);
            view.detailTitle = LayoutLabel(body, "DetailTitle", 19f, 28f, FontStyles.Normal, style);
            view.detailTitle.overflowMode = TextOverflowModes.Ellipsis;
            view.detailLabel = LayoutLabel(body, "DetailBody", 15f, 66f, FontStyles.Normal, style);
            view.detailLabel.alignment = TextAlignmentOptions.TopLeft;
            view.detailLabel.textWrappingMode = TextWrappingModes.Normal;
            RectTransform line = Node(body, "Divider");
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = 8f;
            DividerLine(line, 0.3f, style);
            view.detailInfo = LayoutLabel(body, "DetailInfo", 14f, 48f, FontStyles.Normal, style);
            view.detailInfo.alignment = TextAlignmentOptions.TopLeft;
            view.detailInfo.textWrappingMode = TextWrappingModes.Normal;
            view.detailInfo.richText = true;

            // 맨 아래 줄(획득은 못 얻을 때도 눌려 알림에 이유를 띄운다): 왼쪽 알림, 오른쪽 '획득'·'닫기' 판 단추(K로도 닫힌다).
            RectTransform close = PlateButton(plate, "Button_Close", "닫기", style, owner.Close, out _, out _);
            Place(close, new Vector2(1f, 0f), new Vector2(-Pad, Pad), new Vector2(ButtonWidth, ButtonHeight), new Vector2(1f, 0f));
            RectTransform acquire = PlateButton(plate, "Button_Acquire", "획득", style, () => owner.Acquire(), out view.acquireFill, out view.acquireLabel);
            Place(acquire, new Vector2(1f, 0f), new Vector2(-Pad - ButtonWidth - ButtonGap, Pad), new Vector2(ButtonWidth, ButtonHeight), new Vector2(1f, 0f));
            view.acquireButton = acquire.GetComponent<Button>();
            view.statusLabel = Label(plate, "Status", string.Empty, 14f, FontStyles.Normal, style);
            view.statusLabel.color = WarningText;
            view.statusLabel.textWrappingMode = TextWrappingModes.Normal;
            view.statusLabel.overflowMode = TextOverflowModes.Ellipsis;
            float statusWidth = PanelWidth - 2f * Pad - 2f * ButtonWidth - 2f * ButtonGap;
            Place(view.statusLabel.rectTransform, new Vector2(0f, 0f), new Vector2(Pad, Pad), new Vector2(statusWidth, ButtonHeight), new Vector2(0f, 0f));
            view.panel.SetActive(false);

            view.rewardButton = MakeSolidButton(root.transform, "Button_OpenPerks", $"특성 ({owner.KeyText})", 44f, style, () => owner.Open(), out _).gameObject;
            var rect = (RectTransform)view.rewardButton.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-24f, 24f);
            rect.sizeDelta = new Vector2(180f, 44f);
            view.rewardButton.SetActive(false);
        }

        public static void BuildTiles(GamePerkWindow owner, PerkWindowView view, PerkTreeCatalog trees, int treeIndex, HudStyle style)
        {
            foreach (PerkWindowView.Tile tile in view.tiles) if (tile.button != null) Object.Destroy(tile.button.gameObject);
            view.tiles.Clear();
            PerkTreeDefinition tree = treeIndex < trees.Trees.Count ? trees.Trees[treeIndex] : null;
            if (tree == null) return;
            // 트리 하나에 퍽이 아홉 개여도 3열 × 3줄로 칸 안에 들어간다.
            foreach (PerkDefinition perk in tree.Perks)
            {
                if (perk == null) continue;
                PerkDefinition target = perk;
                PerkWindowView.Tile tile = MakeTile(view.tileGrid, "Tile_" + perk.Id, style, () => owner.Select(target));
                tile.perk = perk;
                view.tiles.Add(tile);
            }
        }

        static RectTransform Column(RectTransform plate, string name, float left, float width)
        {
            RectTransform rect = Node(plate, name);
            rect.anchorMin = new Vector2(0f, 0f); rect.anchorMax = new Vector2(0f, 1f); rect.pivot = new Vector2(0f, 0.5f);
            rect.offsetMin = new Vector2(left, ColumnsBottom); rect.offsetMax = new Vector2(left + width, -ColumnsTop);
            return rect;
        }

        static void GoldPlate(RectTransform parent, HudStyle style)
        {
            Image floor = Node(parent, "Floor").gameObject.AddComponent<Image>();
            Stretch(floor.rectTransform, new Vector2(3f, 3f), new Vector2(-3f, -3f));
            Color baseColor = style != null ? style.WindowPlate : FallbackPlate;
            floor.color = new Color(baseColor.r, baseColor.g, baseColor.b, 1f);
            floor.raycastTarget = true;
            Image plate = Node(parent, "SPR_Background").gameObject.AddComponent<Image>();
            Stretch(plate.rectTransform, Vector2.zero, Vector2.zero);
            plate.color = baseColor;
            Skin(plate, style != null ? style.WindowPlateSprite : null, style != null ? style.WindowPlatePixelsPerUnit : 1f);
            if (style == null || style.WindowFrameSprite == null)
            {
                SetFallbackEdge(plate.gameObject, Accent(style), 2f);
                return;
            }
            Image frame = Node(parent, "SPR_Frame").gameObject.AddComponent<Image>();
            Stretch(frame.rectTransform, new Vector2(-2f, -2f), new Vector2(2f, 2f));
            frame.color = style.WindowFrame;
            Skin(frame, style.WindowFrameSprite, style.WindowFramePixelsPerUnit);
        }

        static void Box(RectTransform box, string caption, HudStyle style, out TMP_Text title, out TMP_Text count)
        {
            Image fill = Node(box, "SPR_Background").gameObject.AddComponent<Image>();
            Stretch(fill.rectTransform, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            fill.color = BoxFill; fill.raycastTarget = false;
            Image frame = MakeFrame(box, BoxFramePpu, style);
            PerkWindowView.SetFrame(frame, PerkWindowView.ThinFrame);
            title = Label(box, "Title", caption, 17f, FontStyles.Normal, style);
            title.color = Accent(style);
            Header(title.rectTransform);
            count = Label(box, "Count", string.Empty, 15f, FontStyles.Normal, style);
            count.alignment = TextAlignmentOptions.MidlineRight;
            Header(count.rectTransform);
        }

        static void Header(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = new Vector2(1f, 1f); rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(10f, -HeaderTop - HeaderHeight); rect.offsetMax = new Vector2(-10f, -HeaderTop);
        }

        static Image MakeFrame(Transform parent, float pixelsPerUnit, HudStyle style)
        {
            Image frame = Node(parent, "SPR_Frame").gameObject.AddComponent<Image>();
            Stretch(frame.rectTransform, Vector2.zero, Vector2.zero);
            frame.raycastTarget = false;
            Sprite sprite = style != null ? style.WindowFrameSprite : null;
            if (sprite != null)
            {
                Skin(frame, sprite, pixelsPerUnit);
                return frame;
            }
            frame.color = new Color(0f, 0f, 0f, 0f);
            SetFallbackEdge(frame.gameObject, PerkWindowView.ThinFrame, 1f);
            return frame;
        }

        static void SetFallbackEdge(GameObject go, Color color, float width)
        {
            var outline = go.GetComponent<Outline>();
            if (outline == null) outline = go.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(width, -width);
        }

        static void Skin(Image image, Sprite sprite, float pixelsPerUnit)
        {
            image.raycastTarget = false;
            if (sprite == null) return;
            image.sprite = sprite;
            image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = pixelsPerUnit;
        }

        static void DividerLine(RectTransform holder, float alpha, HudStyle style)
        {
            Color accent = Accent(style);
            Image line = Node(holder, "Line").gameObject.AddComponent<Image>();
            line.raycastTarget = false;
            line.color = new Color(accent.r, accent.g, accent.b, alpha);
            RectTransform rect = line.rectTransform;
            rect.anchorMin = new Vector2(0f, 0.5f); rect.anchorMax = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(0f, 1.5f);
        }

        static Image Thumbnail(RectTransform thumb, HudStyle style)
        {
            Image fill = Node(thumb, "SPR_Background").gameObject.AddComponent<Image>();
            Stretch(fill.rectTransform, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            fill.color = ThumbFill; fill.raycastTarget = false;
            Image frame = MakeFrame(thumb, ThumbFramePpu, style);
            PerkWindowView.SetFrame(frame, PerkWindowView.ThinFrame);
            return frame;
        }

        static GameObject RowButton(Transform parent, string name, HudStyle style, UnityAction onClick, out Button button, out Image fill, out Image selection)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var hit = go.GetComponent<Image>(); hit.color = new Color(1f, 1f, 1f, 0f);
            button = go.GetComponent<Button>();
            button.onClick.AddListener(onClick);
            fill = Node(go.transform, "SPR_Background").gameObject.AddComponent<Image>();
            Stretch(fill.rectTransform, Vector2.zero, Vector2.zero);
            fill.raycastTarget = false; fill.color = PerkWindowView.RowFill;
            HoverOverlay(go.transform, button);
            selection = MakeFrame(go.transform, BoxFramePpu, style);
            selection.name = "Selection";
            PerkWindowView.SetFrame(selection, Color.clear);
            return go;
        }

        static PerkWindowView.TreeRow MakeTreeRow(RectTransform box, string name, int index, HudStyle style, UnityAction onClick)
        {
            GameObject go = RowButton(box, name, style, onClick, out Button button, out Image fill, out Image selection);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = new Vector2(1f, 1f); rect.pivot = new Vector2(0.5f, 1f);
            float top = ListTop + index * (RowHeight + 6f);
            rect.offsetMin = new Vector2(ListInset, -top - RowHeight); rect.offsetMax = new Vector2(-ListInset, -top);
            TMP_Text label = Label(go.transform, "Name", string.Empty, 16f, FontStyles.Normal, style);
            Stretch(label.rectTransform, new Vector2(12f, 0f), new Vector2(-44f, 0f));
            label.overflowMode = TextOverflowModes.Ellipsis;
            TMP_Text count = Label(go.transform, "Count", string.Empty, 14f, FontStyles.Normal, style);
            count.alignment = TextAlignmentOptions.MidlineRight;
            Stretch(count.rectTransform, new Vector2(12f, 0f), new Vector2(-10f, 0f));
            return new PerkWindowView.TreeRow { button = button, fill = fill, frame = selection, name = label, count = count };
        }

        static PerkWindowView.Tile MakeTile(Transform parent, string name, HudStyle style, UnityAction onClick)
        {
            GameObject go = RowButton(parent, name, style, onClick, out Button button, out Image fill, out Image selection);
            var group = go.AddComponent<CanvasGroup>();
            RectTransform thumb = Node(go.transform, "Thumbnail");
            Place(thumb, new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(TileThumb, TileThumb), new Vector2(0.5f, 0.5f));
            Image thumbFrame = Thumbnail(thumb, style);
            TMP_Text title = Label(go.transform, "Name", string.Empty, 15f, FontStyles.Normal, style);
            title.alignment = TextAlignmentOptions.Center;
            title.overflowMode = TextOverflowModes.Ellipsis;
            RectTransform titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0f); titleRect.anchorMax = new Vector2(1f, 0f); titleRect.pivot = new Vector2(0.5f, 0f);
            titleRect.offsetMin = new Vector2(6f, 8f); titleRect.offsetMax = new Vector2(-6f, 30f);
            GameObject tag = Tag(go.transform, "획득", style);
            return new PerkWindowView.Tile { button = button, group = group, fill = fill, selection = selection, thumbFrame = thumbFrame, name = title, tag = tag };
        }

        static GameObject Tag(Transform parent, string text, HudStyle style)
        {
            Image fill = Node(parent, "Tag").gameObject.AddComponent<Image>();
            fill.raycastTarget = false; fill.color = Accent(style);
            Place(fill.rectTransform, new Vector2(1f, 1f), new Vector2(-6f, -6f), new Vector2(40f, 20f), new Vector2(1f, 1f));
            TMP_Text label = Label(fill.transform, "Text", text, 12f, FontStyles.Normal, style);
            label.color = DarkText; label.alignment = TextAlignmentOptions.Center;
            Stretch(label.rectTransform, Vector2.zero, Vector2.zero);
            fill.gameObject.SetActive(false);
            return fill.gameObject;
        }

        static void HoverOverlay(Transform parent, Button button)
        {
            Image hover = Node(parent, "Hover").gameObject.AddComponent<Image>();
            Stretch(hover.rectTransform, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            hover.raycastTarget = false;
            hover.color = new Color(1f, 1f, 1f, 0.06f);
            button.targetGraphic = hover;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0f);
            colors.selectedColor = new Color(1f, 1f, 1f, 0f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(1f, 1f, 1f, 0.6f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
        }

        static RectTransform PlateButton(Transform parent, string name, string text, HudStyle style, UnityAction onClick, out Image fill, out TMP_Text label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var hit = go.GetComponent<Image>(); hit.color = new Color(1f, 1f, 1f, 0f);
            var button = go.GetComponent<Button>();
            button.onClick.AddListener(onClick);
            fill = Node(go.transform, "SPR_Background").gameObject.AddComponent<Image>();
            Stretch(fill.rectTransform, new Vector2(3f, 3f), new Vector2(-3f, -3f));
            fill.color = PerkWindowView.PlateFill;
            Skin(fill, style != null ? style.WindowButtonPlateSprite : null, PlateSpritePpu);
            button.targetGraphic = fill;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = colors.normalColor;
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            Sprite frameSprite = style != null ? style.WindowButtonFrameSprite : null;
            Image frame;
            if (frameSprite != null)
            {
                frame = Node(go.transform, "SPR_Frame").gameObject.AddComponent<Image>();
                Stretch(frame.rectTransform, Vector2.zero, Vector2.zero);
                Skin(frame, frameSprite, PlateFramePpu);
            }
            else frame = MakeFrame(go.transform, BoxFramePpu, style);
            PerkWindowView.SetFrame(frame, PlateFrame);
            label = Label(go.transform, "Label", text, 17f, FontStyles.Normal, style);
            label.alignment = TextAlignmentOptions.Center;
            Stretch(label.rectTransform, Vector2.zero, Vector2.zero);
            return (RectTransform)go.transform;
        }

        static Button MakeSolidButton(Transform parent, string name, string text, float height, HudStyle style, UnityAction onClick, out Image fill)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = height;
            fill = go.GetComponent<Image>(); fill.color = Accent(style);
            var button = go.GetComponent<Button>(); button.targetGraphic = fill;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            button.colors = colors;
            button.onClick.AddListener(onClick);
            TMP_Text label = Label(go.transform, "Label", text, 19f, FontStyles.Normal, style);
            label.color = DarkText; label.alignment = TextAlignmentOptions.Center;
            Stretch(label.rectTransform, Vector2.zero, Vector2.zero);
            return button;
        }

        static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = min; rect.offsetMax = max;
        }

        static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size, Vector2 pivot)
        {
            rect.anchorMin = rect.anchorMax = anchor; rect.pivot = pivot;
            rect.anchoredPosition = position; rect.sizeDelta = size;
        }

        static TMP_Text Label(Transform parent, string name, string text, float size, FontStyles fontStyle, HudStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = Font(style);
            if (font != null) label.font = font;
            label.text = text; label.fontSize = size; label.fontStyle = fontStyle;
            label.color = PerkWindowView.NameText; label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            return label;
        }

        static TMP_Text LayoutLabel(Transform parent, string name, float size, float height, FontStyles fontStyle, HudStyle style)
        {
            TMP_Text label = Label(parent, name, string.Empty, size, fontStyle, style);
            label.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return label;
        }
    }
}
