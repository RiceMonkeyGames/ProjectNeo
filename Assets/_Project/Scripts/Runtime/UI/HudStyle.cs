using TMPro;
using UnityEngine;

namespace ProjectNeo.UI
{
    /// <summary>
    /// 준비 HUD(UI-06) 공용 모양 값: 색, 글자 크기, 판·테두리·게이지 스프라이트. 화면 구조와 따로 두어
    /// 이 에셋만 바꾸고 설정 메뉴를 다시 실행하면 모양이 바뀐다. 판은 색을 입힌 바탕(panelSprite) 위에
    /// 테두리(frameSprite)를 겹쳐 그리고, 게이지는 바탕 모양(gaugeSprite)으로 채움(gaugeFillSprite)을 잘라 그린다.
    /// 스프라이트가 비어 있으면 단색 판으로 그린다. PixelsPerUnit 값은 Image.pixelsPerUnitMultiplier로,
    /// 클수록 9-슬라이스 테두리가 얇게 보인다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectNeo/UI/HUD Style")]
    public sealed class HudStyle : ScriptableObject
    {
        [Header("Panels")]
        [SerializeField] Color panel = new Color(0.035f, 0.045f, 0.06f, 0.88f);
        [SerializeField] Color panelSelected = new Color(0.16f, 0.14f, 0.08f, 0.92f);
        [SerializeField] Sprite panelSprite;
        [SerializeField, Min(0.1f)] float panelPixelsPerUnit = 1f;
        [Header("Frames")]
        [SerializeField] Sprite frameSprite;
        [SerializeField] Color frame = Color.white;
        [SerializeField] Color frameSelected = Color.white;
        [SerializeField, Min(0.1f)] float framePixelsPerUnit = 1f;
        [Header("Text")]
        [SerializeField] Color text = Color.white;
        [SerializeField] Color heading = new Color(1f, 0.86f, 0.55f, 1f);
        [SerializeField] Color muted = new Color(0.72f, 0.74f, 0.78f, 1f);
        [SerializeField] Color warning = new Color(1f, 0.55f, 0.35f, 1f);
        [SerializeField, Min(8f)] float titleSize = 18f;
        [SerializeField, Min(8f)] float bodySize = 17f;
        [SerializeField, Min(8f)] float smallSize = 15f;
        [Header("Gauges")]
        [SerializeField] Color gaugeTrack = new Color(0.12f, 0.13f, 0.15f, 1f);
        [SerializeField] Sprite gaugeSprite;
        [SerializeField] Sprite gaugeFillSprite;
        [SerializeField, Min(0.1f)] float gaugePixelsPerUnit = 1f;
        [SerializeField] Color timeFill = new Color(0.92f, 0.74f, 0.32f, 1f);
        [SerializeField] Color headcountFill = new Color(0.45f, 0.68f, 0.9f, 1f);
        [SerializeField] Color moraleLow = new Color(0.85f, 0.25f, 0.2f, 1f);
        [SerializeField] Color moraleNormal = new Color(0.55f, 0.78f, 0.4f, 1f);
        [SerializeField] Color moraleHigh = new Color(0.98f, 0.82f, 0.35f, 1f);
        [Tooltip("UI-12 준비 화면 분대 패널 한 페이지의 카드 수. 더 많으면 [ ] 키로 넘긴다. 0이면 기본값.")]
        [SerializeField, Min(0)] int squadCardsPerPage = DefaultSquadCardsPerPage;
        [Header("Windows (UI-07)")]
        [Tooltip("실행 중에 코드로 만드는 창(Esc 메뉴 등)의 판. 사이드바와 같은 어두운 판과 굵은 금테. 비어 있으면 단색 판.")]
        [SerializeField] Sprite windowPlateSprite;
        [SerializeField] Color windowPlate = new Color32(0x10, 0x16, 0x1A, 0xF2);
        [SerializeField, Min(0.1f)] float windowPlatePixelsPerUnit = 2f;
        [SerializeField] Sprite windowFrameSprite;
        [SerializeField] Color windowFrame = new Color(0.85f, 0.85f, 0.85f, 1f);
        [SerializeField, Min(0.1f)] float windowFramePixelsPerUnit = 10f;
        [SerializeField] Color windowAccent = new Color32(0xE3, 0xBB, 0x71, 0xFF);
        [SerializeField] TMP_FontAsset windowFont;
        [Tooltip("코드로 만드는 창의 판 단추(편성 창 '편성 확정'과 같은 결 있는 푸른 판 Box_Background01). 비어 있으면 단색 판.")]
        [SerializeField] Sprite windowButtonPlateSprite;
        [Tooltip("판 단추의 옅은 청동 테두리(Frame_Box12). 비어 있으면 창 테두리 그림을 쓴다.")]
        [SerializeField] Sprite windowButtonFrameSprite;
        [Header("Crosshair (UI-08)")]
        [SerializeField, Min(1f)] float crosshairFontSize = 16f;
        [SerializeField, Range(0f, 1f)] float crosshairOutlineWidth = 0.25f;

        public Color Panel => panel;
        public Color PanelSelected => panelSelected;
        public Sprite PanelSprite => panelSprite;
        public float PanelPixelsPerUnit => panelPixelsPerUnit;
        public Sprite FrameSprite => frameSprite;
        public Color Frame => frame;
        public Color FrameSelected => frameSelected;
        public float FramePixelsPerUnit => framePixelsPerUnit;
        public Color Text => text;
        public Color Heading => heading;
        public Color Muted => muted;
        public Color Warning => warning;
        public float TitleSize => titleSize;
        public float BodySize => bodySize;
        public float SmallSize => smallSize;
        public Color GaugeTrack => gaugeTrack;
        public Sprite GaugeSprite => gaugeSprite;
        public Sprite GaugeFillSprite => gaugeFillSprite;
        public float GaugePixelsPerUnit => gaugePixelsPerUnit;
        public Color TimeFill => timeFill;
        public Color HeadcountFill => headcountFill;

        public Color MoraleFill(MoraleBand band) => band == MoraleBand.Low ? moraleLow
            : band == MoraleBand.High ? moraleHigh : moraleNormal;

        public const int DefaultSquadCardsPerPage = 5;
        public int SquadCardsPerPage => squadCardsPerPage > 0 ? squadCardsPerPage : DefaultSquadCardsPerPage;

        public Sprite WindowPlateSprite => windowPlateSprite;
        public Color WindowPlate => windowPlate;
        public float WindowPlatePixelsPerUnit => windowPlatePixelsPerUnit;
        public Sprite WindowFrameSprite => windowFrameSprite;
        public Color WindowFrame => windowFrame;
        public float WindowFramePixelsPerUnit => windowFramePixelsPerUnit;
        public Color WindowAccent => windowAccent;
        public TMP_FontAsset WindowFont => windowFont;
        public Sprite WindowButtonPlateSprite => windowButtonPlateSprite;
        public Sprite WindowButtonFrameSprite => windowButtonFrameSprite;
        public float CrosshairFontSize => crosshairFontSize;
        public float CrosshairOutlineWidth => crosshairOutlineWidth;

        public static HudStyle Create() => CreateInstance<HudStyle>();
    }
}
