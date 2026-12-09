using UnityEngine;

namespace ProjectNeo.Town
{
    [CreateAssetMenu(menuName = "ProjectNeo/Artisan Settings")]
    public sealed class ArtisanSettings : ScriptableObject
    {
        [SerializeField] TownResident prefab;
        [SerializeField, Min(0.1f)] float homeSpacing = 1.2f;
        [SerializeField, Min(0.1f)] float siteClearance = 0.6f;
        [SerializeField, Min(0.1f)] float workArriveDistance = 0.3f;
        [SerializeField, Min(0.1f)] float sampleDistance = 1.5f;
        [SerializeField, Min(0.1f)] float retrySeconds = 0.5f;
        [SerializeField, Min(1)] int searchRings = 4;
        [SerializeField, Min(4)] int ringPoints = 8;

        public TownResident Prefab => prefab;
        public float HomeSpacing => homeSpacing;
        public float SiteClearance => siteClearance;
        public float WorkArriveDistance => workArriveDistance;
        public float SampleDistance => sampleDistance;
        public float RetrySeconds => retrySeconds;
        public int SearchRings => searchRings;
        public int RingPoints => ringPoints;

        public static ArtisanSettings Create(TownResident model = null)
        {
            var settings = CreateInstance<ArtisanSettings>();
            settings.prefab = model;
            return settings;
        }
    }
}
