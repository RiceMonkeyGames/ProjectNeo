using System;

namespace ProjectNeo.Characters
{
    /// <summary>고른 시점의 저장 모양(COMBAT-26).</summary>
    [Serializable]
    public sealed class PlayerViewData
    {
        public int version = 1;
        public PlayerViewMode mode = PlayerViewMode.ThirdPerson;
    }
}
