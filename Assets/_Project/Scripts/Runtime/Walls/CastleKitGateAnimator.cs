using System.Collections.Generic;
using UnityEngine;

namespace ProjectNeo.Walls
{
    /// <summary>
    /// 성문 바깥 틀의 쇠창살(올림·내림)과 문짝(열림·닫힘)을 천천히 움직인다. 부서진 성문은 둘 다 숨긴다.
    /// <see cref="CastleKitDresser"/>가 가지고 매 프레임 부른다(TOOL-split-combat-siege-files에서 나눴다). 움직임 값은 꾸미는 쪽 설정을 읽는다.
    /// </summary>
    internal sealed class CastleKitGateAnimator
    {
        sealed class GatePart
        {
            public Transform Transform;
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 Scale;
            public float MeshTop;
            public Vector3 Hinge;
            public float Swing;
        }

        readonly List<GatePart> portcullis = new List<GatePart>();
        readonly List<GatePart> doors = new List<GatePart>();
        GameObject gatePartsOwner;

        /// <summary>쇠창살이 올라간 정도(0 내림 ~ 1 올림).</summary>
        internal float PortcullisBlend { get; private set; } = 1f;
        /// <summary>문짝이 열린 정도(0 닫힘 ~ 1 열림).</summary>
        internal float DoorBlend { get; private set; }

        /// <summary>저장 상태를 되살릴 때 쇠창살을 움직이지 않고 바로 목표 위치에 둔다(FLOW-05).</summary>
        internal void SnapPortcullis(bool raised) => PortcullisBlend = raised ? 1f : 0f;

        internal void Animate(CastleKitDresser dresser)
        {
            ConstructionWorld world = dresser.World;
            PlacedStructure gate = null;
            if (world != null)
                foreach (PlacedStructure structure in world.Structures)
                    if (structure != null && structure.Placement != null && structure.Placement.Definition.Kind == BuildPieceKind.Gate) { gate = structure; break; }
            if (gate == null) return;
            GameObject root = dresser.CellRoot(gate.Placement.Cell);
            if (root == null) return;
            Transform outer = root.transform.Find(CastleKitPiece.GateOuter.ToString());
            if (outer == null) return;
            if (gatePartsOwner != outer.gameObject) CacheGateParts(outer, dresser.OpenDoorAngle);

            bool broken = gate.IsDoorOpen && !gate.IsHeldOpen;
            float step = Time.deltaTime / dresser.GateMotionSeconds;
            PortcullisBlend = Mathf.MoveTowards(PortcullisBlend, dresser.PortcullisRaised ? 1f : 0f, step);
            DoorBlend = Mathf.MoveTowards(DoorBlend, gate.IsHeldOpen ? 1f : 0f, step);
            float eased = Mathf.SmoothStep(0f, 1f, PortcullisBlend);
            // 성문 칸이 2층 이상이면 쇠창살 모델을 그대로 위로 올린다(위층 벽판 속에 숨는다).
            bool housed = world.Layout.ColumnHeight(gate.Placement.Cell) >= 2;
            foreach (GatePart part in portcullis)
            {
                part.Transform.gameObject.SetActive(!broken);
                Vector3 scale = part.Scale;
                Vector3 position = part.Position;
                if (housed) position.y += dresser.PortcullisLift * eased;
                else
                {
                    // 위층이 없으면 윗변을 고정하고 아래에서부터 접혀 올라간다.
                    scale.y *= Mathf.Lerp(1f, dresser.RaisedPortcullisFraction, eased);
                    position.y += (part.Scale.y - scale.y) * part.MeshTop;
                }
                part.Transform.localScale = scale;
                part.Transform.localPosition = position;
            }
            float swing = Mathf.SmoothStep(0f, 1f, DoorBlend);
            foreach (GatePart part in doors)
            {
                part.Transform.gameObject.SetActive(!broken);
                Quaternion turn = Quaternion.Euler(0f, part.Swing * swing, 0f);
                part.Transform.localRotation = turn * part.Rotation;
                part.Transform.localPosition = part.Hinge + turn * (part.Position - part.Hinge);
            }
        }

        // 바깥 틀이 새로 만들어지면 쇠창살·문짝의 처음 자세와 경첩을 다시 잡는다.
        void CacheGateParts(Transform outer, float openDoorAngle)
        {
            gatePartsOwner = outer.gameObject;
            portcullis.Clear();
            doors.Clear();
            foreach (MeshFilter filter in outer.GetComponentsInChildren<MeshFilter>(true))
            {
                Transform part = filter.transform;
                if (part == outer || part.parent != outer || filter.sharedMesh == null) continue;
                Bounds bounds = filter.sharedMesh.bounds;
                var cached = new GatePart
                {
                    Transform = part, Position = part.localPosition, Rotation = part.localRotation, Scale = part.localScale,
                    MeshTop = bounds.max.y,
                };
                if (part.name.Contains("Portcullis")) portcullis.Add(cached);
                else if (part.name.Contains("Door"))
                {
                    // 왼쪽 문짝은 왼쪽(−x) 끝, 오른쪽 문짝은 오른쪽(+x) 끝이 경첩이다. 둘 다 성 안쪽(−z)으로 열린다.
                    bool left = part.name.Contains("_L_");
                    Vector3 hingeLocal = new Vector3(left ? bounds.min.x : bounds.max.x, 0f, bounds.center.z);
                    cached.Hinge = part.localPosition + part.localRotation * Vector3.Scale(hingeLocal, part.localScale);
                    cached.Swing = left ? openDoorAngle : -openDoorAngle;
                    doors.Add(cached);
                }
            }
        }
    }
}
