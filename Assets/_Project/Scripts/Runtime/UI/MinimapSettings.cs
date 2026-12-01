using UnityEngine;

namespace ProjectNeo.UI
{
    [CreateAssetMenu(menuName = "ProjectNeo/UI/Minimap Settings")]
    public sealed class MinimapSettings : ScriptableObject
    {
        [SerializeField] float diameter = 208f; // Same width as the 260-unit resource panel at 0.8 scale.
        [SerializeField] Vector2 cornerOffset = new Vector2(9.6f, 24f);
        [SerializeField] float panelGap = 10f;
        [SerializeField] Color frameColor = new Color32(0x86, 0x99, 0x9F, 0xFF);
        [SerializeField] float[] worldRadii = { 60f, 120f, 240f };
        [SerializeField] int textureSize = 512;
        [SerializeField] float cameraHeight = 350f;
        [SerializeField] float refreshSeconds = 0.1f;
        [SerializeField] float markerSize = 28f; // Synty 300-unit map space.
        [SerializeField] float enemySize = 14f;
        public float Diameter => Mathf.Max(80f, diameter);
        public Vector2 CornerOffset => cornerOffset;
        public Vector2 ResourceOffset => new Vector2(-cornerOffset.x, -cornerOffset.y - Diameter - panelGap);
        public float PanelGap => Mathf.Max(0f, panelGap);
        public Color FrameColor => frameColor;
        public int ZoomCount => worldRadii == null || worldRadii.Length == 0 ? 1 : worldRadii.Length;
        public float Radius(int zoom) => worldRadii == null || worldRadii.Length == 0 ? 120f : Mathf.Max(1f, worldRadii[Mathf.Clamp(zoom, 0, worldRadii.Length - 1)]);
        public int TextureSize => Mathf.Clamp(textureSize, 128, 1024);
        public float CameraHeight => Mathf.Max(100f, cameraHeight);
        public float RefreshSeconds => Mathf.Max(0.02f, refreshSeconds);
        public float MarkerSize => Mathf.Max(4f, markerSize);
        public float EnemySize => Mathf.Max(4f, enemySize);
        public static MinimapSettings Create() => CreateInstance<MinimapSettings>();
    }
}
