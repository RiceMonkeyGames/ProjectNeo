using UnityEngine;

namespace ProjectNeo.UI
{
    /// <summary>Game HUD는 실행 중에만 그린다. 편집 화면에 샘플 글과 빈 미니맵을 남기지 않는다.</summary>
    [ExecuteAlways, RequireComponent(typeof(Canvas))]
    public sealed class GameHudVisibility : MonoBehaviour
    {
        Canvas surface;
        // Canvas 계층 알림은 역직렬화·검증 중에 보내지 않고 정상 Update에서만 바꾼다.
        void OnEnable() => surface = GetComponent<Canvas>();
        void Update() => Refresh();

        void Refresh()
        {
            if (surface == null) surface = GetComponent<Canvas>();
            bool show = Application.IsPlaying(gameObject);
            if (surface != null && surface.enabled != show) surface.enabled = show;
        }
    }
}
