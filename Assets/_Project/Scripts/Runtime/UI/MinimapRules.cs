using System;
using ProjectNeo.Flow;

namespace ProjectNeo.UI
{
    /// <summary>North-up world X/Z projection and phase visibility, independent of scene objects.</summary>
    public static class MinimapRules
    {
        public static bool ShowMap(GamePhase phase, bool exploration, bool battle, bool blocked) =>
            !blocked && ((phase == GamePhase.Preparation && exploration) || (phase == GamePhase.Battle && battle));

        public static bool Visible(MinimapMarkerKind kind, GamePhase phase, bool active, bool alive)
        {
            if (!active || !alive || (phase != GamePhase.Preparation && phase != GamePhase.Battle)) return false;
            switch (kind)
            {
                case MinimapMarkerKind.Player:
                case MinimapMarkerKind.Squad:
                case MinimapMarkerKind.Facility:
                case MinimapMarkerKind.Gate: return true;
                case MinimapMarkerKind.Enemy:
                case MinimapMarkerKind.Ladder: return phase == GamePhase.Battle;
                default: return false;
            }
        }

        /// <summary>Returns coordinates within a square north-up map, with marker-sized edge padding.</summary>
        public static bool TryProject(float x, float z, float centerX, float centerZ,
            float worldRadius, float mapRadius, float markerRadius, out float mapX, out float mapY)
        {
            mapX = mapY = 0f;
            if (!Finite(x) || !Finite(z) || !Finite(centerX) || !Finite(centerZ) ||
                !Finite(worldRadius) || !Finite(mapRadius) || !Finite(markerRadius) ||
                worldRadius <= 0f || mapRadius <= 0f || markerRadius < 0f || markerRadius >= mapRadius) return false;
            double px = ((double)x - centerX) / worldRadius * mapRadius;
            double py = ((double)z - centerZ) / worldRadius * mapRadius;
            double limit = mapRadius - markerRadius;
            if (Math.Abs(px) > limit || Math.Abs(py) > limit) return false;
            mapX = (float)px; mapY = (float)py;
            return true;
        }

        public static int StepZoom(int current, int direction, int count) =>
            count <= 0 ? 0 : Math.Max(0, Math.Min(count - 1, current + Math.Sign(direction)));

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
