using ProjectNeo.Flow;
using TMPro;
using UnityEngine;

namespace ProjectNeo.UI
{
    /// <summary>
    /// 화살 수 HUD(COMBAT-20, 사용자 2026-12-01: 체력 위). 활을 들었을 때 화살 수를, 보급 지점 곁에서는 보급 안내를 보여 준다.
    /// 씬 파일을 바꾸지 않게 실행 중에 붙이고 화면은 코드로 만든다.
    /// </summary>
    public sealed class PlayerArrowHud : MonoBehaviour
    {
        // 플레이어 체력 초상화(높이 76, 아래 10.9) 바로 위.
        static readonly Vector2 At = new Vector2(12f, 98f);
        static readonly Vector2 Size = new Vector2(176f, 30f);
        PlayerBow bow;
        GameObject panel;
        TMP_Text label;

        public bool Visible => panel != null && panel.activeSelf;
        public string Text => label != null ? label.text : string.Empty;

        public void Configure(PlayerBow source)
        {
            bow = source;
            if (panel == null) Build();
        }

        void LateUpdate()
        {
            bool refill = bow.NearSupply && !bow.Quiver.IsFull;
            bool show = bow.BattleActive && (bow.BowInHand || refill);
            if (panel.activeSelf != show) panel.SetActive(show);
            if (!show) return;
            string text = Describe(bow.Quiver.Count, bow.Quiver.Capacity, refill, bow.InteractKey, bow.ResupplyProgress);
            if (label.text != text) label.text = text;
        }

        public static string Describe(int count, int capacity, bool refill, string key, float progress)
        {
            string text = $"화살 {count}/{capacity}";
            if (!refill) return text;
            return text + (progress > 0f ? $" · 보급 {Mathf.FloorToInt(progress * 100f)}%" : $" · {key} 길게");
        }

        void Build()
        {
            HudStyle style = HudPlate.FindStyle(gameObject.scene);
            RectTransform root = HudPlate.OverlayCanvas(transform, "ArrowCanvas", 25);
            RectTransform rect = HudPlate.Node(root, "Arrows");
            HudPlate.Place(rect, Vector2.zero, At, Size, Vector2.zero);
            HudPlate.Plate(rect, style, HudPlate.PlateColor, 20f);
            label = HudPlate.Label(rect, "Label", style, 16f, HudPlate.Cream, TextAlignmentOptions.Center);
            HudPlate.Stretch(label.rectTransform, Vector2.zero, Vector2.zero);
            panel = rect.gameObject;
            panel.SetActive(false);
        }
    }
}
