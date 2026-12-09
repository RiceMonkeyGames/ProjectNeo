using System;

namespace ProjectNeo.Walls
{
    [Serializable]
    public struct CastleKitCellState
    {
        public int x;
        public int y;
        public bool hasBreach;
        public int breachLevel;
        public float fallenTop;
        public bool hasRubble;
        public float rubbleTop;
    }
}
