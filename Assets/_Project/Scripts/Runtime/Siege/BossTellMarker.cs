using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectNeo.Siege
{
    /// <summary>
    /// 보스 기술 예고(CONTENT-02)용 임시 표시: 땅에 깔리는 얇은 원판. 충돌체·그림자가 없다.
    /// 아트 교체(ART-15) 전까지 쓰는 자리 표시용이다.
    /// </summary>
    public static class BossTellMarker
    {
        public static GameObject Disc(string name, Vector3 center, float radius, Color color)
        {
            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = name;
            var body = disc.GetComponent<Collider>();
            if (body != null) { body.enabled = false; Object.Destroy(body); }
            disc.transform.position = center + Vector3.up * 0.05f;
            disc.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);
            var renderer = disc.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.material.color = color;
            }
            return disc;
        }

        /// <summary>표시와 그 표시가 만든 재질 사본을 함께 없앤다.</summary>
        public static void Remove(GameObject marker)
        {
            if (marker == null) return;
            var renderer = marker.GetComponent<Renderer>();
            if (renderer != null && renderer.sharedMaterial != null) Object.Destroy(renderer.sharedMaterial);
            Object.Destroy(marker);
        }
    }
}
