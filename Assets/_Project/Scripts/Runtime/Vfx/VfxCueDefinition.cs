using UnityEngine;

namespace ProjectNeo.Vfx
{
    /// <summary>
    /// 효과 하나의 정의(ART-10). 효과 프리팹, 같은 효과의 동시 상한(미리 만들어 두는 수), 유닛마다의 재사용 대기 시간,
    /// 카메라에서 보이는 최대 거리, 꺼내고 돌려놓기까지의 시간을 담는다.
    /// 게임 규칙은 이 에셋을 모르고 화면 연출 쪽만 쓴다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectNeo/Vfx/Vfx Cue", fileName = "VfxCue")]
    public sealed class VfxCueDefinition : ScriptableObject
    {
        public const int DefaultPoolCap = 8;
        public const float DefaultLifetimeSeconds = 2f;

        [SerializeField, Tooltip("효과 프리팹. 원본 Synty 프리팹이 아니라 Assets/_Project 아래 복사본이나 변형을 넣는다.")]
        GameObject prefab;
        [SerializeField, Min(1), Tooltip("같은 효과가 한 번에 켜질 수 있는 수. 이만큼 미리 만들어 두고, 넘치면 가장 오래된 것을 다시 쓴다.")]
        int poolCap = DefaultPoolCap;
        [SerializeField, Min(0f), Tooltip("같은 유닛이 이 효과를 다시 내기까지의 최소 초. 유닛을 넘기지 않으면 막지 않는다.")]
        float perSourceCooldownSeconds;
        [SerializeField, Min(0f), Tooltip("카메라에서 이보다 먼 곳에서는 내지 않는다. 0은 거리 제한 없음.")]
        float cullDistance;
        [SerializeField, Min(0.05f), Tooltip("꺼낸 뒤 이 초가 지나면 멈추고 돌려놓는다.")]
        float lifetimeSeconds = DefaultLifetimeSeconds;
        [SerializeField, Tooltip("효과 안의 실시간 조명을 켜 둔다. Q-84에 따라 대포 포구 불꽃만 켠다.")]
        bool allowLights;

        public GameObject Prefab => prefab;
        public bool HasPrefab => prefab != null;
        public int PoolCap => poolCap < 1 ? 1 : poolCap;
        public float PerSourceCooldownSeconds => perSourceCooldownSeconds;
        public float CullDistance => cullDistance;
        public float LifetimeSeconds => lifetimeSeconds < 0.05f ? 0.05f : lifetimeSeconds;
        public bool AllowLights => allowLights;

        public static VfxCueDefinition Create(
            GameObject prefab,
            int poolCap = DefaultPoolCap,
            float perSourceCooldownSeconds = 0f,
            float cullDistance = 0f,
            float lifetimeSeconds = DefaultLifetimeSeconds,
            bool allowLights = false)
        {
            var cue = CreateInstance<VfxCueDefinition>();
            cue.prefab = prefab;
            cue.poolCap = Mathf.Max(1, poolCap);
            cue.perSourceCooldownSeconds = Mathf.Max(0f, perSourceCooldownSeconds);
            cue.cullDistance = Mathf.Max(0f, cullDistance);
            cue.lifetimeSeconds = Mathf.Max(0.05f, lifetimeSeconds);
            cue.allowLights = allowLights;
            return cue;
        }
    }
}
