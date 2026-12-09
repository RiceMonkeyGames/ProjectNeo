using UnityEngine;

namespace ProjectNeo.Town
{
    /// <summary>ART-09: Visual 아래에서만 작업 애니메이션과 망치를 표시한다.</summary>
    public sealed class ArtisanWorkVisual : MonoBehaviour
    {
        public const string WorkingParameter = "Working";
        static readonly int WorkingHash = Animator.StringToHash(WorkingParameter);
        [SerializeField] TownResident resident;
        [SerializeField] Animator animator;
        [SerializeField] GameObject tool;

        public void Configure(TownResident owner, Animator model, GameObject hammer)
        { resident = owner; animator = model; tool = hammer; }

        void LateUpdate()
        {
            bool working = resident != null && resident.State == TownResidentState.Working;
            if (animator != null) animator.SetBool(WorkingHash, working);
            if (tool != null && tool.activeSelf != working) tool.SetActive(working);
        }
    }
}
