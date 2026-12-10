using UnityEngine;

namespace ProjectNeo.Vfx
{
    /// <summary>
    /// 발사체 외형(Visual) 아래에 붙어 날아가는 동안 궤적을 그린다(ART-10). 규칙 쪽은 이 컴포넌트를 모른다.
    /// 화살이 박혀 멈추거나 박힌 채 천천히 움직이면 더 그리지 않고, 남은 궤적은 시간이 지나 저절로 옅어진다.
    /// 그림자는 드리우지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TrailRenderer))]
    public sealed class VfxProjectileTrail : MonoBehaviour
    {
        [SerializeField] VfxTrailSettings settings;

        TrailRenderer trail;
        Vector3 lastPosition;
        bool hasLast;

        public VfxTrailSettings Settings => settings;
        public bool IsEmitting => trail != null && trail.emitting;

        public void Configure(VfxTrailSettings value)
        {
            settings = value;
            Apply();
        }

        void Awake() => Apply();

        void OnEnable()
        {
            hasLast = false;
            if (trail == null) return;
            trail.Clear();
            trail.emitting = settings != null;
        }

        void LateUpdate()
        {
            if (trail == null || settings == null) return;
            Vector3 position = transform.position;
            if (hasLast && Time.deltaTime > 0f)
            {
                float speed = (position - lastPosition).magnitude / Time.deltaTime;
                trail.emitting = settings.ShouldEmit(speed);
            }
            lastPosition = position;
            hasLast = true;
        }

        void Apply()
        {
            trail = GetComponent<TrailRenderer>();
            if (trail == null || settings == null) return;
            trail.time = settings.Time;
            trail.startWidth = settings.StartWidth;
            trail.endWidth = settings.EndWidth;
            trail.startColor = settings.StartColor;
            trail.endColor = settings.EndColor;
            if (settings.Material != null) trail.sharedMaterial = settings.Material;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.minVertexDistance = 0.1f;
            trail.autodestruct = false;
        }
    }
}
