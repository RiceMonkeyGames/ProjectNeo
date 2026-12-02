using UnityEngine;

namespace ProjectNeo.Siege
{
    /// <summary>장전된 발리스타 볼트 외형만 제어한다. 피해와 장전 규칙은 사격 모듈이 맡는다.</summary>
    public sealed class SiegeWeaponVisual : MonoBehaviour
    {
        [SerializeField] CannonModule module;
        [SerializeField] GameObject loadedBolt;

        public void Configure(CannonModule cannon, GameObject bolt)
        {
            module = cannon;
            loadedBolt = bolt;
        }

        void LateUpdate()
        {
            if (loadedBolt != null && module != null)
                loadedBolt.SetActive(module.Reload.IsReady);
        }
    }
}
