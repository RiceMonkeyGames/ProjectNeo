using ProjectNeo.Combat;
using ProjectNeo.Flow;
using UnityEngine;

namespace ProjectNeo.UI
{
    /// <summary>
    /// 방향 근접 공격 표시(COMBAT-23, 사용자 2026-12-02 B안): 조준점 둘레 네 방향 꺾쇠. 다음 공격 방향만 금색이고 나머지는 흐린 흰색이다.
    /// 근접 무기를 든 동안만 보이고, 공격을 준비하는 동안 고른 꺾쇠가 커진다. 방패 호보다 안쪽에 둔다.
    /// 씬 파일을 바꾸지 않게 실행 중에 붙이고 화면은 코드로 만든다.
    /// </summary>
    public sealed class PlayerMeleeHud : MonoBehaviour
    {
        const float Offset = 17f, Width = 12f, Height = 7f, ReadyScale = 1.35f;
        static readonly Color Idle = new Color(1f, 1f, 1f, 0.35f);
        PlayerMelee melee;
        GameObject root;
        readonly ChevronGraphic[] chevrons = new ChevronGraphic[4];

        /// <summary>방향 순서(<see cref="MeleeDirection"/> 값)대로 놓인 꺾쇠.</summary>
        public ChevronGraphic Chevron(MeleeDirection direction) => chevrons[(int)direction];
        public bool Visible => root != null && root.activeSelf;

        public void Configure(PlayerMelee source)
        {
            melee = source;
            if (root != null) return;
            RectTransform canvas = HudPlate.OverlayCanvas(transform, "MeleeCanvas", 24);
            root = canvas.gameObject;
            var center = new Vector2(0.5f, 0.5f);
            foreach (MeleeDirection direction in new[] { MeleeDirection.Right, MeleeDirection.Left, MeleeDirection.Overhead, MeleeDirection.Thrust })
            {
                RectTransform rect = HudPlate.Node(canvas, "Melee" + direction);
                HudPlate.Place(rect, center, Placement(direction, out float angle), new Vector2(Width, Height), center);
                rect.localRotation = Quaternion.Euler(0f, 0f, angle);
                var chevron = rect.gameObject.AddComponent<ChevronGraphic>();
                chevron.raycastTarget = false;
                chevrons[(int)direction] = chevron;
            }
            root.SetActive(false);
        }

        // 꺾쇠는 위를 가리키게 그려져 있다. 바깥을 가리키도록 돌린다(z 회전은 반시계).
        static Vector2 Placement(MeleeDirection direction, out float angle)
        {
            switch (direction)
            {
                case MeleeDirection.Overhead: angle = 0f; return new Vector2(0f, Offset);
                case MeleeDirection.Thrust: angle = 180f; return new Vector2(0f, -Offset);
                case MeleeDirection.Left: angle = 90f; return new Vector2(-Offset, 0f);
                default: angle = -90f; return new Vector2(Offset, 0f);
            }
        }

        void LateUpdate()
        {
            bool show = melee != null && melee.ShowsDirection;
            if (root.activeSelf != show) root.SetActive(show);
            if (!show) return;
            MeleeDirection chosen = melee.ShownDirection;
            for (int i = 0; i < chevrons.Length; i++)
            {
                bool selected = i == (int)chosen;
                ChevronGraphic chevron = chevrons[i];
                chevron.color = selected ? HudPlate.Gold : Idle;
                chevron.Thickness = selected ? 3f : 2f;
                float scale = selected && melee.IsReady ? ReadyScale : 1f;
                chevron.rectTransform.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
