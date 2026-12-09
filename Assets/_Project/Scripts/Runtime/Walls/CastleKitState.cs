using System;
using System.Collections.Generic;

namespace ProjectNeo.Walls
{
    /// <summary>Value-only castle damage and portcullis targets (FLOW-05). No scene references.</summary>
    [Serializable]
    public sealed class CastleKitState
    {
        public bool portcullisRaised = true;
        public List<CastleKitCellState> cells = new List<CastleKitCellState>();

        public CastleKitState Clone() => new CastleKitState
        {
            portcullisRaised = portcullisRaised,
            cells = cells != null ? new List<CastleKitCellState>(cells) : new List<CastleKitCellState>(),
        };
    }
}
