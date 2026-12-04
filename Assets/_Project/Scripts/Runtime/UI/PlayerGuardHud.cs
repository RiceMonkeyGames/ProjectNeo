using ProjectNeo.Combat;
using ProjectNeo.Flow;
using UnityEngine;

namespace ProjectNeo.UI
{
    /// <summary>
    /// 방패 방어 표시(COMBAT-21, 사용자 2026-12-01 A안): 조준점 둘레의 호. 막는 방향 쪽으로 돈다(COMBAT-24). 막는 동안 금색 이어진 호, 깨진 동안 빨간 끊어진 호.
    /// 씬 파일을 바꾸지 않게 실행 중에 붙이고 화면은 코드로 만든다.
    /// </summary>
    public sealed class PlayerGuardHud : MonoBehaviour
    {
        const float Diameter = 58f;
        PlayerGuard guard;

        /// <summary>조준점 둘레의 호. 보이지 않을 때는 꺼져 있다.</summary>
        public GuardArcGraphic Arc { get; private set; }

        public void Configure(PlayerGuard source)
        {
            guard = source;
            if (Arc != null) return;
            RectTransform root = HudPlate.OverlayCanvas(transform, "GuardCanvas", 25);
            RectTransform rect = HudPlate.Node(root, "GuardArc");
            var center = new Vector2(0.5f, 0.5f);
            HudPlate.Place(rect, center, Vector2.zero, new Vector2(Diameter, Diameter), center);
            Arc = rect.gameObject.AddComponent<GuardArcGraphic>();
            Arc.raycastTarget = false;
            Arc.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            bool broken = guard.ShowsBroken;
            bool show = broken || guard.IsGuarding;
            if (Arc.gameObject.activeSelf != show) Arc.gameObject.SetActive(show);
            if (!show) return;
            Arc.Broken = broken;
            // 호는 막는 방향 쪽에 그린다(COMBAT-24): 위 = 내려찍기, 옆 = 좌우, 아래 = 찌르기.
            Arc.rectTransform.localEulerAngles = new Vector3(0f, 0f, -DirectionalCombatRules.GuardArcAngle(guard.GuardDirection));
            Arc.color = broken ? HudPlate.HealthRed : HudPlate.Gold;
        }
    }
}
