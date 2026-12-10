using UnityEngine;

namespace ProjectNeo.Vfx
{
    /// <summary>
    /// 효과 전체 예산(ART-10, Q-84). 한 번에 켜질 수 있는 효과 수의 상한을 담는다.
    /// 효과마다의 상한·대기·거리는 VfxCueDefinition이 담는다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectNeo/Vfx/Vfx Budget Settings", fileName = "VfxBudgetSettings")]
    public sealed class VfxBudgetSettings : ScriptableObject
    {
        public const string ResourcePath = "Vfx/VfxBudgetSettings";
        public const int DefaultMaxActiveEffects = 96;

        [SerializeField, Min(1), Tooltip("모든 효과를 합쳐 한 번에 켜질 수 있는 수. 넘치면 가장 오래된 효과를 다시 쓴다.")]
        int maxActiveEffects = DefaultMaxActiveEffects;

        public int MaxActiveEffects => maxActiveEffects < 1 ? 1 : maxActiveEffects;

        public static VfxBudgetSettings Create(int maxActiveEffects = DefaultMaxActiveEffects)
        {
            var settings = CreateInstance<VfxBudgetSettings>();
            settings.maxActiveEffects = Mathf.Max(1, maxActiveEffects);
            return settings;
        }
    }
}
