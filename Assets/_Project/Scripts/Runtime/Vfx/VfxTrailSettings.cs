using UnityEngine;

namespace ProjectNeo.Vfx
{
    /// <summary>
    /// 날아가는 발사체 뒤에 남는 궤적의 모양(ART-10, Q-84: 화살 궤적은 팩에 맞는 것이 없어 직접 만든다).
    /// 궤적 길이(초), 굵기, 색, 재질과, 궤적을 그리는 최소 속도를 담는다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectNeo/Vfx/Vfx Trail Settings", fileName = "VfxTrailSettings")]
    public sealed class VfxTrailSettings : ScriptableObject
    {
        [SerializeField, Min(0.01f), Tooltip("궤적이 남는 시간(초). 길수록 꼬리가 길다.")] float time = 0.18f;
        [SerializeField, Min(0f), Tooltip("머리 쪽 굵기(m).")] float startWidth = 0.035f;
        [SerializeField, Min(0f), Tooltip("꼬리 쪽 굵기(m).")] float endWidth = 0f;
        [SerializeField] Color startColor = new Color(1f, 0.97f, 0.88f, 0.55f);
        [SerializeField] Color endColor = new Color(1f, 0.97f, 0.88f, 0f);
        [SerializeField, Tooltip("투명 파티클 재질(URP Particles/Unlit).")] Material material;
        [SerializeField, Min(0f), Tooltip("이보다 느리면 궤적을 더 그리지 않는다(박혀서 멈추거나 박힌 채 유닛과 걸을 때).")] float minSpeed = 6f;

        public float Time => time < 0.01f ? 0.01f : time;
        public float StartWidth => startWidth;
        public float EndWidth => endWidth;
        public Color StartColor => startColor;
        public Color EndColor => endColor;
        public Material Material => material;
        public float MinSpeed => minSpeed;

        /// <summary>속도가 이 설정의 최소 속도 이상이면 궤적을 그린다.</summary>
        public bool ShouldEmit(float speed) => speed >= minSpeed;

        public static VfxTrailSettings Create(
            Material material = null,
            float time = 0.18f,
            float startWidth = 0.035f,
            float endWidth = 0f,
            float minSpeed = 6f)
        {
            var settings = CreateInstance<VfxTrailSettings>();
            settings.material = material;
            settings.time = Mathf.Max(0.01f, time);
            settings.startWidth = Mathf.Max(0f, startWidth);
            settings.endWidth = Mathf.Max(0f, endWidth);
            settings.minSpeed = Mathf.Max(0f, minSpeed);
            return settings;
        }
    }
}
