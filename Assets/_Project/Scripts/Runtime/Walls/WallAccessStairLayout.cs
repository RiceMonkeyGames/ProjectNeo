using UnityEngine;

namespace ProjectNeo.Walls
{
    /// <summary>원본 비율로 성벽과 평행하게 오르는 U자 계단의 치수와 성 좌표(SIEGE-41).</summary>
    public readonly struct WallAccessStairLayout
    {
        public readonly int Turns;
        public readonly bool Shallow, Wide;
        public readonly float Scale, Module, Run, Landing, Depth, FlightWidth, FlightRise, Ground, Walkway;
        readonly Vector3 wallEdge, along, inward;

        public WallAccessStairLayout(CastleKitSettings kit, WallAccessStairSettings stairs, Vector2Int cell,
            float size, float ground, float walkway)
        {
            Ground = ground; Walkway = walkway;
            float rise = Mathf.Max(0f, walkway - ground);
            Turns = rise <= Mathf.Epsilon || rise < stairs.MinRise ? 0 : Mathf.Max(1, Mathf.RoundToInt(rise / (2f * kit.ModuleSize)));
            FlightRise = Turns == 0 ? 0f : rise / (2f * Turns);
            Shallow = FlightRise / kit.ModuleSize < stairs.MinFlightScale;
            Scale = FlightRise / (kit.ModuleSize * (Shallow ? 0.5f : 1f));
            Wide = Shallow && Scale < stairs.MinFlightScale;
            Module = kit.ModuleSize;
            Run = Module * Scale;
            Landing = Module * stairs.LandingModules;
            Depth = Module * stairs.DepthModules;
            FlightWidth = (Wide ? kit.ModuleSize : kit.StairWidth) * Scale;
            Vector2Int direction = BattlementRules.Directions[stairs.InwardFace];
            inward = new Vector3(direction.x, 0f, direction.y);
            along = new Vector3(-direction.y, 0f, direction.x);
            wallEdge = new Vector3((cell.x + 0.5f) * size, 0f, (cell.y + 0.5f) * size) + inward * (size * 0.5f);
        }

        public float RunStart => Landing * 0.5f;
        public float RunEnd => RunStart + Run;
        public float FarEnd => RunEnd + Landing;
        public float InnerLane => Module * 0.5f;
        public float OuterLane => Depth - Module * 0.5f;
        public Vector3 Point(float u, float v, float y) => wallEdge + along * u + inward * v + Vector3.up * y;
        public Rect Area(float u0, float u1, float v0, float v1)
        {
            Vector3 a = Point(u0, v0, 0f), b = Point(u1, v1, 0f);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
        }
        public Rect Footprint => Area(-Landing * 0.5f, FarEnd, 0f, Depth);
        public Rect Entrance => Area(-Landing * 0.5f, RunStart, Depth - Module * 0.25f, Depth);
    }
}
