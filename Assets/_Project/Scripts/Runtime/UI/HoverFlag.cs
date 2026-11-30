using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectNeo.UI
{
    /// <summary>마우스가 이 UI 위에 있는지만 기억한다. 툴팁을 띄우는 쪽이 <see cref="IsHovered"/>를 본다(SIEGE-28 성벽 등급 버튼).</summary>
    public sealed class HoverFlag : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public bool IsHovered { get; private set; }

        public void OnPointerEnter(PointerEventData eventData) => IsHovered = true;
        public void OnPointerExit(PointerEventData eventData) => IsHovered = false;
        void OnDisable() => IsHovered = false;
    }
}
