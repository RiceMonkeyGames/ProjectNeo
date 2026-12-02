using UnityEngine;
using UnityEngine.UI;

namespace ProjectNeo.UI
{
    /// <summary>위를 가리키는 꺾쇠(COMBAT-23 방향 근접 표시). 다른 방향은 사각형을 돌려서 쓴다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ChevronGraphic : MaskableGraphic
    {
        float thickness = 2f;

        /// <summary>선 굵기(픽셀).</summary>
        public float Thickness
        {
            get => thickness;
            set
            {
                if (Mathf.Approximately(thickness, value)) return;
                thickness = Mathf.Max(0.5f, value);
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            var tip = new Vector2(rect.center.x, rect.yMax);
            AddLine(mesh, new Vector2(rect.xMin, rect.yMin), tip);
            AddLine(mesh, tip, new Vector2(rect.xMax, rect.yMin));
        }

        void AddLine(VertexHelper mesh, Vector2 from, Vector2 to)
        {
            Vector2 along = (to - from).normalized;
            Vector2 side = new Vector2(-along.y, along.x) * (thickness * 0.5f);
            // 두 선이 꼭짓점에서 벌어지지 않도록 반 굵기만큼 늘린다.
            from -= along * (thickness * 0.5f);
            to += along * (thickness * 0.5f);
            int start = mesh.currentVertCount;
            mesh.AddVert(from - side, color, Vector2.zero);
            mesh.AddVert(from + side, color, Vector2.zero);
            mesh.AddVert(to + side, color, Vector2.zero);
            mesh.AddVert(to - side, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
