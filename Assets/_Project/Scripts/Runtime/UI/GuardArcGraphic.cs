using UnityEngine;
using UnityEngine.UI;

namespace ProjectNeo.UI
{
    /// <summary>조준점 위쪽을 감싸는 방패 호(COMBAT-21). 깨지면 가운데를 비워 두 토막으로 그린다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GuardArcGraphic : MaskableGraphic
    {
        const float HalfAngle = 60f, GapHalfAngle = 15f, Thickness = 4f;
        const int Segments = 24;
        bool broken;

        public bool Broken
        {
            get => broken;
            set
            {
                if (broken == value) return;
                broken = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (broken)
            {
                AddArc(mesh, -HalfAngle, -GapHalfAngle);
                AddArc(mesh, GapHalfAngle, HalfAngle);
            }
            else AddArc(mesh, -HalfAngle, HalfAngle);
        }

        // 각도는 위쪽을 0도로 하고 시계 방향으로 잰다.
        void AddArc(VertexHelper mesh, float from, float to)
        {
            Rect rect = rectTransform.rect;
            float outer = Mathf.Min(rect.width, rect.height) * 0.5f;
            float inner = outer - Thickness;
            int start = mesh.currentVertCount;
            for (int i = 0; i <= Segments; i++)
            {
                float angle = Mathf.Lerp(from, to, i / (float)Segments) * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                mesh.AddVert(rect.center + direction * inner, color, Vector2.zero);
                mesh.AddVert(rect.center + direction * outer, color, Vector2.zero);
                if (i == 0) continue;
                int at = start + i * 2;
                mesh.AddTriangle(at - 2, at - 1, at + 1);
                mesh.AddTriangle(at - 2, at + 1, at);
            }
        }
    }
}
