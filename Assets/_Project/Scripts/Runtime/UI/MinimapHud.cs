using System.Collections.Generic;
using ProjectNeo.Combat;
using ProjectNeo.Controls;
using ProjectNeo.Facilities;
using ProjectNeo.Flow;
using ProjectNeo.Siege;
using ProjectNeo.Squads;
using ProjectNeo.Walls;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace ProjectNeo.UI
{
    /// <summary>UI-14: live north-up map. Scene components provide positions; MinimapRules owns projection and visibility.</summary>
    public sealed class MinimapHud : MonoBehaviour
    {
        [SerializeField] MinimapSettings settings;
        [SerializeField] GamePhaseView phaseView;
        [SerializeField] CharacterActor player;
        [SerializeField] SquadCommandCenter squads;
        [SerializeField] GameBattleController battle;
        [SerializeField] ConstructionWorld world;
        [SerializeField] PreparationStation[] facilities;
        [SerializeField] RectTransform panel, markerRoot;
        [SerializeField] UnityEngine.UI.RawImage map;
        [SerializeField] TMP_Text zoomLabel;
        [SerializeField] HudStyle style;
        [SerializeField] Sprite playerIcon, allyIcon, enemyIcon, ladderIcon, gateIcon;
        [SerializeField] Sprite[] facilityIcons;
        readonly List<UnityEngine.UI.Image> markers = new List<UnityEngine.UI.Image>();
        readonly List<TMP_Text> captions = new List<TMP_Text>();
        Camera mapCamera;
        RenderTexture texture;
        InputAction zoomIn, zoomOut;
        float nextRender;
        int used;
        public bool IsShowing => panel != null && panel.gameObject.activeSelf;
        public int ZoomLevel { get; private set; }
        public float WorldRadius => settings != null ? settings.Radius(ZoomLevel) : 0f;
        public int ShownMarkerCount => used;
        public Camera MapCamera => mapCamera;

        public void Configure(MinimapSettings config, GamePhaseView view, CharacterActor actor,
            SquadCommandCenter center, GameBattleController controller, ConstructionWorld castle,
            PreparationStation[] stations, RectTransform visual, RectTransform elements,
            UnityEngine.UI.RawImage image, TMP_Text zoom, HudStyle hudStyle, Sprite[] icons, Sprite[] stationIcons)
        {
            settings = config; phaseView = view; player = actor; squads = center; battle = controller; world = castle;
            facilities = stations; panel = visual; markerRoot = elements; map = image; zoomLabel = zoom; style = hudStyle;
            playerIcon = icons[0]; allyIcon = icons[1]; enemyIcon = icons[2]; ladderIcon = icons[3]; gateIcon = icons[4];
            facilityIcons = stationIcons;
        }

        void Awake()
        {
            if (settings == null || player == null || phaseView == null || map == null || panel == null || markerRoot == null)
            { enabled = false; return; }
            ZoomLevel = Mathf.Clamp(ZoomLevel, 0, settings.ZoomCount - 1);
            texture = new RenderTexture(settings.TextureSize, settings.TextureSize, 24, RenderTextureFormat.ARGB32)
            { name = "MinimapTexture", antiAliasing = 1 };
            texture.Create();
            map.texture = texture;
            var cameraObject = new GameObject("MinimapCamera");
            cameraObject.transform.SetParent(transform, false);
            mapCamera = cameraObject.AddComponent<Camera>();
            mapCamera.orthographic = true;
            mapCamera.aspect = 1f;
            mapCamera.nearClipPlane = 0.5f;
            mapCamera.farClipPlane = settings.CameraHeight * 2f;
            mapCamera.clearFlags = CameraClearFlags.SolidColor;
            mapCamera.backgroundColor = new Color32(0x30, 0x3E, 0x35, 0xFF);
            mapCamera.cullingMask = ~(1 << LayerMask.NameToLayer("UI"));
            mapCamera.allowHDR = false;
            mapCamera.allowMSAA = false;
            mapCamera.useOcclusionCulling = false;
            mapCamera.targetTexture = texture;
            mapCamera.enabled = false;
            var pipeline = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            pipeline.renderPostProcessing = false;
            pipeline.renderShadows = false;
            pipeline.requiresColorTexture = false;
            pipeline.requiresDepthTexture = false;
            zoomIn = KeyBindings.Create(KeyActionId.MinimapZoomIn);
            zoomOut = KeyBindings.Create(KeyActionId.MinimapZoomOut);
            panel.gameObject.SetActive(false);
        }

        void OnEnable() { zoomIn?.Enable(); zoomOut?.Enable(); nextRender = 0f; }
        void OnDisable()
        {
            zoomIn?.Disable(); zoomOut?.Disable();
            if (mapCamera != null) mapCamera.enabled = false;
            if (panel != null) panel.gameObject.SetActive(false);
            used = 0;
        }

        void OnDestroy()
        {
            zoomIn?.Dispose(); zoomOut?.Dispose();
            if (mapCamera != null) { mapCamera.targetTexture = null; Destroy(mapCamera.gameObject); }
            if (texture != null) { texture.Release(); Destroy(texture); }
        }

        public void StepZoom(int direction)
        {
            if (settings == null) return;
            ZoomLevel = MinimapRules.StepZoom(ZoomLevel, direction, settings.ZoomCount);
            nextRender = 0f;
        }

        void LateUpdate()
        {
            if (battle != null && battle.StatusHud != null && battle.StatusHud.ChipArea != null)
                battle.StatusHud.ChipArea.anchoredPosition = settings.ResourceOffset;
            bool show = player != null && player.isActiveAndEnabled && player.Health != null && !player.Health.IsDead &&
                MinimapRules.ShowMap(GameSession.Flow.Phase, phaseView.IsExplorationView, phaseView.IsBattleView,
                    GamePause.IsPaused || GamePause.OptionsOpen);
            if (panel.gameObject.activeSelf != show) { panel.gameObject.SetActive(show); nextRender = 0f; }
            mapCamera.enabled = false;
            if (!show) { used = 0; return; }
            if (zoomIn.WasPressedThisFrame()) StepZoom(-1);
            if (zoomOut.WasPressedThisFrame()) StepZoom(1);
            if (Time.unscaledTime < nextRender) return;
            nextRender = Time.unscaledTime + settings.RefreshSeconds;
            Vector3 center = player.transform.position;
            mapCamera.transform.SetPositionAndRotation(center + Vector3.up * settings.CameraHeight, Quaternion.Euler(90f, 0f, 0f));
            mapCamera.orthographicSize = WorldRadius;
            mapCamera.enabled = true;
            DrawMarkers();
            zoomLabel.text = $"{KeyBindings.Text(KeyActionId.MinimapZoomOut)} / {KeyBindings.Text(KeyActionId.MinimapZoomIn)}   {WorldRadius * 2f:0}m";
        }

        void DrawMarkers()
        {
            used = 0;
            GamePhase phase = GameSession.Flow.Phase;
            if (facilities != null)
                foreach (PreparationStation station in facilities)
                {
                    if (station == null || !station.isActiveAndEnabled) continue;
                    var facility = station as FacilityStation;
                    int index = facility != null ? (int)facility.Type : (int)FacilityType.Defense;
                    Sprite sprite = facilityIcons != null && index < facilityIcons.Length ? facilityIcons[index] : gateIcon;
                    Draw(station.transform.position, MinimapMarkerKind.Facility, phase, sprite, HudPlate.Gold, settings.MarkerSize,
                        ZoomLevel == 0 ? FacilityName(index) : string.Empty);
                }
            if (world != null)
                foreach (PlacedStructure structure in world.Structures)
                    if (structure != null && structure.Placement != null && structure.Placement.Definition.Kind == BuildPieceKind.Gate &&
                        structure.Health != null && !structure.Health.IsDead)
                        Draw(structure.transform.position, MinimapMarkerKind.Gate, phase, gateIcon, HudPlate.Cream, settings.MarkerSize, "성문");
            if (squads != null)
                for (int i = 0; i < squads.Squads.Count; i++)
                {
                    Squad<UnitCombatAI> squad = squads.Squads[i];
                    Vector3 sum = Vector3.zero; int count = 0;
                    if (Alive(squad.Leader)) { sum += squad.Leader.transform.position; count++; }
                    foreach (UnitCombatAI member in squad.Members)
                        if (Alive(member) && !squads.IsDetached(member)) { sum += member.transform.position; count++; }
                    if (count > 0) Draw(sum / count, MinimapMarkerKind.Squad, phase, allyIcon, new Color32(0x8C, 0xCE, 0xFA, 0xFF), settings.MarkerSize, (i + 1).ToString());
                }
            if (phase == GamePhase.Battle && battle != null)
            {
                foreach (SiegeAttacker enemy in battle.Enemies)
                    if (enemy != null && enemy.isActiveAndEnabled && enemy.Actor != null && enemy.Actor.Health != null && !enemy.Actor.Health.IsDead)
                        Draw(enemy.transform.position, MinimapMarkerKind.Enemy, phase, enemyIcon, new Color32(0xFF, 0x77, 0x68, 0xFF), settings.EnemySize, string.Empty);
                foreach (SiegeLadder ladder in battle.Ladders)
                    if (ladder != null && ladder.isActiveAndEnabled)
                        Draw(ladder.transform.position, MinimapMarkerKind.Ladder, phase, ladderIcon, new Color32(0xFF, 0xB4, 0x62, 0xFF), settings.MarkerSize,
                            ZoomLevel == 0 ? "사다리" : string.Empty);
            }
            Draw(player.transform.position, MinimapMarkerKind.Player, phase, playerIcon, HudPlate.Cream, settings.MarkerSize * 1.2f, string.Empty, -player.transform.eulerAngles.y);
            for (int i = used; i < markers.Count; i++) markers[i].gameObject.SetActive(false);
        }

        static bool Alive(UnitCombatAI unit) => unit != null && unit.isActiveAndEnabled && unit.Actor != null && unit.Actor.Health != null && !unit.Actor.Health.IsDead;

        static string FacilityName(int index)
        {
            switch ((FacilityType)index)
            {
                case FacilityType.Tavern: return "주점";
                case FacilityType.Shop: return "상점";
                case FacilityType.TrainingGround: return "훈련장";
                case FacilityType.Smithy: return "대장간";
                case FacilityType.Defense: return "건설소";
                case FacilityType.HeroHall: return "영웅 전당";
                default: return string.Empty;
            }
        }

        void Draw(Vector3 position, MinimapMarkerKind kind, GamePhase phase, Sprite sprite, Color color, float size, string caption, float rotation = 0f)
        {
            if (!MinimapRules.Visible(kind, phase, true, true)) return;
            Vector3 center = player.transform.position;
            float radius = markerRoot.rect.width * 0.5f;
            if (!MinimapRules.TryProject(position.x, position.z, center.x, center.z, WorldRadius, radius,
                    size * 0.5f + (caption.Length > 0 ? 24f : 0f), out float x, out float y)) return;
            if (used == markers.Count)
            {
                var image = HudPlate.Box(markerRoot, "MapMarker", Color.white);
                image.gameObject.AddComponent<UnityEngine.UI.Shadow>().effectDistance = new Vector2(1.5f, -1.5f);
                markers.Add(image);
                TMP_Text text = HudPlate.Label(image.transform, "Caption", style, 24f, HudPlate.Cream, TextAlignmentOptions.Center);
                text.outlineWidth = 0.25f;
                text.outlineColor = new Color32(0x05, 0x07, 0x08, 0xFF);
                HudPlate.Place(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(150f, 28f), new Vector2(0.5f, 0.5f));
                captions.Add(text);
            }
            UnityEngine.UI.Image marker = markers[used];
            marker.gameObject.SetActive(true);
            marker.sprite = sprite; marker.color = color;
            HudPlate.Place(marker.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, y), Vector2.one * size, new Vector2(0.5f, 0.5f));
            marker.rectTransform.localEulerAngles = new Vector3(0f, 0f, rotation);
            captions[used].text = caption;
            used++;
        }
    }
}
