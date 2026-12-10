using System.Collections.Generic;
using ProjectNeo.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ProjectNeo.UI
{
    /// <summary>
    /// 모든 화면의 버튼 소리(AUDIO-02). 버튼마다 소리를 달지 않고, 마우스 아래의 누를 수 있는 uGUI 요소(Selectable)를 찾아
    /// 새로 올라가면 <see cref="SfxCue.UiHover"/>, 누르면 <see cref="SfxCue.UiClick"/>을 낸다.
    /// 게임을 켤 때 한 번 만들어져 씬을 옮겨도 남는다. 커서가 잠겨 있으면(전투 조작) 찾지 않는다.
    /// </summary>
    public sealed class UiSfxListener : MonoBehaviour
    {
        static UiSfxListener instance;
        readonly List<RaycastResult> results = new List<RaycastResult>();
        PointerEventData pointer;
        EventSystem pointerOwner;
        Selectable hovered;

        public static bool HasInstance => instance != null;
        /// <summary>지금 마우스 아래의 누를 수 있는 요소(검증용).</summary>
        public Selectable Hovered => hovered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void CreateOnLoad()
        {
            if (instance != null) return;
            var host = new GameObject(nameof(UiSfxListener));
            DontDestroyOnLoad(host);
            host.AddComponent<UiSfxListener>();
        }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void Update()
        {
            Mouse mouse = Mouse.current;
            EventSystem events = EventSystem.current;
            if (mouse == null || events == null || Cursor.lockState == CursorLockMode.Locked)
            {
                hovered = null;
                return;
            }
            Selectable under = FindUnder(events, mouse.position.ReadValue());
            if (under != hovered)
            {
                hovered = under;
                if (under != null) Sfx.Play(SfxCue.UiHover);
            }
            if (under != null && mouse.leftButton.wasPressedThisFrame) Sfx.Play(SfxCue.UiClick);
        }

        Selectable FindUnder(EventSystem events, Vector2 position)
        {
            if (pointer == null || pointerOwner != events)
            {
                pointer = new PointerEventData(events);
                pointerOwner = events;
            }
            pointer.position = position;
            results.Clear();
            events.RaycastAll(pointer, results);
            // 맨 위에 맞은 것만 본다. 창이 버튼을 가리면 소리를 내지 않는다.
            if (results.Count == 0 || results[0].gameObject == null) return null;
            Selectable selectable = results[0].gameObject.GetComponentInParent<Selectable>();
            return selectable != null && selectable.IsInteractable() && selectable.isActiveAndEnabled ? selectable : null;
        }
    }
}
