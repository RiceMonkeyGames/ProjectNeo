using UnityEngine;

namespace ProjectNeo.Combat
{
    /// <summary>Presentation-only air phases. Brief ground-contact gaps on stairs do not count as a fall.</summary>
    public sealed class PlayerAirAnimation
    {
        public const string Jump = "Jump";
        public const string Fall = "Fall";
        public const string Land = "Land";
        float offGroundSeconds;
        float landingRemaining;
        bool airborne;

        public void Reset()
        {
            offGroundSeconds = landingRemaining = 0f;
            airborne = false;
        }

        /// <returns>An air state, or null when ordinary ground locomotion should take over.</returns>
        public string Tick(float deltaTime, bool grounded, bool jumping, float verticalSpeed,
            bool suspended, float groundGrace, float landingSeconds)
        {
            if (suspended) { Reset(); return null; }
            deltaTime = Mathf.Max(0f, deltaTime);
            // Jump can start while the controller still reports last frame's floor contact.
            bool inAir = jumping || !grounded;
            offGroundSeconds = inAir ? offGroundSeconds + deltaTime : 0f;
            if (inAir && (jumping || offGroundSeconds >= groundGrace))
            {
                airborne = true;
                landingRemaining = 0f;
                return verticalSpeed > 0f ? Jump : Fall;
            }
            if (airborne && !inAir)
            {
                airborne = false;
                landingRemaining = landingSeconds;
            }
            else landingRemaining = Mathf.Max(0f, landingRemaining - deltaTime);
            return landingRemaining > 0f ? Land : null;
        }
    }
}
