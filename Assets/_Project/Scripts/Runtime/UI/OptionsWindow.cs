using System;
using System.Collections.Generic;
using ProjectNeo.Controls;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace ProjectNeo.UI
{
    /// <summary>
    /// 옵션 창(UI-11 A안): 금테 판 하나에 탭과 두 열 키 목록. 키 칸을 누르고 새 키를 누르면 바로 바뀌어 저장된다.
    /// 같은 상황에서 겹치면 서로 바꿀지 묻는다. Esc는 입력 대기를 취소하거나 창을 닫는다.
    /// 타이틀과 Esc 메뉴가 같이 쓰며 씬을 고치지 않도록 화면을 실행 중에 코드로 만든다.
    /// </summary>
    // PreparationInteraction(100)과 GamePauseMenu(110)보다 늦게 돌아, 이 창을 닫은 Esc로 뒤의 창까지 닫히지 않게 한다.
    [DefaultExecutionOrder(120)]
    public sealed class OptionsWindow : MonoBehaviour
    {
        const float Width = 800f, Height = 560f, Inner = 36f, RowHeight = 37f, ColumnGap = 28f;
        static readonly Color Cap = new Color32(0xE9, 0xE1, 0xCF, 0xFF);
        static readonly Color Ink = new Color32(0x1B, 0x21, 0x26, 0xFF);
        // 다른 창의 판 단추(편성·특성)와 같은 색.
        static readonly Color PlateFill = new Color32(0x24, 0x4A, 0x66, 0xFF);
        static readonly Color PlateFrame = new Color32(0x9A, 0x74, 0x40, 0xB0);
        static readonly Color Muted = new Color32(0xA9, 0xB8, 0xC2, 0xFF);
        static readonly string[] TabNames = { "이동", "준비", "건설", "전투", "부대" };

        readonly Dictionary<KeyActionId, OptionsKeyRow> rows = new Dictionary<KeyActionId, OptionsKeyRow>();
        readonly List<TMP_Text> tabLabels = new List<TMP_Text>();
        readonly List<GameObject> tabLines = new List<GameObject>();
        HudStyle style;
        GameObject root, confirmBar, normalBar, blocker;
        RectTransform list;
        TMP_Text status;
        Action onConfirm, onClosed;
        int captureFrame;
        bool releasing;

        public bool IsOpen => root != null && root.activeSelf;
        /// <summary>새 키를 기다리는 동작. 없으면 null.</summary>
        public KeyActionId? Capturing { get; private set; }
        public bool IsConfirming => onConfirm != null;
        public KeyTab Tab { get; private set; }
        public string StatusText => status != null ? status.text : string.Empty;
        public OptionsKeyRow Row(KeyActionId id) => rows.TryGetValue(id, out OptionsKeyRow row) ? row : null;

        /// <summary>parent 아래에 닫힌 옵션 창을 만든다. 모양 값이 없으면 단색 판으로 그린다.</summary>
        public static OptionsWindow Create(GameObject parent, HudStyle hudStyle)
        {
            var window = parent.AddComponent<OptionsWindow>();
            window.style = hudStyle;
            window.Build();
            return window;
        }

        public void Open(Action closed = null)
        {
            if (IsOpen || root == null) return;
            onClosed = closed;
            root.SetActive(true);
            GamePause.OptionsOpen = true;
            Show(Tab);
        }

        public void Close()
        {
            if (!IsOpen) return;
            CancelInput();
            root.SetActive(false);
            GamePause.OptionsOpen = false;
            Action closed = onClosed;
            onClosed = null;
            closed?.Invoke();
        }

        public void Show(KeyTab tab)
        {
            CancelInput();
            Tab = tab;
            for (int i = 0; i < tabLabels.Count; i++)
            {
                tabLabels[i].color = i == (int)tab ? HudPlate.Gold : Muted;
                tabLines[i].SetActive(i == (int)tab);
            }
            foreach (OptionsKeyRow row in rows.Values) row.Root.SetActive(false);
            var shown = new List<KeyActionDefinition>();
            foreach (KeyActionDefinition definition in KeyActionCatalog.All)
                if (definition.Tab == tab) shown.Add(definition);
            int perColumn = (shown.Count + 1) / 2;
            float columnWidth = (Width - Inner * 2f - ColumnGap) * 0.5f;
            for (int i = 0; i < shown.Count; i++)
            {
                OptionsKeyRow row = rows[shown[i].Id];
                row.Root.SetActive(true);
                HudPlate.Place((RectTransform)row.Root.transform, new Vector2(0f, 1f),
                    new Vector2(i / perColumn * (columnWidth + ColumnGap), -(i % perColumn) * RowHeight),
                    new Vector2(columnWidth, RowHeight), new Vector2(0f, 1f));
            }
            Refresh();
        }

        /// <summary>이 동작의 새 키를 기다린다.</summary>
        public void BeginCapture(KeyActionId id)
        {
            CancelInput();
            Capturing = id;
            captureFrame = Time.frameCount;
            blocker.SetActive(true);
            // 스페이스나 엔터가 방금 누른 단추를 다시 누르지 않게 한다.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            status.text = $"'{KeyActionCatalog.Get(id).Name}'에 쓸 키를 누르세요. Esc를 누르면 취소합니다.";
            Refresh();
        }

        /// <summary>기다리던 동작에 이 키를 넣는다. 겹치면 서로 바꿀지 묻는다.</summary>
        public void Submit(string path)
        {
            if (!Capturing.HasValue) return;
            KeyActionId id = Capturing.Value;
            EndCapture();
            Request(id, path);
        }

        /// <summary>한 줄을 기본 키로 되돌린다. 그 키를 다른 동작이 쓰고 있으면 서로 바꿀지 묻는다.</summary>
        public void ResetRow(KeyActionId id)
        {
            CancelInput();
            Request(id, KeyActionCatalog.Get(id).DefaultPath);
        }

        /// <summary>모든 키를 기본값으로 되돌릴지 묻는다.</summary>
        public void RequestResetAll()
        {
            CancelInput();
            Ask("모든 키를 기본값으로 되돌릴까요?", () =>
            {
                KeyBindings.ResetAll();
                Done("모든 키를 기본값으로 되돌렸습니다.");
            });
        }

        public void Confirm()
        {
            Action action = onConfirm;
            HideConfirm();
            action?.Invoke();
            Refresh();
        }

        public void CancelConfirm()
        {
            HideConfirm();
            status.text = string.Empty;
            Refresh();
        }

        void Request(KeyActionId id, string path)
        {
            KeyActionDefinition definition = KeyActionCatalog.Get(id);
            string key = KeyBindings.NameOf(path);
            switch (KeyBindings.Current.Check(id, path))
            {
                case KeyBindCheck.Ok:
                    KeyBindings.Bind(id, path, false);
                    Done($"'{definition.Name}' 키를 {key}(으)로 바꿨습니다.");
                    break;
                case KeyBindCheck.NeedsSwap:
                    Ask($"{key} 키는 '{Names(id, path)}'에서 쓰고 있습니다. 서로 바꿀까요?", () =>
                    {
                        KeyBindings.Bind(id, path, true);
                        Done($"'{definition.Name}' 키를 {key}(으)로 바꿨습니다.");
                    });
                    break;
                case KeyBindCheck.MouseNotAllowed:
                    status.text = "이 동작에는 마우스 버튼을 쓸 수 없습니다.";
                    break;
                case KeyBindCheck.SwapBlocked:
                    status.text = $"{key} 키는 '{Names(id, path)}'에서 쓰고 있고, 서로 바꾸면 다른 키와 또 겹칩니다.";
                    break;
                default:
                    status.text = "이 키는 쓸 수 없습니다.";
                    break;
            }
            Refresh();
        }

        static string Names(KeyActionId id, string path)
        {
            var names = new List<string>();
            foreach (KeyActionDefinition other in KeyBindings.Current.Conflicts(id, path)) names.Add(other.Name);
            return string.Join(", ", names);
        }

        void Done(string message) =>
            status.text = KeyBindings.Store.LastError.Length == 0 ? message : "키는 바꿨지만 저장하지 못했습니다.";

        void Ask(string message, Action confirmed)
        {
            onConfirm = confirmed;
            status.text = message;
            normalBar.SetActive(false);
            confirmBar.SetActive(true);
        }

        void HideConfirm()
        {
            onConfirm = null;
            confirmBar.SetActive(false);
            normalBar.SetActive(true);
        }

        void EndCapture()
        {
            Capturing = null;
            // 마우스 버튼을 넣었을 때 그 클릭이 아래 단추를 누르지 않게, 뗄 때까지 막아 둔다.
            releasing = true;
        }

        void CancelInput()
        {
            if (Capturing.HasValue) EndCapture();
            HideConfirm();
            if (status != null) status.text = string.Empty;
        }

        void Refresh()
        {
            foreach (KeyValuePair<KeyActionId, OptionsKeyRow> pair in rows)
            {
                bool waiting = Capturing == pair.Key;
                pair.Value.Key.text = waiting ? "키 입력…" : KeyBindings.Text(pair.Key);
                pair.Value.Cap.color = waiting ? HudPlate.Gold : Cap;
                pair.Value.Reset.SetActive(!waiting && KeyBindings.Current.IsCustom(pair.Key));
            }
        }

        void Update()
        {
            if (!IsOpen) return;
            Keyboard keyboard = Keyboard.current;
            if (Capturing.HasValue)
            {
                if (Time.frameCount == captureFrame) return;
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) { CancelInput(); Refresh(); return; }
                string path = PressedPath(keyboard, Mouse.current);
                if (path != null) Submit(path);
                return;
            }
            if (releasing)
            {
                if (MouseHeld(Mouse.current)) return;
                releasing = false;
                return;
            }
            if (blocker.activeSelf) blocker.SetActive(false);
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            if (IsConfirming) CancelConfirm();
            else Close();
        }

        static string PressedPath(Keyboard keyboard, Mouse mouse)
        {
            if (keyboard != null)
                foreach (KeyControl key in keyboard.allKeys)
                    if (key != null && key.wasPressedThisFrame) return "<Keyboard>/" + key.name;
            if (mouse == null) return null;
            foreach (ButtonControl button in Buttons(mouse))
                if (button != null && button.wasPressedThisFrame) return "<Mouse>/" + button.name;
            return null;
        }

        static bool MouseHeld(Mouse mouse)
        {
            if (mouse == null) return false;
            foreach (ButtonControl button in Buttons(mouse))
                if (button != null && button.isPressed) return true;
            return false;
        }

        static ButtonControl[] Buttons(Mouse mouse) =>
            new[] { mouse.leftButton, mouse.rightButton, mouse.middleButton, mouse.forwardButton, mouse.backButton };

        // 씬이 닫힐 때 다른 입력이 막힌 채 남지 않게 한다(내려가는 중에는 자식을 켜고 끌 수 없다).
        void OnEnable() { if (IsOpen) GamePause.OptionsOpen = true; }
        void OnDisable() { if (IsOpen) GamePause.OptionsOpen = false; }

        // 화면 전체를 어둡게 덮고 가운데에 금테 판: 제목과 탭, 금색 선, 두 열 목록, 안내 줄, 아래 단추.
        void Build()
        {
            RectTransform canvas = HudPlate.OverlayCanvas(transform, "OptionsCanvas", 80);
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            root = canvas.gameObject;
            Image shade = HudPlate.Box(canvas, "Shade", new Color(0f, 0f, 0f, 0.6f));
            HudPlate.Stretch(shade.rectTransform, Vector2.zero, Vector2.zero);
            shade.raycastTarget = true;

            RectTransform panel = HudPlate.Node(canvas, "Panel");
            HudPlate.Place(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width, Height), new Vector2(0.5f, 0.5f));
            Color plate = style != null ? style.WindowPlate : HudPlate.PlateColor;
            Image floor = HudPlate.Box(panel, "Floor", new Color(plate.r, plate.g, plate.b, 1f));
            HudPlate.Stretch(floor.rectTransform, new Vector2(3f, 3f), new Vector2(-3f, -3f));
            HudPlate.Plate(panel, style, plate, style != null ? style.WindowFramePixelsPerUnit : 10f);

            TMP_Text title = Text(panel, "Title", 24f, HudPlate.Gold, TextAlignmentOptions.MidlineLeft,
                new Vector2(Inner, -14f), new Vector2(160f, 36f));
            title.text = "옵션 · 조작";
            title.fontStyle = FontStyles.Bold;
            for (int i = 0; i < TabNames.Length; i++)
            {
                var tab = (KeyTab)i;
                RectTransform node = HudPlate.Node(panel, "Tab_" + tab);
                HudPlate.Place(node, new Vector2(0f, 1f), new Vector2(220f + i * 80f, -14f), new Vector2(76f, 36f), new Vector2(0f, 1f));
                Click(node, Color.clear, () => Show(tab));
                TMP_Text label = Text(node, "Label", 17f, Muted, TextAlignmentOptions.Midline, Vector2.zero, Vector2.zero);
                HudPlate.Stretch(label.rectTransform, Vector2.zero, Vector2.zero);
                label.text = TabNames[i];
                tabLabels.Add(label);
                Image line = HudPlate.Box(node, "Line", HudPlate.Gold);
                HudPlate.Place(line.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(56f, 2f), new Vector2(0.5f, 0f));
                tabLines.Add(line.gameObject);
            }
            HudPlate.Divider(panel, Inner, 62f, Width);

            list = HudPlate.Node(panel, "List");
            HudPlate.Place(list, new Vector2(0f, 1f), new Vector2(Inner, -78f), new Vector2(Width - Inner * 2f, RowHeight * 9f), new Vector2(0f, 1f));
            foreach (KeyActionDefinition definition in KeyActionCatalog.All) rows.Add(definition.Id, MakeRow(definition));

            status = Text(panel, "Status", 15f, Muted, TextAlignmentOptions.MidlineLeft,
                new Vector2(Inner, -(Height - 112f)), new Vector2(Width - Inner * 2f, 40f));
            status.textWrappingMode = TextWrappingModes.Normal;

            normalBar = Bar(panel, "Buttons", "기본값으로", RequestResetAll, "닫기", Close);
            confirmBar = Bar(panel, "Confirm", "확인", Confirm, "취소", CancelConfirm);

            Image cover = HudPlate.Box(canvas, "CaptureBlocker", Color.clear);
            HudPlate.Stretch(cover.rectTransform, Vector2.zero, Vector2.zero);
            cover.raycastTarget = true;
            blocker = cover.gameObject;
            blocker.SetActive(false);
            confirmBar.SetActive(false);
            root.SetActive(false);
        }

        OptionsKeyRow MakeRow(KeyActionDefinition definition)
        {
            KeyActionId id = definition.Id;
            RectTransform node = HudPlate.Node(list, "Row_" + id);
            Image line = HudPlate.Box(node, "Line", new Color(1f, 1f, 1f, 0.08f));
            HudPlate.Stretch(line.rectTransform, Vector2.zero, Vector2.zero);
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.sizeDelta = new Vector2(0f, 1f);
            TMP_Text name = Text(node, "Name", 16f, HudPlate.Cream, TextAlignmentOptions.MidlineLeft, new Vector2(4f, 0f), new Vector2(176f, RowHeight));
            name.text = definition.Name;

            RectTransform reset = HudPlate.Node(node, "Button_Reset");
            HudPlate.Place(reset, new Vector2(1f, 0.5f), new Vector2(-122f, 0f), new Vector2(52f, 26f), new Vector2(1f, 0.5f));
            Click(reset, Color.clear, () => ResetRow(id));
            TMP_Text resetText = Text(reset, "Label", 13f, Muted, TextAlignmentOptions.Midline, Vector2.zero, Vector2.zero);
            HudPlate.Stretch(resetText.rectTransform, Vector2.zero, Vector2.zero);
            resetText.text = "되돌리기";

            RectTransform cap = HudPlate.Node(node, "Button_Key");
            HudPlate.Place(cap, new Vector2(1f, 0.5f), new Vector2(-4f, 0f), new Vector2(112f, 27f), new Vector2(1f, 0.5f));
            Image image = Click(cap, Cap, () => BeginCapture(id));
            TMP_Text key = Text(cap, "Label", 15f, Ink, TextAlignmentOptions.Midline, Vector2.zero, Vector2.zero);
            HudPlate.Stretch(key.rectTransform, new Vector2(4f, 0f), new Vector2(-4f, 0f));
            key.fontStyle = FontStyles.Bold;
            key.enableAutoSizing = true; key.fontSizeMin = 10f; key.fontSizeMax = 15f;
            return new OptionsKeyRow(node.gameObject, key, image, reset.gameObject);
        }

        GameObject Bar(RectTransform panel, string name, string left, UnityEngine.Events.UnityAction onLeft,
            string right, UnityEngine.Events.UnityAction onRight)
        {
            RectTransform bar = HudPlate.Node(panel, name);
            HudPlate.Place(bar, new Vector2(1f, 0f), new Vector2(-Inner, 22f), new Vector2(264f, 38f), new Vector2(1f, 0f));
            PlateButton(bar, "Button_Left", left, 0f, onLeft);
            PlateButton(bar, "Button_Right", right, 136f, onRight);
            return bar.gameObject;
        }

        void PlateButton(RectTransform parent, string name, string text, float x, UnityEngine.Events.UnityAction action)
        {
            RectTransform node = HudPlate.Node(parent, name);
            HudPlate.Place(node, new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(128f, 38f), new Vector2(0f, 0.5f));
            Image image = Click(node, PlateFill, action);
            if (style != null && style.WindowButtonPlateSprite != null) Sliced(image, style.WindowButtonPlateSprite);
            Sprite frameSprite = style == null ? null : style.WindowButtonFrameSprite != null ? style.WindowButtonFrameSprite : style.WindowFrameSprite;
            if (frameSprite != null)
            {
                Image frame = HudPlate.Box(node, "SPR_Frame", PlateFrame);
                HudPlate.Stretch(frame.rectTransform, Vector2.zero, Vector2.zero);
                Sliced(frame, frameSprite);
                frame.pixelsPerUnitMultiplier = style.WindowFramePixelsPerUnit;
            }
            TMP_Text label = Text(node, "Label", 16f, HudPlate.Cream, TextAlignmentOptions.Midline, Vector2.zero, Vector2.zero);
            HudPlate.Stretch(label.rectTransform, Vector2.zero, Vector2.zero);
            label.text = text;
        }

        static void Sliced(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        }

        static Image Click(RectTransform node, Color color, UnityEngine.Events.UnityAction action)
        {
            var image = node.gameObject.AddComponent<Image>();
            image.color = color;
            var button = node.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(action);
            return image;
        }

        TMP_Text Text(Transform parent, string name, float size, Color color, TextAlignmentOptions alignment, Vector2 position, Vector2 area)
        {
            TMP_Text label = HudPlate.Label(parent, name, style, size, color, alignment);
            HudPlate.Place(label.rectTransform, new Vector2(0f, 1f), position, area, new Vector2(0f, 1f));
            return label;
        }
    }
}
