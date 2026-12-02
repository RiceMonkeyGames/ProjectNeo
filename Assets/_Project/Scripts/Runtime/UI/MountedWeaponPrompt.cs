using ProjectNeo.Controls;
using ProjectNeo.Siege;
using TMPro;
using UnityEngine;

namespace ProjectNeo.UI
{
    /// <summary>수성 무기 탑승 안내. 발사와 F 하차를 각각 한 줄의 키캡으로 보인다.</summary>
    public sealed class MountedWeaponPrompt : MonoBehaviour
    {
        [SerializeField] CannonOperator controller;
        [SerializeField] GameObject content;
        [SerializeField] TMP_Text fireKey, leaveKey;

        public bool IsShowing => content != null && content.activeSelf;
        public string FireKeyText => fireKey != null ? fireKey.text : string.Empty;
        public string LeaveKeyText => leaveKey != null ? leaveKey.text : string.Empty;

        public void Configure(CannonOperator cannon, GameObject visual, TMP_Text fire, TMP_Text leave)
        {
            controller = cannon; content = visual; fireKey = fire; leaveKey = leave;
        }

        void LateUpdate()
        {
            bool show = controller != null && controller.Manned != null && !GamePause.IsPaused && !GamePause.OptionsOpen;
            if (content != null && content.activeSelf != show) content.SetActive(show);
            if (!show) return;
            fireKey.text = controller.FireKey;
            leaveKey.text = controller.InteractKey;
        }

        void OnDisable()
        {
            if (content != null) content.SetActive(false);
        }
    }
}
