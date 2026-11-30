using UnityEngine;

namespace ProjectNeo.Characters
{
    /// <summary>화면 가운데 조준선(COMBAT-26). 1인칭이나 다른 카메라면 화면 가운데 그대로다.</summary>
    public static class PlayerAimRay
    {
        public static Ray From(Camera camera)
        {
            Ray center = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            return camera.TryGetComponent(out FirstPersonCamera view) && view.IsThirdPerson
                ? ThirdPersonViewRules.AimRay(center, view.Pivot) : center;
        }
    }
}
